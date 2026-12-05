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

    /// <summary>Anomaly only, drawn only when the Anomaly playstyle enables its content. A bespoke effect and a rolled size, as Ancient.</summary>
    Void,

    /// <summary>Base game, no DLC. One per world, with a bespoke psychic effect and a size rolled larger than Ancient, a longer chain and its own first-fragment source.</summary>
    Archotech,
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

    /// <summary>
    /// True when an ancient danger's loot may drop the flavour's first fragment. False for a flavour with its own source of
    /// first fragments, which no other source may draw (see <see cref="LostChains.UnstartedFromLoot"/>).
    /// </summary>
    public bool FromLoot;

    /// <summary>True when a hacked ancient terminal may drop the flavour's first fragment (Ancient only).</summary>
    public bool FromTerminal;

    /// <summary>True when a successful relic hunt gives the flavour's first fragment (Runic only).</summary>
    public bool FromRelicHunt;

    /// <summary>True when destroying an archotech device on a home map gives the flavour's first fragment (Archotech only).</summary>
    public bool FromDevice;

    /// <summary>What one reforge with a tradition of the flavour uses up. Flavours may share one (Ancient and Runic both use relic parts).</summary>
    public ReforgeSupply Supply = ReforgeSupplies.RelicPart;

    /// <summary>
    /// The fewest fragments a def of the flavour may have. Archotech needs 3, so its chain always has a guarded site between the
    /// first and the last fragment to hold the persona core that pays for its first reforge.
    /// </summary>
    public int MinFragments = 2;

    /// <summary>
    /// The site part tag the lost chain quest uses to pick the threat that guards the flavour's archive site (<see cref="QuestNode_GetLostSiteParts"/>).
    /// Core's item stash threat by default; a flavour with its own guard names a tag its own site part carries.
    /// </summary>
    public string GuardTag = "ItemStashQuestThreat";

    /// <summary>The guard tag of Archotech chains: Core's sleeping mechanoids and, with Royalty, the mech cluster carry it (1.7/Patches/ArchotechGuard.xml).</summary>
    public const string ArchotechGuardTag = "MakersMarkArchotechGuard";

    public string Key => Flavour.ToString();
}

/// <summary>
/// The item a reforge with a lost flavour's tradition uses up, and the words that name it: the "none in reach" reason and short
/// label, the "not enough" reason, the cost line and the hint on where to find one. Flavours that name the same supply share the
/// object, and two picks share a count when theirs is the same object.
/// </summary>
public sealed class ReforgeSupply
{
    /// <summary>The item's def, looked up when read so a supply from a DLC is null without that DLC.</summary>
    public Func<ThingDef> Def;

    /// <summary>
    /// Keyed texts. <see cref="CostKey"/> takes {0} the picks needing it and {1} the colony's count; <see cref="NotEnoughKey"/> takes
    /// {0} the number needed.
    /// </summary>
    public string NoneKey, ShortKey, NotEnoughKey, CostKey, HintKey;

    public bool IsSupply(Thing thing) => thing != null && Def() is { } def && thing.def == def;

    /// <summary>How many lie in the colony's reach on the map, not forbidden.</summary>
    public int Count(Map map)
    {
        var def = Def();
        if (map == null || def == null) return 0;
        int total = 0;
        foreach (var t in map.listerThings.ThingsOfDef(def))
            if (!t.IsForbidden(Faction.OfPlayer)) total += t.stackCount;
        return total;
    }
}

/// <summary>The supplies a lost flavour can name in <see cref="LostFlavourRules.Supply"/>. A new flavour adds one here.</summary>
public static class ReforgeSupplies
{
    /// <summary>The ancient relic part, found in ancient dangers.</summary>
    public static readonly ReforgeSupply RelicPart = new ReforgeSupply
    {
        Def = () => MakersMarkRelicDefOf.MakersMark_RelicPart,
        NoneKey = "MakersMark_ReforgeNoRelicPart", ShortKey = "MakersMark_ReforgeShortNoRelicPart",
        NotEnoughKey = "MakersMark_ReforgeNotEnoughRelicParts", CostKey = "MakersMark_ReforgeCostRelicPart", HintKey = "MakersMark_RelicPartHint",
    };

    /// <summary>Anomaly's shard.</summary>
    public static readonly ReforgeSupply Shard = new ReforgeSupply
    {
        Def = () => DefDatabase<ThingDef>.GetNamedSilentFail("Shard"),
        NoneKey = "MakersMark_ReforgeNoShard", ShortKey = "MakersMark_ReforgeShortNoShard",
        NotEnoughKey = "MakersMark_ReforgeNotEnoughShards", CostKey = "MakersMark_ReforgeCostShard", HintKey = "MakersMark_ShardHint",
    };

    /// <summary>The vanilla persona core.</summary>
    public static readonly ReforgeSupply PersonaCore = new ReforgeSupply
    {
        Def = () => DefDatabase<ThingDef>.GetNamedSilentFail("AIPersonaCore"),
        NoneKey = "MakersMark_ReforgeNoPersonaCore", ShortKey = "MakersMark_ReforgeShortNoPersonaCore",
        NotEnoughKey = "MakersMark_ReforgeNotEnoughPersonaCores", CostKey = "MakersMark_ReforgeCostPersonaCore", HintKey = "MakersMark_PersonaCoreHint",
    };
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
            BespokeEffect = true, RolledSize = true, FromLoot = true, FromTerminal = true,
        },
        new LostFlavourRules
        {
            Flavour = LostFlavour.Runic, Active = () => ModsConfig.IdeologyActive, Count = () => (LostTraditions.MinRunicDrawn, LostTraditions.MaxRunicDrawn),
            BespokeEffect = false, RolledSize = false, FromLoot = true, FromRelicHunt = true,
        },
        new LostFlavourRules
        {
            Flavour = LostFlavour.Void, Active = () => AnomalyContentEnabled, Count = () => (LostTraditions.MinVoidDrawn, LostTraditions.MaxVoidDrawn),
            BespokeEffect = true, RolledSize = true, GuardTag = "MakersMarkVoidGuard", Supply = ReforgeSupplies.Shard,
        },
        new LostFlavourRules
        {
            // Exactly one per world, and no DLC gates it, so every save draws one on its next load. Active only while there are defs to
            // draw, so a load with none does not mark the flavour drawn and a later load with them still draws one.
            Flavour = LostFlavour.Archotech, Active = () => DefDatabase<LostTraditionDef>.AllDefsListForReading.Any(d => d.flavour == LostFlavour.Archotech && d.bonus != null), Count = () => (LostTraditions.ArchotechDrawn, LostTraditions.ArchotechDrawn),
            BespokeEffect = true, RolledSize = true, FromDevice = true, MinFragments = 3, Supply = ReforgeSupplies.PersonaCore,
            GuardTag = LostFlavourRules.ArchotechGuardTag,
        },
    };

    /// <summary>
    /// True with Anomaly when the storyteller's Anomaly playstyle enables Anomaly content (Standard or Ambient horror, not
    /// "Anomaly incidents disabled"). Read at each draw, so a save switched to a playstyle with content draws on its next load.
    /// </summary>
    public static bool AnomalyContentEnabled =>
        ModsConfig.AnomalyActive && Find.Storyteller?.difficulty?.AnomalyPlaystyleDef?.enableAnomalyContent == true;

    public static LostFlavourRules Of(LostFlavour flavour) => All.First(r => r.Flavour == flavour);

    public static bool Active(LostFlavour flavour) => Of(flavour).Active();
}
