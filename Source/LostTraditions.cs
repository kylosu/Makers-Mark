using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld.Planet;
using Verse;

namespace MakersMark;

/// <summary>
/// The lost traditions this world holds: a few drawn from the defs without repeats, each with its trait size rolled once. They
/// are drawn when the world is made, or on the first load of a save from before lost traditions. Drawing one does not teach it:
/// the colony learns a lost tradition through <see cref="ColonyTraditions.Learn"/>, like any other.
/// </summary>
public sealed class LostTraditions : WorldComponent
{
    /// <summary>How many Ancient lost traditions a world draws, at most as many as there are defs.</summary>
    public static int MinDrawn = 2, MaxDrawn = 4;

    /// <summary>How many Runic lost traditions a world with Ideology draws, on top of the Ancient ones.</summary>
    public static int MinRunicDrawn = 1, MaxRunicDrawn = 2;

    /// <summary>How many Void lost traditions a world with Anomaly content draws, on top of the others.</summary>
    public static int MinVoidDrawn = 1, MaxVoidDrawn = 2;

    /// <summary>How many Archotech lost traditions every world draws, on top of the others: exactly one.</summary>
    public static int ArchotechDrawn = 1;

    private List<Tradition> drawn = new List<Tradition>();
    private bool hasDrawn;

    // The flavours drawn so far, by name. A flavour that was not active (Ideology off) is drawn on the first load where it is.
    private List<string> flavoursDrawn = new List<string>();

    public LostTraditions(World world) : base(world) { }

    /// <summary>The current world's lost traditions, or null outside a game.</summary>
    public static LostTraditions Current => Find.World?.GetComponent<LostTraditions>();

    /// <summary>The world's lost traditions, Ancient ones first, then each later flavour in the order it was drawn.</summary>
    public IReadOnlyList<Tradition> Drawn => drawn;

    /// <summary>True once the world has drawn its lost traditions.</summary>
    public bool HasDrawn => hasDrawn;

    /// <summary>True once the world has drawn the flavour, even when it drew none of it.</summary>
    public bool HasDrawnFlavour(LostFlavour flavour) => flavoursDrawn.Contains(flavour.ToString());

    /// <summary>The world's draw of the lost tradition, or null when this world did not draw it.</summary>
    public Tradition Of(LostTraditionDef def) => def == null ? null : drawn.Find(t => t.lostDefName == def.defName);

    public override void FinalizeInit(bool fromLoad)
    {
        base.FinalizeInit(fromLoad);
        // A new world, a save from before lost traditions, and a save that has not drawn a flavour that is active now (a DLC
        // turned on since): each draws what is missing, once.
        DrawMissing();
    }

    /// <summary>Draws the world's lost traditions of every active flavour, replacing any drawn before. Seeded by the world, as faction specialties are.</summary>
    public void Draw()
    {
        drawn.Clear();
        flavoursDrawn.Clear();
        DrawMissing();
    }

    /// <summary>Draws each active flavour the world has not drawn yet, after the traditions it already holds.</summary>
    private void DrawMissing()
    {
        var defs = DefDatabase<LostTraditionDef>.AllDefsListForReading;
        foreach (var rules in LostFlavours.All)
        {
            if (!rules.Active() || flavoursDrawn.Contains(rules.Key)) continue;
            drawn.AddRange(Roll(defs, SeedFor(rules.Flavour), rules.Flavour));
            flavoursDrawn.Add(rules.Key);
        }
        hasDrawn = true;
    }

    /// <summary>
    /// Makes the world forget it drew a flavour, and its traditions, so the next load draws it again. For dev tools and tests,
    /// to stand in for a save from before the flavour existed.
    /// </summary>
    public void Forget(LostFlavour flavour)
    {
        flavoursDrawn.Remove(flavour.ToString());
        drawn.RemoveAll(t => t.Lost?.flavour == flavour);
    }

    /// <summary>The draw's seed for a flavour. Ancient keeps the seed it always had, so existing worlds draw the same traditions.</summary>
    private int SeedFor(LostFlavour flavour)
    {
        int seed = Gen.HashCombineInt(world.info.Seed, 0x4C6F7374);
        return flavour == LostFlavour.Ancient ? seed : Gen.HashCombineInt(seed, (int)flavour);
    }

    /// <summary>
    /// The flavour's own number of the defs (<see cref="LostFlavourRules.Count"/>), no def twice, each with its trait size set by
    /// its flavour. Fewer when there are fewer defs.
    /// </summary>
    public static List<Tradition> Roll(IEnumerable<LostTraditionDef> defs, int seed, LostFlavour flavour = LostFlavour.Ancient)
    {
        // Sorted, so the same seed draws the same traditions whatever order the defs loaded in.
        var pool = defs.Where(d => d.flavour == flavour && d.bonus != null).OrderBy(d => d.defName).ToList();
        var (min, max) = LostFlavours.Of(flavour).Count();
        Rand.PushState(seed);
        try
        {
            int count = Math.Min(pool.Count, Rand.RangeInclusive(min, max));
            return pool.InRandomOrder().Take(count).Select(d => d.Roll()).ToList();
        }
        finally
        {
            Rand.PopState();
        }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref drawn, "makersMarkLostTraditions", LookMode.Deep);
        Scribe_Values.Look(ref hasDrawn, "makersMarkLostTraditionsDrawn", false);
        Scribe_Collections.Look(ref flavoursDrawn, "makersMarkLostFlavoursDrawn", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            drawn ??= new List<Tradition>();
            flavoursDrawn ??= new List<string>();
            // A save from before flavours drew Ancient ones only.
            if (hasDrawn && flavoursDrawn.Count == 0) flavoursDrawn.Add(LostFlavour.Ancient.ToString());
        }
    }
}
