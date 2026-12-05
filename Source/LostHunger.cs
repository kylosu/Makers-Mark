using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace MakersMark;

/// <summary>The numbers of Lifedrain and its toll, Otherworldly hunger, set in XML (Anomaly only).</summary>
public class LostVoidSettingsDef : Def
{
    /// <summary>The share of the damage a hit with Lifedrain heals the wielder for.</summary>
    public float lifedrainShare = 0.2f;

    /// <summary>How many days a kill keeps a weapon with Otherworldly hunger fed.</summary>
    public int hungerDays = 10;
}

/// <summary>
/// Otherworldly hunger, Lifedrain's toll. Each hungry-toll tag keeps its own timer, <see cref="Tradition.fedUntil"/>, saved with the
/// tag. A kill made with the weapon feeds every such tag on it, whoever the victim; a tag that is not fed in time is hungry: its
/// effect stops (its stat stays) and the wielder gets the hunger thought.
/// </summary>
public static class LostHunger
{
    public static float Share => LostVoidDefOf.MakersMark_LostVoidSettings?.lifedrainShare ?? 0.2f;

    public static int Days => LostVoidDefOf.MakersMark_LostVoidSettings?.hungerDays ?? 10;

    private static int Now => Find.TickManager?.TicksGame ?? 0;

    /// <summary>The item's tags, within its slots, whose effect has Otherworldly hunger.</summary>
    public static List<Tradition> Tags(Thing item)
    {
        var result = new List<Tradition>();
        var comp = CompMakerTags.Of(item);
        if (comp == null) return result;
        int count = Math.Min(comp.Tags.Count, comp.SlotCapacity);
        for (int i = 0; i < count; i++)
        {
            var def = comp.Tags[i].Lost;
            if (def != null && LostTolls.For(def.lostEffect) == LostToll.OtherworldlyHunger) result.Add(comp.Tags[i]);
        }
        return result;
    }

    /// <summary>Starts the tag's timer full. A tag with no timer yet reads as fed and starts it when first looked at.</summary>
    public static void Start(Tradition tag)
    {
        if (Find.TickManager == null) return;
        tag.fedUntil = Now + Days * GenDate.TicksPerDay;
    }

    /// <summary>Ticks of the tag's timer left, 0 when hungry.</summary>
    public static int TicksLeft(Tradition tag)
    {
        if (tag.fedUntil == 0) Start(tag);
        return Math.Max(0, tag.fedUntil - Now);
    }

    public static bool IsHungry(Tradition tag) => tag.fedUntil != 0 && TicksLeft(tag) <= 0;

    /// <summary>True when the item has a hungry tag.</summary>
    public static bool Hungry(Thing item)
    {
        foreach (var tag in Tags(item))
            if (IsHungry(tag)) return true;
        return false;
    }

    /// <summary>True when the item has the effect and every tag giving it is fed: the effect works.</summary>
    public static bool Fed(Thing item, LostEffect effect)
    {
        var comp = CompMakerTags.Of(item);
        if (comp == null) return false;
        int count = Math.Min(comp.Tags.Count, comp.SlotCapacity);
        for (int i = 0; i < count; i++)
            if (comp.Tags[i].Lost?.lostEffect == effect && !IsHungry(comp.Tags[i])) return true;
        return false;
    }

    /// <summary>A kill: refills every hunger timer on the item and tells its holder's mood.</summary>
    public static void Feed(Thing item)
    {
        var tags = Tags(item);
        if (tags.Count == 0) return;
        foreach (var tag in tags) Start(tag);
        LostTolls.Refresh(LostTolls.Holder(item));
    }

    /// <summary>The first item the pawn wields or wears that is hungry, or null.</summary>
    public static Thing HungryOnPawn(Pawn pawn)
    {
        var weapon = pawn?.equipment?.Primary;
        if (weapon != null && Hungry(weapon)) return weapon;
        var worn = pawn?.apparel?.WornApparel;
        if (worn != null)
            for (int i = 0; i < worn.Count; i++)
                if (Hungry(worn[i])) return worn[i];
        return null;
    }

    /// <summary>The inspect line: "Fed: 6 days left" or "Hungry". Shows the shortest timer among the item's hunger tags.</summary>
    public static string State(Thing item)
    {
        var tags = Tags(item);
        if (tags.Count == 0) return null;
        int least = int.MaxValue;
        foreach (var tag in tags) least = Math.Min(least, TicksLeft(tag));
        if (least <= 0) return "MakersMark_LostToll_OtherworldlyHunger_StateHungry".Translate().Resolve();
        int days = (least + GenDate.TicksPerDay - 1) / GenDate.TicksPerDay;
        return "MakersMark_LostToll_OtherworldlyHunger_StateFed".Translate(days).Resolve();
    }

    /// <summary>
    /// Heals the pawn's wounds by <paramref name="amount"/> of severity, worst first. Old scars and missing parts are not wounds
    /// and stay.
    /// </summary>
    public static void Heal(Pawn pawn, float amount)
    {
        var hediffs = pawn?.health?.hediffSet?.hediffs;
        if (hediffs == null || amount <= 0f) return;
        var wounds = new List<Hediff_Injury>();
        for (int i = 0; i < hediffs.Count; i++)
            if (hediffs[i] is Hediff_Injury injury && !injury.IsPermanent()) wounds.Add(injury);
        wounds.Sort((a, b) => b.Severity.CompareTo(a.Severity));
        foreach (var wound in wounds)
        {
            if (amount <= 0f) break;
            float part = Math.Min(amount, wound.Severity);
            wound.Heal(part);
            amount -= part;
        }
    }
}

/// <summary>Lifedrain: a wounding hit from the wielder's own fed weapon heals the wielder's wounds by a share of the damage dealt.</summary>
[HarmonyPatch(typeof(Pawn), nameof(Pawn.PostApplyDamage))]
public static class Patch_Pawn_PostApplyDamage_Lifedrain
{
    public static void Postfix(DamageInfo dinfo, float totalDamageDealt)
    {
        if (totalDamageDealt <= 0f) return;
        var weapon = LostEffects.WeaponWith(dinfo, LostEffect.Lifedrain);
        if (weapon == null || !LostHunger.Fed(weapon, LostEffect.Lifedrain)) return;
        LostHunger.Heal(dinfo.Instigator as Pawn, totalDamageDealt * LostHunger.Share);
    }
}

/// <summary>The hunger mood thought: active while the pawn wields or wears an item that is hungry. It names that item.</summary>
public sealed class ThoughtWorker_LostHunger : ThoughtWorker
{
    protected override ThoughtState CurrentStateInternal(Pawn p) =>
        LostHunger.HungryOnPawn(p) != null ? ThoughtState.ActiveAtStage(0) : ThoughtState.Inactive;

    public override string PostProcessLabel(Pawn p, string label) => Name(p, label);

    public override string PostProcessDescription(Pawn p, string description) => Name(p, description);

    private static string Name(Pawn p, string text) =>
        text.Formatted(p.Named("PAWN"), (LostHunger.HungryOnPawn(p)?.LabelShort ?? "").Named("ITEM"));
}
