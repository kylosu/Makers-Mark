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

    /// <summary>The flavour's rules.</summary>
    public LostFlavourRules Rules => LostFlavours.Of(flavour);

    /// <summary>The whole-percent range the trait's size is rolled in, larger than any faction's. For flavours that roll their size.</summary>
    public int minPercent = 20;
    public int maxPercent = 25;

    /// <summary>The whole-percent size a new tag starts at, and the one it grows to. For flavours that do not roll their size.</summary>
    public int startPercent = 10;
    public int capPercent = 30;

    /// <summary>The smallest and largest size a new tag of this def can have: its rolled range, or its fixed start.</summary>
    public int NewTagMin => Rules.RolledSize ? minPercent : startPercent;
    public int NewTagMax => Rules.RolledSize ? maxPercent : startPercent;

    /// <summary>The smallest body size of an animal that counts as big game, for the Big game damage effect. Set in XML.</summary>
    public float minTargetBodySize = 0f;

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
        else if (category != GearCategory.None && !LostEffects.Fits(lostEffect, category))
            yield return $"the effect {lostEffect} does nothing useful on {category} gear; see docs/lost-traditions.md"; // not translated
        if (lostEffect == LostEffect.BigGameDamage && minTargetBodySize <= 0f) yield return "no minTargetBodySize for Big game damage"; // not translated
        if (fragments < 2) yield return "fewer than 2 fragments"; // not translated
        if (Rules.RolledSize)
        {
            if (minPercent <= 0 || maxPercent < minPercent) yield return "an invalid percent range"; // not translated
        }
        else if (startPercent <= 0 || capPercent <= startPercent) yield return "a start that is not below its cap"; // not translated
    }
}
