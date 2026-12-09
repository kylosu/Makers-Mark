using System.Linq;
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

/// <summary>The rule pack the names of awakened Runic items come from (1.7/Defs/LostTraditions/RunicNameRules.xml).</summary>
[DefOf]
public static class RunicNameDefOf
{
    public static RulePackDef MakersMark_RunicName;

    static RunicNameDefOf() { DefOfHelper.EnsureInitializedInCtor(typeof(RunicNameDefOf)); }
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
        if (def == null) return;
        // The item's label before it takes the name, so the letter can set the name in front of it whether or not the item shows it
        // (a relic keeps its own label).
        string plainLabel = item.LabelCap;
        tag.runicName = MakeName();
        if (Find.LetterStack == null) return;
        var target = item.SpawnedParentOrMe;
        Find.LetterStack.ReceiveLetter("MakersMark_RunicAwakened_Label".Translate(),
            "MakersMark_RunicAwakened_Text".Translate(Labelled(tag.runicName, plainLabel), tag.DisplayName, def.capPercent), LetterDefOf.PositiveEvent,
            target != null ? new LookTargets(target) : LookTargets.Invalid);
    }

    /// <summary>A new name for an awakened item, from the mod's rule pack. Never empty.</summary>
    public static string MakeName()
    {
        var pack = RunicNameDefOf.MakersMark_RunicName;
        string name = pack == null ? null : NameGenerator.GenerateName(pack, s => !s.NullOrEmpty());
        return name.NullOrEmpty() ? "MakersMark_RunicName_Fallback".Translate().Resolve() : name;
    }

    /// <summary>The item's label with its awakened name set in front, such as "Oathbreaker (steel longsword)". The format is translated so a language can place the name as it needs.</summary>
    public static string Labelled(string name, string label) => "MakersMark_RunicName_Label".Translate(name, label).Resolve();

    /// <summary>
    /// Gives a tag that is already awakened, in a save from before names, the name it would have been given. Seeded by the item, so the
    /// name does not change if the load is repeated.
    /// </summary>
    public static void NameOnLoad(Thing item, Tradition tag)
    {
        if (!tag.awakened || !tag.runicName.NullOrEmpty() || !tag.Grows) return;
        Rand.PushState(Gen.HashCombineInt(item.thingIDNumber, 0x52756E6E));
        try { tag.runicName = MakeName(); }
        finally { Rand.PopState(); }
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
    /// <summary>What the prefix saw for the postfix: the weapon, and which deeds the kill counts for.</summary>
    public struct Kill
    {
        public ThingWithComps weapon;
        public bool kill, longRange, feeds;
    }

    public static void Prefix(Pawn __instance, DamageInfo? dinfo, out Kill __state)
    {
        __state = default;
        if (!dinfo.HasValue || __instance.Dead) return;
        var weapon = LostEffects.WieldedWeapon(dinfo.Value);
        var comp = weapon == null ? null : CompMakerTags.Of(weapon);
        if (comp == null) return;
        __state.weapon = weapon;
        // Otherworldly hunger: any victim feeds the weapon, animals and prisoners included.
        __state.feeds = (comp.EffectMask & LostTolls.Mask(LostToll.OtherworldlyHunger)) != 0UL;
        if (!Counts(__instance, dinfo.Value)) return;
        __state.kill = comp.GrowsBy(GrowthDeed.Kills);
        // Measured now, while the victim is still where the player sees it fall.
        __state.longRange = comp.GrowsBy(GrowthDeed.LongRangeKills) && dinfo.Value.Instigator is Pawn killer && FarEnough(killer, __instance, weapon, comp);
    }

    public static void Postfix(Pawn __instance, Kill __state)
    {
        if (__state.weapon == null || !__instance.Dead) return;
        var comp = CompMakerTags.Of(__state.weapon);
        if (__state.feeds) LostHunger.Feed(__state.weapon);
        if (__state.kill) comp?.Grow(GrowthDeed.Kills);
        if (__state.longRange) comp?.Grow(GrowthDeed.LongRangeKills);
    }

    /// <summary>True when the killer stood at least the def's share of the weapon's own range (its first verb's) from the victim.</summary>
    public static bool FarEnough(Pawn killer, Pawn victim, Thing weapon, CompMakerTags comp)
    {
        float range = weapon.def.Verbs.FirstOrDefault()?.range ?? 0f;
        float share = 0.75f;
        foreach (var tag in comp.Tags)
            if (tag.Lost is { } def && def.Grows && def.Deed == GrowthDeed.LongRangeKills) { share = def.rangeShare; break; }
        return range > 0f && (killer.Position - victim.PositionHeld).LengthHorizontal >= range * share;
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
