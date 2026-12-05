using HarmonyLib;
using RimWorld;
using Verse;

namespace MakersMark;

/// <summary>
/// The deed a growing (Runic) tag counts. Each def names one in XML; <see cref="Default"/> resolves by category
/// (<see cref="LostTraditionDef.Deed"/>). Whatever the deed, a tag saves only its count. Saved by name in defs, so never rename one.
/// </summary>
public enum GrowthDeed
{
    /// <summary>Left out of the def: kills on a weapon, days worn on apparel.</summary>
    Default,
    /// <summary>A kill of a hostile humanlike or mechanoid made with the weapon while it is wielded.</summary>
    Kills,
    /// <summary>A kill that counts as a kill, made from far enough away.</summary>
    LongRangeKills,
    /// <summary>A day the apparel is worn.</summary>
    DaysWorn,
    /// <summary>A hostile's hit the apparel's own armour turns aside.</summary>
    HitsAbsorbed,
}

/// <summary>
/// Growth: a Runic tag's bonus climbs from its def's start to its cap as its item does its deed. The count is saved on the tag
/// (<see cref="Tradition.deeds"/>), so it stays with the item whoever carries it.
/// </summary>
public static class RunicGrowth
{
    /// <summary>How many of the deed take a tag to its cap when the def does not say.</summary>
    public static int DefaultCount(GrowthDeed deed)
    {
        switch (deed)
        {
            case GrowthDeed.LongRangeKills: return 30;
            case GrowthDeed.DaysWorn: return 60;
            case GrowthDeed.HitsAbsorbed: return 100;
            default: return 50;
        }
    }

    /// <summary>True when the deed can happen to gear of the category: kills on weapons, wear and hits on apparel.</summary>
    public static bool Fits(GrowthDeed deed, GearCategory category)
    {
        switch (deed)
        {
            case GrowthDeed.Kills:
            case GrowthDeed.LongRangeKills:
                return category.IsWeapon();
            case GrowthDeed.DaysWorn:
            case GrowthDeed.HitsAbsorbed:
                return category.IsApparel();
            default:
                return false;
        }
    }

    /// <summary>
    /// Fully awakens a tag that reached its cap: marks it, so this happens once per tag, and sends one letter naming the item.
    /// The one place an awakening happens.
    /// </summary>
    public static void Awaken(Thing item, Tradition tag)
    {
        if (tag.awakened) return;
        tag.awakened = true;
        var def = tag.Lost;
        if (def == null || Find.LetterStack == null) return;
        var target = item.SpawnedParentOrMe;
        Find.LetterStack.ReceiveLetter("MakersMark_RunicAwakened_Label".Translate(),
            "MakersMark_RunicAwakened_Text".Translate(item.LabelCap, tag.DisplayName, def.capPercent), LetterDefOf.PositiveEvent,
            target != null ? new LookTargets(target) : LookTargets.Invalid);
    }

    /// <summary>The info card line for a growing tag: its size now, its cap and its progress, or that it is fully awakened.</summary>
    public static StatDrawEntry CardLine(Tradition tag)
    {
        var def = tag.Lost;
        string deed = def.Deed.ToString();
        string value = tag.awakened
            ? "MakersMark_RunicGrowth_Awakened".Translate(tag.CurrentPercent).Resolve()
            : "MakersMark_RunicGrowth_Value".Translate(tag.CurrentPercent, def.capPercent,
                ("MakersMark_RunicDeed_" + deed).Translate(tag.deeds, def.DeedCount)).Resolve();
        string description = "MakersMark_RunicGrowth_Desc".Translate(tag.DisplayName, def.startPercent, def.capPercent).Resolve()
            + "\n\n" + ("MakersMark_RunicDeed_" + deed + "_Desc").Translate(def.DeedCount).Resolve();
        return new StatDrawEntry(StatCategoryDefOf.Basics, "MakersMark_RunicGrowth_Label".Translate(tag.DisplayName), value, description, 4898);
    }
}

/// <summary>
/// Kills: a kill made with a wielded weapon that has a tag growing by kills counts once the victim is dead. The victim is read
/// before it dies, while it still has its faction and prisoner state. Animals, prisoners, executions and a death with no damage
/// (bleeding out) do not count.
/// </summary>
[HarmonyPatch(typeof(Pawn), nameof(Pawn.Kill))]
public static class Patch_Pawn_Kill_RunicGrowth
{
    public static void Prefix(Pawn __instance, DamageInfo? dinfo, out ThingWithComps __state)
    {
        __state = null;
        if (!dinfo.HasValue || __instance.Dead) return;
        var weapon = LostEffects.WieldedWeapon(dinfo.Value);
        if (weapon == null || CompMakerTags.Of(weapon)?.GrowsBy(GrowthDeed.Kills) != true) return;
        if (Counts(__instance, dinfo.Value)) __state = weapon;
    }

    public static void Postfix(Pawn __instance, ThingWithComps __state)
    {
        if (__state != null && __instance.Dead) CompMakerTags.Of(__state)?.Grow(GrowthDeed.Kills);
    }

    /// <summary>True when killing the victim this way counts: a hostile humanlike or mechanoid, not a prisoner, not executed.</summary>
    public static bool Counts(Pawn victim, DamageInfo dinfo)
    {
        var race = victim.RaceProps;
        if (race == null || !(race.Humanlike || race.IsMechanoid)) return false;
        if (victim.IsPrisoner || dinfo.Def == DamageDefOf.ExecutionCut) return false;
        return dinfo.Instigator != null && victim.HostileTo(dinfo.Instigator);
    }
}
