using System;
using System.Collections.Generic;
using System.Linq;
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
    /// True when an ancient danger's loot and a hacked terminal may drop the flavour's first fragment. False for a flavour with its
    /// own source of first fragments, which no other source may draw (see <see cref="LostChains.UnstartedFromLoot"/>).
    /// </summary>
    public bool FromLoot = true;

    /// <summary>
    /// The fewest fragments a def of the flavour may have. Archotech needs 3, so its chain always has a guarded site between the
    /// first and the last fragment to hold the persona core that pays for its first reforge.
    /// </summary>
    public int MinFragments = 2;

    public string Key => Flavour.ToString();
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
        new LostFlavourRules
        {
            Flavour = LostFlavour.Void, Active = () => AnomalyContentEnabled, Count = () => (LostTraditions.MinVoidDrawn, LostTraditions.MaxVoidDrawn),
            BespokeEffect = true, RolledSize = true, FromLoot = false,
        },
        new LostFlavourRules
        {
            // Exactly one per world, and no DLC gates it, so every save draws one on its next load.
            Flavour = LostFlavour.Archotech, Active = () => true, Count = () => (LostTraditions.ArchotechDrawn, LostTraditions.ArchotechDrawn),
            BespokeEffect = true, RolledSize = true, FromLoot = false, MinFragments = 3,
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
