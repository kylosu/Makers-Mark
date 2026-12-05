using System;
using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace MakersMark;

/// <summary>
/// The numbers of Regrowth's Pull and its scar fading, set in XML on the Pull thought def (the mood and its length are the thought's
/// own). The defaults are the spec's, used only when the def is not loaded.
/// </summary>
public class LostPullSettings : DefModExtension
{
    /// <summary>Days of wear by one pawn before it is attached.</summary>
    public float attachDays = 15f;

    /// <summary>Days an attached pawn may be without the item before the withdrawal.</summary>
    public float awayDays = 1f;

    /// <summary>Days of wear for one scar to fade.</summary>
    public float scarDays = 10f;
}

/// <summary>The game's own defs Pull's scar fading reaches for.</summary>
[DefOf]
public static class LostCoreDefOf
{
    public static HediffDef Scar;

    static LostCoreDefOf() { DefOfHelper.EnsureInitializedInCtor(typeof(LostCoreDefOf)); }
}

/// <summary>
/// Regrowth's toll and its scar fading. Worn apparel does not tick its comps, so a periodic sweep (<see cref="LostEffectsSweep"/>)
/// counts the wear. A tag builds attachment over days of wear by one pawn; once attached, if that pawn is without the item for
/// more than a day, for any reason, it gets the withdrawal thought once and the tag starts again from nothing. The state is saved
/// on the tag (see <see cref="Tradition.pullTicks"/>).
/// </summary>
public static class LostPull
{
    public static LostPullSettings Settings =>
        LostVoidDefOf.MakersMark_LostPull?.GetModExtension<LostPullSettings>() ?? Defaults;

    private static readonly LostPullSettings Defaults = new LostPullSettings();

    private static int Ticks(float days) => (int)(days * GenDate.TicksPerDay);

    /// <summary>One sweep of <paramref name="ticks"/>: every piece of Regrowth apparel on a pawn or lying anywhere the sweep can see.</summary>
    public static void Sweep(int ticks)
    {
        foreach (var map in Find.Maps)
        {
            var lying = map.listerThings.ThingsInGroup(ThingRequestGroup.Apparel);
            for (int i = 0; i < lying.Count; i++) Away(lying[i], ticks);
        }
        foreach (var pawn in PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive)
        {
            var worn = pawn.apparel?.WornApparel;
            if (worn != null)
                for (int i = 0; i < worn.Count; i++) Worn(pawn, worn[i], ticks);
            var carried = pawn.inventory?.innerContainer;
            if (carried != null)
                for (int i = 0; i < carried.Count; i++) Away(carried[i], ticks);
        }
    }

    /// <summary>The item's first tag whose effect has the Pull toll (Regrowth, Shroud), or null: only such an item has state.</summary>
    private static Tradition TagOf(Thing item)
    {
        foreach (var effect in LostEffects.Of(item))
            if (LostTolls.For(effect) == LostToll.Pull) return LostEffects.TagWith(item, effect);
        return null;
    }

    /// <summary>The first piece the pawn wears with Regrowth: the one piece that fades scars.</summary>
    private static Thing FirstRegrowth(Pawn pawn)
    {
        var worn = pawn.apparel?.WornApparel;
        if (worn != null)
            for (int i = 0; i < worn.Count; i++)
                if (LostEffects.Has(worn[i], LostEffect.Regrowth)) return worn[i];
        return null;
    }

    private static void Worn(Pawn pawn, Thing item, int ticks)
    {
        var tag = TagOf(item);
        if (tag == null) return;
        if (tag.pullAttached && tag.pullPawnId != pawn.thingIDNumber)
        {
            Away(item, ticks);
        }
        else
        {
            if (!tag.pullAttached)
            {
                // Attachment builds for one pawn at a time: a new wearer starts it again from nothing.
                if (tag.pullPawnId != pawn.thingIDNumber) { tag.pullPawnId = pawn.thingIDNumber; tag.pullTicks = 0; }
                tag.pullTicks += ticks;
                if (tag.pullTicks >= Ticks(Settings.attachDays)) tag.pullAttached = true;
            }
            tag.pullAwayTicks = 0;
        }
        // Scars fade once per pawn however many pieces it wears: only the first one counts.
        // Only Regrowth fades scars; its scar time is kept on its own tag, which may not be the tag that carries the Pull state.
        if (FirstRegrowth(pawn) == item) FadeScars(pawn, LostEffects.TagWith(item, LostEffect.Regrowth), ticks);
    }

    /// <summary>The item is not worn by the pawn it is attached to. Past the allowed time the withdrawal is paid, once.</summary>
    private static void Away(Thing item, int ticks)
    {
        var tag = TagOf(item);
        if (tag == null || !tag.pullAttached) return;
        tag.pullAwayTicks += ticks;
        if (tag.pullAwayTicks <= Ticks(Settings.awayDays)) return;
        var pawn = FindPawn(tag.pullPawnId);
        var thought = LostVoidDefOf.MakersMark_LostPull;
        if (pawn != null && thought != null) pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(thought);
        tag.pullAttached = false;
        tag.pullPawnId = -1;
        tag.pullTicks = 0;
        tag.pullAwayTicks = 0;
    }

    private static Pawn FindPawn(int id)
    {
        foreach (var pawn in PawnsFinder.AllMapsWorldAndTemporary_Alive)
            if (pawn.thingIDNumber == id) return pawn;
        return null;
    }

    /// <summary>Fades one scar for each <see cref="LostPullSettings.scarDays"/> of wear. Only scars: a missing part or another permanent condition stays.</summary>
    private static void FadeScars(Pawn pawn, Tradition tag, int ticks)
    {
        tag.scarTicks += ticks;
        int needed = Ticks(Settings.scarDays);
        if (tag.scarTicks < needed) return;
        var hediffs = pawn.health?.hediffSet?.hediffs;
        Hediff scar = null;
        if (hediffs != null)
            for (int i = 0; i < hediffs.Count; i++)
                if (hediffs[i].def == LostCoreDefOf.Scar) { scar = hediffs[i]; break; }
        // With no scar to fade the time is not banked, so a scar made later still takes its full time.
        tag.scarTicks = scar == null ? 0 : tag.scarTicks - needed;
        if (scar != null) pawn.health.RemoveHediff(scar);
    }

    /// <summary>The Pull state on the item's inspect line. Null when the item has no Regrowth tag.</summary>
    public static string State(Thing item)
    {
        var tag = TagOf(item);
        if (tag == null) return null;
        var settings = Settings;
        if (tag.pullAttached) return "MakersMark_LostToll_Pull_StateAttached".Translate().Resolve();
        if (tag.pullTicks > 0)
            return "MakersMark_LostToll_Pull_StateAttaching".Translate(Math.Min(tag.pullTicks / GenDate.TicksPerDay, (int)settings.attachDays), settings.attachDays.ToString("0")).Resolve();
        return "MakersMark_LostToll_Pull_StateIdle".Translate(settings.attachDays.ToString("0")).Resolve();
    }
}
