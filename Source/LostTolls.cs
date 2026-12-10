using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace MakersMark;

/// <summary>
/// The ongoing drawback that comes with a Void effect, borne by whoever uses the item. Each Void effect has one fixed toll
/// (<see cref="LostEffectRules.Toll"/>). The rule for every toll: it never escalates, it costs at most <see cref="LostTolls.MaxMoodCost"/>
/// mood, and it sends no letter or alert.
/// </summary>
public enum LostToll
{
    None,
    /// <summary>Agony's and Unblinking's toll: a flat mood thought on whoever wields or wears the item.</summary>
    Unease,
    /// <summary>Lifedrain's toll. Behaviour comes with its own ticket.</summary>
    OtherworldlyHunger,
    /// <summary>Regrowth's toll. Behaviour comes with its own ticket.</summary>
    Pull,
}

/// <summary>The Void defs the code reaches for. Anomaly only: each is null without it.</summary>
[DefOf]
public static class LostVoidDefOf
{
    [MayRequire("Ludeon.RimWorld.Anomaly")] public static HediffDef MakersMark_LostAgony;
    [MayRequire("Ludeon.RimWorld.Anomaly")] public static ThoughtDef MakersMark_LostUnease;
    [MayRequire("Ludeon.RimWorld.Anomaly")] public static ThoughtDef MakersMark_LostPull;

    [MayRequire("Ludeon.RimWorld.Anomaly")] public static HediffDef MakersMark_LostMarked;
    [MayRequire("Ludeon.RimWorld.Anomaly")] public static ThoughtDef MakersMark_LostHunger;
    [MayRequire("Ludeon.RimWorld.Anomaly")] public static LostVoidSettingsDef MakersMark_LostVoidSettings;

    static LostVoidDefOf() { DefOfHelper.EnsureInitializedInCtor(typeof(LostVoidDefOf)); }
}

public static class LostTolls
{
    /// <summary>The most mood a toll may cost. The toll rule; a test checks every toll thought against it.</summary>
    public const float MaxMoodCost = 5f;

    /// <summary>
    /// The Void tolls setting. Read each time it is asked, so a change through Auto Mod Config takes hold without the window opening.
    /// The one place every toll asks whether it applies.
    /// </summary>
    public static bool Enabled => MakersMarkSettingsMod.Settings.voidTollsEnabled;

    /// <summary>True when the item carries an effect that has the toll. Always false with tolls off.</summary>
    public static bool Has(Thing item, LostToll toll)
    {
        if (!Enabled || item == null || toll == LostToll.None) return false;
        return (LostEffects.Mask(item) & Mask(toll)) != 0UL;
    }

    private static ulong[] masks;

    /// <summary>The effects that carry the toll, as bits of an item's effect mask (<see cref="LostEffects.Bit"/>). Whatever the setting.</summary>
    public static ulong Mask(LostToll toll)
    {
        if (masks == null)
        {
            var built = new ulong[Enum.GetValues(typeof(LostToll)).Length];
            foreach (var rules in LostEffectsTable.All)
                if (rules.Toll != LostToll.None) built[(int)rules.Toll] |= LostEffects.Bit(rules.Effect);
            masks = built;
        }
        return masks[(int)toll];
    }

    /// <summary>The distinct tolls the item carries, in the order of its effects.</summary>
    public static List<LostToll> Of(Thing item)
    {
        var result = new List<LostToll>();
        if (!Enabled) return result;
        foreach (var effect in LostEffects.Of(item))
        {
            var toll = LostEffectsTable.Of(effect).Toll;
            if (toll != LostToll.None && !result.Contains(toll)) result.Add(toll);
        }
        return result;
    }

    /// <summary>
    /// The first item the pawn wields or wears that carries the toll, or null. A toll counts once per pawn however many items
    /// carry it, so callers ask yes or no and never sum; different tolls on one pawn are each paid.
    /// </summary>
    public static Thing SourceOnPawn(Pawn pawn, LostToll toll)
    {
        return LostEffects.FirstOnPawn(pawn, thing => Has(thing, toll));
    }

    // Asked by the toll thoughts for every pawn with a mood, so it walks the gear itself with nothing allocated.
    public static bool OnPawn(Pawn pawn, LostToll toll) =>
        Enabled && toll != LostToll.None && LostEffects.OnPawn(pawn, Mask(toll));

    /// <summary>The pawn who has the item equipped, or null when it is lying or carried elsewhere.</summary>
    public static Pawn Holder(Thing item) =>
        (item?.ParentHolder as Pawn_EquipmentTracker)?.pawn ?? (item?.ParentHolder as Pawn_ApparelTracker)?.pawn;

    public static string Label(LostToll toll) => ("MakersMark_LostToll_" + toll + "_Label").Translate();

    /// <summary>The mood thought the toll gives, or null for a toll that has none or when its def is not loaded.</summary>
    public static ThoughtDef Thought(LostToll toll) =>
        toll == LostToll.Unease ? LostVoidDefOf.MakersMark_LostUnease
        : toll == LostToll.OtherworldlyHunger ? LostVoidDefOf.MakersMark_LostHunger
        : toll == LostToll.Pull ? LostVoidDefOf.MakersMark_LostPull : null;

    /// <summary>The toll as the info card shows it, such as "-3 mood while equipped".</summary>
    public static string Value(LostToll toll)
    {
        var thought = Thought(toll);
        var mood = thought?.stages?.FirstOrDefault()?.baseMoodEffect;
        return ("MakersMark_LostToll_" + toll + "_Value").Translate(mood.HasValue ? Math.Abs(mood.Value).ToString("0") : "?", thought?.durationDays.ToString("0") ?? "?").Resolve();
    }

