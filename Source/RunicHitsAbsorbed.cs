using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace MakersMark;

/// <summary>
/// The hit being applied to a pawn, which <c>ArmorUtility.ApplyArmor</c> cannot see: it has no <see cref="DamageInfo"/>, and the
/// damage it sends to the armour piece has no instigator. Set for the whole of one hit (all the parts it reaches), so a piece
/// counts at most once per hit however many parts the hit spreads to.
/// </summary>
public static class RunicHit
{
    private static DamageInfo? current;
    private static Pawn target;
    private static readonly List<Thing> counted = new List<Thing>();

    /// <summary>Starts a hit on the pawn unless one is already running (armour's own damage never reaches here: it hits a non-pawn).</summary>
    public static bool Begin(DamageInfo dinfo, Pawn pawn)
    {
        if (target != null) return false;
        current = dinfo;
        target = pawn;
        counted.Clear();
        return true;
    }

    public static void End()
    {
        current = null;
        target = null;
        counted.Clear();
    }

    /// <summary>
    /// True when this layer's turning of the hit counts for its growth: the hit is a hostile humanlike's or mechanoid's external
    /// violence on the wearer, the damage reaching the piece is at least <paramref name="minDamage"/>, and the piece has not counted
    /// this hit already. Marks the piece as counted.
    /// </summary>
    public static bool Counts(Pawn wearer, Thing armour, float damageReaching, float minDamage)
    {
        if (!current.HasValue || wearer != target || damageReaching < minDamage) return false;
        var dinfo = current.Value;
        if (dinfo.Instigator is not Pawn attacker) return false;
        var race = attacker.RaceProps;
        if (race == null || !(race.Humanlike || race.IsMechanoid)) return false;
        if (dinfo.Def == null || !dinfo.Def.ExternalViolenceFor(wearer) || !attacker.HostileTo(wearer)) return false;
        if (counted.Contains(armour)) return false;
        counted.Add(armour);
        return true;
    }
}

/// <summary>Holds the hit for the armour patch below. Patches the public override, which wraps every part the hit reaches.</summary>
[HarmonyPatch(typeof(DamageWorker_AddInjury), nameof(DamageWorker_AddInjury.Apply))]
public static class Patch_DamageWorker_AddInjury_Apply_RunicHit
{
    public static void Prefix(DamageInfo dinfo, Thing thing, out bool __state)
    {
        __state = thing is Pawn pawn && RunicHit.Begin(dinfo, pawn);
    }

    // A finalizer, so a hit that throws still clears the context.
    public static void Finalizer(bool __state)
    {
        if (__state) RunicHit.End();
    }
}

/// <summary>
/// Hits absorbed: a worn piece with a tag growing by hits counts a hit its own armour turns aside (the damage is deflected or
/// halved). A hit that passes unchanged, and one an outer layer deflected before it reached the piece, do not count.
/// </summary>
[HarmonyPatch(typeof(ArmorUtility), "ApplyArmor")]
public static class Patch_ArmorUtility_ApplyArmor_RunicGrowth
{
    public static void Prefix(float damAmount, out float __state) => __state = damAmount;

    public static void Postfix(float damAmount, Thing armorThing, Pawn pawn, float __state)
    {
        if (armorThing == null || damAmount >= __state) return;
        var comp = CompMakerTags.Of(armorThing);
        if (comp == null || !comp.GrowsBy(GrowthDeed.HitsAbsorbed)) return;
        if (RunicHit.Counts(pawn, armorThing, __state, MinHitDamage(comp))) comp.Grow(GrowthDeed.HitsAbsorbed);
    }

    /// <summary>The smallest damage reaching the piece that counts, from the def of the tag that grows by hits.</summary>
    public static float MinHitDamage(CompMakerTags comp)
    {
        foreach (var tag in comp.Tags)
            if (tag.Lost is { } def && def.Grows && def.Deed == GrowthDeed.HitsAbsorbed) return def.minHitDamage;
        return 5f;
    }
}
