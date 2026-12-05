using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace MakersMark;

/// <summary>
/// The kind of a lost tradition. Each flavour is drawn on its own, so a world's Ancient traditions are never crowded out by a
/// DLC flavour. Add a value here, one row to <see cref="LostFlavours.All"/> and the flavour's defs; nothing else needs to know it.
/// Values are saved by name, so never rename one.
/// </summary>
public enum LostFlavour
{
    /// <summary>Hand-written crafts from before the collapse, each with a bespoke effect and a trait size rolled per world.</summary>
    Ancient,

    /// <summary>Ideology only. No bespoke effect: the trait starts small and grows on the item.</summary>
    Runic,
}

/// <summary>What sets one flavour apart: when it exists, how many a world draws, and which fields of its defs apply.</summary>
public sealed class LostFlavourRules
{
    public LostFlavour Flavour;

    /// <summary>
    /// True when the flavour exists in this game, normally a DLC check such as <c>ModsConfig.IdeologyActive</c>. Its defs load
    /// only then (a load folder for the DLC in LoadFolders.xml), and nothing is drawn when it is false.
    /// </summary>
    public Func<bool> Active;

    /// <summary>How many of the flavour a world draws, at most as many as it has defs. Read when drawing, so a test can change it.</summary>
    public Func<(int Min, int Max)> Count;

    /// <summary>True when the flavour's defs name a bespoke <see cref="LostEffect"/>; false when they must have none.</summary>
    public bool BespokeEffect;

    /// <summary>
    /// True when a world rolls the trait's size once, between the def's min and max percent. False when the def sets a fixed
    /// start and cap instead (<see cref="LostTraditionDef.startPercent"/>, <see cref="LostTraditionDef.capPercent"/>).
    /// </summary>
    public bool RolledSize;

    public string Key => Flavour.ToString();
}

/// <summary>
/// Which words a lost tradition's chain uses. A flavour's wording is data: a Keyed line named like the Ancient one with the
/// flavour added (<c>MakersMark_FragmentFoundText</c> becomes <c>MakersMark_FragmentFoundText_Runic</c>). A line a flavour does
/// not word falls back to the Ancient one, so a new flavour reads right as soon as it has defs and gets its own lines one by one.
/// Quest text is the same in XML: rules in 1.7/Defs/LostTraditions/LostChainDefs.xml that test <c>lostFlavour</c>, and a site part
/// def named <c>MakersMark_LostFragmentStash_</c> and the flavour.
/// </summary>
public static class LostWording
{
    /// <summary>The key to translate for a flavour: its own line when it has one, else the Ancient line.</summary>
    public static string Key(string key, LostFlavour flavour) => Has(key, flavour) ? Own(key, flavour) : key;

    public static string Key(string key, LostTraditionDef def) => Key(key, def?.flavour ?? LostFlavour.Ancient);

    /// <summary>True when the flavour has worded this line itself. Always false for Ancient, whose lines are the base keys.</summary>
    public static bool Has(string key, LostFlavour flavour) => flavour != LostFlavour.Ancient && Own(key, flavour).CanTranslate();

    /// <summary>
    /// A line only flavours word, with no Ancient line behind it (the Ancient text is in a def): the flavour's text, or null. Named
    /// without the mod's key prefix so the translation check does not look for an Ancient key that does not exist.
    /// </summary>
    public static string Own(string name, LostTraditionDef def) =>
        def != null && Has("MakersMark_" + name, def.flavour) ? Own("MakersMark_" + name, def.flavour).Translate().Resolve() : null;

    private static string Own(string key, LostFlavour flavour) => key + "_" + flavour;

    /// <summary>The site part def the flavour's chain uses for an ancient site: its own when it has one, else the Ancient site.</summary>
    public static SitePartDef StashPart(LostFlavour flavour) =>
        (flavour == LostFlavour.Ancient ? null : DefDatabase<SitePartDef>.GetNamedSilentFail("MakersMark_LostFragmentStash_" + flavour))
        ?? LostChainDefOf.MakersMark_LostFragmentStash;
}

/// <summary>The flavours of lost tradition and their rules, in the order a world draws them: Ancient first, so a world's draw of Ancient traditions never moves.</summary>
public static class LostFlavours
{
    public static readonly IReadOnlyList<LostFlavourRules> All = new[]
    {
        new LostFlavourRules
        {
            Flavour = LostFlavour.Ancient, Active = () => true, Count = () => (LostTraditions.MinDrawn, LostTraditions.MaxDrawn),
            BespokeEffect = true, RolledSize = true,
        },
        new LostFlavourRules
        {
            Flavour = LostFlavour.Runic, Active = () => ModsConfig.IdeologyActive, Count = () => (LostTraditions.MinRunicDrawn, LostTraditions.MaxRunicDrawn),
            BespokeEffect = false, RolledSize = false,
        },
    };

    public static LostFlavourRules Of(LostFlavour flavour) => All.First(r => r.Flavour == flavour);

    public static bool Active(LostFlavour flavour) => Of(flavour).Active();
}
