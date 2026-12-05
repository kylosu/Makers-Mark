using System.Collections.Generic;
using Verse;

namespace MakersMark;

/// <summary>
/// A lost tradition: a named craft from before the collapse that no living faction practises. Hand-written, with a fixed
/// category and trait and its lore as the description; only the trait's size is rolled, once per world, when the world draws its
/// lost traditions (<see cref="LostTraditions"/>). Larger than a faction's trait, and on gear of any tech level. Not sealed, and
/// its fields are open, so later features (effects, reforging costs, fragments) and other mods can add to it.
/// </summary>
public class LostTraditionDef : Def
{
    /// <summary>The gear category it goes on.</summary>
    public GearCategory category = GearCategory.None;

    /// <summary>
    /// The trait, one of the faction traits for its category. Reusing it means the tag changes the same stat in the same way and
    /// shrinks against a faction tag on that stat; only the size differs.
    /// </summary>
    public CraftBonusDef bonus;

    /// <summary>
    /// Which kind of lost tradition it is. It sets whether the def has a bespoke effect and whether its size is rolled
    /// (<see cref="LostFlavours"/>), and a world draws each flavour separately. Defs of a DLC flavour live in that DLC's load folder.
    /// </summary>
    public LostFlavour flavour = LostFlavour.Ancient;

    /// <summary>The def of that name, or null for a null or unknown name (a def a removed mod added).</summary>
    public static LostTraditionDef Named(string defName) => defName == null ? null : DefDatabase<LostTraditionDef>.GetNamedSilentFail(defName);

    /// <summary>The flavour's rules.</summary>
    public LostFlavourRules Rules => LostFlavours.Of(flavour);

    /// <summary>The whole-percent range the trait's size is rolled in, larger than any faction's. For flavours that roll their size.</summary>
    public int minPercent = 20;
    public int maxPercent = 25;

    /// <summary>The whole-percent size a new tag starts at, and the one it grows to. For flavours that do not roll their size.</summary>
    public int startPercent = 10;
    public int capPercent = 30;

    /// <summary>True when a tag of this def grows on its item from <see cref="startPercent"/> to <see cref="capPercent"/>: a flavour that does not roll its size.</summary>
    public bool Grows => !Rules.RolledSize;

    /// <summary>The deed a growing tag counts. Left out, a weapon counts kills and apparel counts days worn (<see cref="Deed"/>).</summary>
    public GrowthDeed deed = GrowthDeed.Default;

    /// <summary>How many deeds take a growing tag from its start to its cap; 0 or left out is the deed's own default (<see cref="DeedCount"/>).</summary>
    public int deedCount;

    /// <summary>For the long-range kills deed: the share of the weapon's own range a kill must be made from.</summary>
    public float rangeShare = 0.75f;

    /// <summary>For the hits absorbed deed: the least damage that must reach the piece for a hit to count, so scratches don't.</summary>
    public float minHitDamage = 5f;

    /// <summary>The deed a growing tag counts, with the default resolved by category.</summary>
    public GrowthDeed Deed => deed != GrowthDeed.Default ? deed : category.IsApparel() ? GrowthDeed.DaysWorn : GrowthDeed.Kills;

    /// <summary>How many deeds reach the cap, with the default resolved by deed.</summary>
    public int DeedCount => deedCount > 0 ? deedCount : RunicGrowth.DefaultCount(Deed);

    /// <summary>The smallest and largest size a new tag of this def can have: its rolled range, or its fixed start.</summary>
    public int NewTagMin => Rules.RolledSize ? minPercent : startPercent;
    public int NewTagMax => Rules.RolledSize ? maxPercent : startPercent;

    /// <summary>The smallest body size of an animal that counts as big game, for the Big game damage effect. Set in XML.</summary>
    public float minTargetBodySize = 0f;

    /// <summary>
    /// The chance a hit gives a target of normal psychic sensitivity for the Psychic panic effect, before the target's own
    /// sensitivity scales it. Set in XML, so a def on a faster weapon can carry a lower one.
    /// </summary>
    public float panicChance = 0f;

    /// <summary>
    /// How many fragments it is split into, at least 2. The first lies in an ancient danger and the last is held by a settlement;
    /// each one between lies in its own ancient archive site, found one after another.
    /// </summary>
    public int fragments = 3;

    /// <summary>The bespoke effect it gives its item, which no faction can roll. Required, except for a flavour with none.</summary>
    public LostEffect lostEffect = LostEffect.None;

    /// <summary>The lost tradition with its trait size rolled within the def's range, or at its fixed start.</summary>
    public Tradition Roll() => Tradition.ForLost(this, Rules.RolledSize ? Rand.RangeInclusive(minPercent, maxPercent) : startPercent);

    /// <summary>The first sentence of the lore, for a letter.</summary>
    public string LoreLine()
    {
        var text = description ?? "";
        int end = text.IndexOf(". ", System.StringComparison.Ordinal);
        return end < 0 ? text : text.Substring(0, end + 1);
    }

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (var error in base.ConfigErrors()) yield return error;
        if (category == GearCategory.None) yield return "no category"; // not translated
        if (bonus == null) yield return "no bonus"; // not translated
        else if (!bonus.categories.Contains(category)) yield return "a bonus that is not rolled in its category"; // not translated
        if (!Rules.BespokeEffect)
        {
            if (lostEffect != LostEffect.None) yield return $"an effect, which the {flavour} flavour has none of"; // not translated
        }
        else if (lostEffect == LostEffect.None) yield return "no effect"; // not translated
        else if (category != GearCategory.None && !LostEffectsTable.Of(lostEffect).Fits(category))
            yield return $"the effect {lostEffect} does nothing useful on {category} gear; see docs/lost-traditions.md"; // not translated
        if (lostEffect == LostEffect.BigGameDamage && minTargetBodySize <= 0f) yield return "no minTargetBodySize for Big game damage"; // not translated
        if (lostEffect == LostEffect.PsychicPanic && (panicChance <= 0f || panicChance > 1f)) yield return "no panicChance between 0 and 1 for Psychic panic"; // not translated
        if (fragments < Rules.MinFragments) yield return $"fewer than {Rules.MinFragments} fragments"; // not translated
        if (Rules.RolledSize)
        {
            if (minPercent <= 0 || maxPercent < minPercent) yield return "an invalid percent range"; // not translated
        }
        else
        {
            if (startPercent <= 0 || capPercent <= startPercent) yield return "a start that is not below its cap"; // not translated
            if (deedCount < 0) yield return "a negative deed count"; // not translated
            if (rangeShare <= 0f || rangeShare > 1f) yield return "a range share outside 0 to 1"; // not translated
            if (category != GearCategory.None && !RunicGrowth.Fits(Deed, category)) yield return $"the deed {Deed} does not fit {category} gear"; // not translated
        }
        if (!Grows && deed != GrowthDeed.Default) yield return $"a deed, which the {flavour} flavour does not grow by"; // not translated
    }
}