    /// <summary>The toll's state on this item, for its inspect line. A toll with no state to show yet returns null.</summary>
    public static string State(Thing item, LostToll toll)
    {
        switch (toll)
        {
            case LostToll.Unease:
                bool active = Holder(item) != null;
                return ("MakersMark_LostToll_" + toll + (active ? "_StateActive" : "_StateIdle")).Translate(Value(toll)).Resolve();
            case LostToll.OtherworldlyHunger:
                return LostHunger.State(item);
            case LostToll.Pull:
                return LostPull.State(item);
            default:
                return null;
        }
    }

    /// <summary>Asks the pawn's situational thoughts to look again, so a toll starts or ends when the gear changes.</summary>
    public static void Refresh(Pawn pawn) => pawn?.needs?.mood?.thoughts?.situational?.Notify_SituationalThoughtsDirty();

    /// <summary>The pawn's weapon or apparel changed: its tolls and the stats its gear's lost effects change are looked at again.</summary>
    public static void GearChanged(Pawn pawn)
    {
        Refresh(pawn);
        LostEffectComps.ClearGearStats(pawn);
    }

    // Whether tolls applied at the last sweep. Not saved: a loaded game with tolls off clears once on its first sweep.
    private static bool wasEnabled = true;

    /// <summary>
    /// Run on each rare-tick sweep. It only compares the setting with the last sweep's; the work happens on the sweep that sees
    /// it change, once. Every tag's toll state goes back to its start (so Pull and hunger timers begin from that moment when
    /// tolls return, and a game saved with tolls off holds nothing stale), and every pawn's situational thoughts are dirtied so
    /// the Unease and hunger thoughts go or return at once. Switching off also clears the Pull withdrawal memory.
    /// </summary>
    public static void Sweep()
    {
        bool enabled = Enabled;
        if (enabled == wasEnabled) return;
        wasEnabled = enabled;
        foreach (var map in Find.Maps)
        {
            Restart(map.listerThings.ThingsInGroup(ThingRequestGroup.Weapon));
            Restart(map.listerThings.ThingsInGroup(ThingRequestGroup.Apparel));
        }
        foreach (var pawn in PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive)
        {
            if (pawn.equipment != null) Restart(pawn.equipment.AllEquipmentListForReading);
            if (pawn.apparel != null) Restart(pawn.apparel.WornApparel);
            if (pawn.inventory != null) Restart(pawn.inventory.innerContainer);
            if (!enabled && LostVoidDefOf.MakersMark_LostPull != null)
                pawn.needs?.mood?.thoughts?.memories?.RemoveMemoriesOfDef(LostVoidDefOf.MakersMark_LostPull);
            Refresh(pawn);
        }
    }

    private static void Restart<T>(IList<T> things) where T : Thing
    {
        for (int i = 0; i < things.Count; i++) Restart(things[i]);
    }

    /// <summary>Puts the toll state of the item's tags back to unstarted: hunger reads as freshly fed, Pull as unattached.</summary>
    private static void Restart(Thing item)
    {
        var comp = CompMakerTags.Of(item);
        if (comp == null) return;
        for (int i = 0; i < comp.Tags.Count; i++)
        {
            var tag = comp.Tags[i];
            var toll = tag.Lost == null ? LostToll.None : LostEffectsTable.Of(tag.Lost.lostEffect).Toll;
            if (toll == LostToll.OtherworldlyHunger) tag.fedUntil = 0;
            else if (toll == LostToll.Pull) { tag.pullAttached = false; tag.pullPawnId = -1; tag.pullTicks = 0; tag.pullAwayTicks = 0; }
        }
    }
}

/// <summary>
/// The base of a toll's situational mood thought: active while the pawn wields or wears an item with the toll, once however many
/// items carry it. The label and description name the item.
/// </summary>
public abstract class ThoughtWorker_LostToll : ThoughtWorker
{
    protected abstract LostToll Toll { get; }

    protected override ThoughtState CurrentStateInternal(Pawn p) =>
        LostTolls.OnPawn(p, Toll) ? ThoughtState.ActiveAtStage(0) : ThoughtState.Inactive;

    public override string PostProcessLabel(Pawn p, string label) => Name(p, label);

    public override string PostProcessDescription(Pawn p, string description) => Name(p, description);

    private string Name(Pawn p, string text)
    {
        var item = LostTolls.SourceOnPawn(p, Toll);
        return text.Formatted(p.Named("PAWN"), (item?.LabelShort ?? "").Named("ITEM"));
    }
}

public sealed class ThoughtWorker_LostUnease : ThoughtWorker_LostToll
{
    protected override LostToll Toll => LostToll.Unease;
}

/// <summary>
/// Equipping or unequipping gear updates the toll thoughts at once, not at the next 100-tick recheck, and drops the pawn's
/// cached value of the stats a lost effect changes.
/// </summary>
[HarmonyPatch(typeof(Pawn_EquipmentTracker), nameof(Pawn_EquipmentTracker.Notify_EquipmentAdded))]
public static class Patch_EquipmentAdded_Tolls
{
    public static void Postfix(Pawn_EquipmentTracker __instance) => LostTolls.GearChanged(__instance.pawn);
}

[HarmonyPatch(typeof(Pawn_EquipmentTracker), nameof(Pawn_EquipmentTracker.Notify_EquipmentRemoved))]
public static class Patch_EquipmentRemoved_Tolls
{
    public static void Postfix(Pawn_EquipmentTracker __instance) => LostTolls.GearChanged(__instance.pawn);
}

[HarmonyPatch(typeof(Pawn_ApparelTracker), nameof(Pawn_ApparelTracker.Notify_ApparelChanged))]
public static class Patch_ApparelChanged_Tolls
{
    public static void Postfix(Pawn_ApparelTracker __instance) => LostTolls.GearChanged(__instance.pawn);
}
