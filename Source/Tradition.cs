using System;
using RimWorld;
using Verse;

namespace MakersMark;

/// <summary>
/// A faction's craft tradition: a faction, a gear category and the trait it rolled within it. This is what a gear tag refers to,
/// and what a colony learns. It holds plain values rather than the faction, so it stays valid after the faction is destroyed.
/// </summary>
public sealed class Tradition : IExposable
{
    /// <summary><see cref="Faction.loadID"/> of the faction the tradition belongs to.</summary>
    public int factionLoadId;

    /// <summary>The faction's name when the tradition was created, for display once the faction is gone.</summary>
    public string factionName;

    public GearCategory category;

    /// <summary>The trait's def name, kept as text so a save outlives the def.</summary>
    public string bonusDefName;

    /// <summary>The whole-percent size of the trait, within the def's range.</summary>
    public int percent;

    /// <summary>
    /// The faction's tech level when the tradition was created. The faction's own gear only takes the tag at or below it; the
    /// colony's masters reach up to the colony's era as well (<see cref="AppliesForColony"/>).
    /// </summary>
    public TechLevel techLevel;

    /// <summary>
    /// Tells the colony's own traditions apart when it changes speciality within one category: each founding is the next version.
    /// Faction traditions, and every tradition in a save from before versions, are version 0.
    /// </summary>
    public int version;

    /// <summary>
    /// True once a colony speciality has been cut to two thirds because a newer one replaced it. Saved so a later change never
    /// cuts it again.
    /// </summary>
    public bool reduced;

    /// <summary>
    /// The def name of the lost tradition this is, or null for a faction's or the colony's tradition. Kept as text, like the trait,
    /// so a save outlives the def. It is part of a tradition's identity (<see cref="SameAs"/>); every tradition in a save from
    /// before lost traditions reads it as null, so its tags, known traditions and reforge orders match as they did.
    /// </summary>
    public string lostDefName;

    /// <summary>
    /// How many of its def's deeds a growing (Runic) tag has done on its item, at most the def's count. Belongs to this tag only:
    /// left out of <see cref="Copy"/> and <see cref="SameAs"/>, so a tag added from a known tradition starts fresh and a grown tag
    /// still matches its tradition. 0 for every other tradition.
    /// </summary>
    public int deeds;

    /// <summary>True once a growing tag reached its cap and its awakening letter was sent, so it is never sent again.</summary>
    public bool awakened;

    /// <summary>
    /// The name a fully awakened tag gave its item (<see cref="RunicGrowth.Awaken"/>), or null before that. Belongs to this tag only,
    /// left out of <see cref="Copy"/> and <see cref="SameAs"/>, so reforging the tag off loses it and awakening again names it anew.
    /// </summary>
    public string runicName;

    /// <summary>
    /// Ticks of the day an apparel tag growing by days worn has not yet finished, below one day. Belongs to this tag only, left out of
    /// <see cref="Copy"/> and <see cref="SameAs"/> like <see cref="deeds"/>.
    /// </summary>
    public int wornTicks;

    /// <summary>
    /// The game tick a tag with Otherworldly hunger goes hungry at unless a kill feeds it first. 0 is a tag not started yet, which
    /// reads as fed. Belongs to this tag only, left out of <see cref="Copy"/> and <see cref="SameAs"/> like <see cref="deeds"/>.
    /// </summary>
    public int fedUntil;
    /// Regrowth's Pull state (<see cref="LostPull"/>), on the tag it belongs to: the ticks the one pawn has worn the item toward
    /// attachment, that pawn's <c>thingIDNumber</c> (-1 for none), whether it is attached, the ticks it has been without the item
    /// since, and the ticks toward the next scar fading. Left out of <see cref="Copy"/> and <see cref="SameAs"/> like
    /// <see cref="deeds"/>, so a new tag starts unattached and an attached tag still matches its tradition.
    /// </summary>
    public int pullTicks, pullPawnId = -1, pullAwayTicks, scarTicks;

    /// <summary>True once the pawn in <see cref="pullPawnId"/> has worn the item long enough to be attached to it.</summary>
    public bool pullAttached;

    /// <summary>The <see cref="factionLoadId"/> of a lost tradition, which belongs to no faction: no faction has this load ID.</summary>
    public const int NoFaction = -1;

    public Tradition() { }

    public Tradition(Faction faction, GearCategory category, CraftBonusDef bonus, int percent)
    {
        factionLoadId = faction.loadID;
        factionName = faction.Name;
        techLevel = faction.def.techLevel;
        this.category = category;
        bonusDefName = bonus.defName;
        this.percent = percent;
    }

    /// <summary>
    /// An independent copy, so a tag, a roster entry or a license can keep a tradition after the original changes or goes. Growth
    /// (<see cref="deeds"/>, <see cref="awakened"/>) is left out: every caller copies a known tradition onto an item, which starts fresh.
    /// </summary>
    public Tradition Copy() => new Tradition
    {
        factionLoadId = factionLoadId, factionName = factionName, category = category,
        bonusDefName = bonusDefName, percent = percent, techLevel = techLevel, version = version, reduced = reduced,
        lostDefName = lostDefName,
    };

    /// <summary>
    /// The colony's own speciality: the player faction's tradition at the given version. It has no tech cap, since the colony
    /// only makes what it has researched.
    /// </summary>
    public static Tradition ForColony(GearCategory category, CraftBonusDef bonus, int percent, int version) => new Tradition
    {
        factionLoadId = Faction.OfPlayer.loadID, factionName = Faction.OfPlayer.Name, category = category,
        bonusDefName = bonus.defName, percent = percent, techLevel = TechLevel.Archotech, version = version,
    };

    /// <summary>
    /// A lost tradition with its trait size rolled: no faction, and no era rule, so it goes on gear of any tech level in its
    /// category. Its name is kept as the owner's name, for display after the def is gone.
    /// </summary>
    public static Tradition ForLost(LostTraditionDef def, int percent) => new Tradition
    {
        factionLoadId = NoFaction, factionName = def.LabelCap, category = def.category,
        bonusDefName = def.bonus.defName, percent = percent, techLevel = TechLevel.Archotech, lostDefName = def.defName,
    };

    /// <summary>True for the colony's own tradition, which its masters work in without a seal.</summary>
    public bool IsColony => lostDefName == null && Faction.OfPlayerSilentFail?.loadID == factionLoadId;

    /// <summary>True for a lost tradition, one no living faction practises.</summary>
    public bool IsLost => lostDefName != null;

    /// <summary>The lost tradition's def, or null for any other tradition or when the def is gone.</summary>
    public LostTraditionDef Lost => LostTraditionDef.Named(lostDefName);

    /// <summary>
    /// The name to show for the tradition's owner. The colony's own tradition has one version per founding, all under the
    /// colony's name, so every version but the current one is marked as former; faction traditions show their faction's name.
    /// </summary>
    public string DisplayName
    {
        get
        {
            if (IsLost) return Lost?.LabelCap.Resolve() ?? factionName;
            if (!IsColony) return factionName;
            var current = ColonyTraditions.Current?.Speciality;
            return current != null && version < current.version ? "MakersMark_FormerSpeciality".Translate(factionName).Resolve() : factionName;
        }
    }

    /// <summary>
    /// True when reforging with the tradition spends one of its faction's seals: a faction's, not the colony's own and not a lost
    /// one, and only while the "Reforging uses a seal" setting is on. Placing an order and the Reforge window go through this.
    /// </summary>
    public bool NeedsSeal => NeedsSealFor(MakersMarkSettingsMod.Settings.reforgeUsesSeal);

    /// <summary>The same with the seal rule given: an order carries out the rule it was placed with, whatever the setting is now.</summary>
    public bool NeedsSealFor(bool usesSeal) => usesSeal && !IsColony && !IsLost;

    /// <summary>The supply a lost tradition's flavour names (relic part, shard), or null for any other tradition. A tradition whose def is gone spends relic parts.</summary>
    public ReforgeSupply LostSupply => IsLost ? Lost?.Rules.Supply ?? ReforgeSupplies.RelicPart : null;

    /// <summary>True when reforging with the tradition spends one ancient relic part.</summary>
    public bool NeedsRelicPart => LostSupply == ReforgeSupplies.RelicPart;

    /// <summary>True when a reforge with the tradition spends a seal or its flavour's supply; the colony's own spends neither.</summary>
    public bool NeedsSupply => NeedsSupplyFor(MakersMarkSettingsMod.Settings.reforgeUsesSeal);

    public bool NeedsSupplyFor(bool usesSeal) => NeedsSealFor(usesSeal) || IsLost;

    /// <summary>What one reforge with the tradition spends one of: a lost tradition's supply, a faction's seal, or null for the colony's own.</summary>
    public ThingDef SupplyDef => SupplyDefFor(MakersMarkSettingsMod.Settings.reforgeUsesSeal);

    public ThingDef SupplyDefFor(bool usesSeal) => IsLost ? LostSupply.Def() : NeedsSealFor(usesSeal) ? MakersMarkSealDefOf.MakersMark_Seal : null;

    /// <summary>True when the thing is the supply this tradition spends: its flavour's supply, or a seal of its faction.</summary>
    public bool IsSupply(Thing thing) => IsSupplyFor(thing, MakersMarkSettingsMod.Settings.reforgeUsesSeal);

    public bool IsSupplyFor(Thing thing, bool usesSeal) => IsLost ? LostSupply.IsSupply(thing) : NeedsSealFor(usesSeal) && FactionSeals.IsSealOf(thing, factionLoadId);

    /// <summary>How many of the supply lie in the colony's reach on the map, not forbidden; 0 for a tradition that needs none.</summary>
    public int SupplyCount(Map map) => IsLost ? LostSupply.Count(map) : NeedsSeal ? FactionSeals.Count(map, factionLoadId) : 0;

    /// <summary>True when both traditions spend the same supply: one lost supply, or seals of one faction.</summary>
    public bool SharesSupplyWith(Tradition other) =>
        other != null && NeedsSupply && other.NeedsSupply && LostSupply == other.LostSupply && (IsLost || factionLoadId == other.factionLoadId);

    /// <summary>The trait's def, or null when the def is gone (the mod that added it was removed).</summary>
    public CraftBonusDef Bonus => DefDatabase<CraftBonusDef>.GetNamedSilentFail(bonusDefName);

    /// <summary>The faction the tradition belongs to, or null when it no longer exists.</summary>
    public Faction Faction => Find.FactionManager?.AllFactionsListForReading.Find(f => f.loadID == factionLoadId);

    /// <summary>
    /// True when the tradition is the same faction's craft in the same category and version, or the same lost tradition. The trait
    /// is not compared.
    /// </summary>
    public bool SameAs(Tradition other) => other != null && other.factionLoadId == factionLoadId && other.category == category && other.version == version
        && other.lostDefName == lostDefName;

    /// <summary>
    /// True when a tag from this tradition may go on the item: it takes tags, is in the tradition's category, sits at or
    /// below the faction's tech level and its trait changes the item. A medieval blade tradition never lands on a plasmasword,
    /// and a cold insulation trait never on a ring.
    /// </summary>
    public bool AppliesTo(ThingDef def) =>
        GearClassifier.TakesTags(def) && GearClassifier.Classify(def) == category && GearClassifier.AtOrBelow(def, techLevel) && Affects(def);

    /// <summary>
    /// True when the colony's masters may put this tradition on the item, by crafting or reforging. As <see cref="AppliesTo"/>,
    /// but the era reaches the colony's own as well as the faction's: a medieval faction's armour trait learned by a spacer
    /// colony goes on marine armour.
    /// </summary>
    public bool AppliesForColony(ThingDef def) =>
        GearClassifier.TakesTags(def) && GearClassifier.Classify(def) == category && WithinColonyReach(def) && Affects(def);

    /// <summary>True when the item sits at or below the colony's era or the faction's tech level, whichever is higher.</summary>
    public bool WithinColonyReach(ThingDef def)
    {
        var era = ColonyTraditions.ColonyEra;
        return GearClassifier.AtOrBelow(def, era > techLevel ? era : techLevel);
    }

    /// <summary>
    /// True when the trait can change the item (<see cref="CraftBonusDef.HasEffectOn"/>). A lost tradition, and one whose
    /// trait def is gone, are not checked, so they go where they always did.
    /// </summary>
    public bool Affects(ThingDef def)
    {
        if (IsLost) return true;
        var bonus = Bonus;
        return bonus == null || bonus.HasEffectOn(def);
    }

    /// <summary>True when the tag grows on its item: a lost tradition of a growing flavour whose def is loaded.</summary>
    public bool Grows => Lost?.Grows == true;

    /// <summary>
    /// The trait's rolled size now, in whole percent, before the trait strength setting (<see cref="EffectivePercent"/>). A growing tag climbs in a
    /// straight line from its def's start to its cap over the def's deed count, rounded down; every other tag, and a growing tag
    /// whose def is gone, is its stored <see cref="percent"/>.
    /// </summary>
    public int CurrentPercent
    {
        get
        {
            var def = Lost;
            if (def == null || !def.Grows) return percent;
            int count = def.DeedCount;
            return def.startPercent + (def.capPercent - def.startPercent) * Math.Min(Math.Max(deeds, 0), count) / count;
        }
    }

    /// <summary>
    /// The trait's size after the trait strength setting, in whole percent: what the stat, the info card and the reforge window
    /// read. At 100% it is <see cref="CurrentPercent"/>. Runic growth's progress and a def's min-max range stay on the raw size.
    /// </summary>
    public int EffectivePercent => Scaled(CurrentPercent, MakersMarkSettingsMod.Settings.traitStrengthPercent);

    /// <summary><paramref name="percent"/> times <paramref name="strengthPercent"/>/100, rounded half away from zero.</summary>
    public static int Scaled(int percent, int strengthPercent)
    {
        int product = percent * strengthPercent;
        return product >= 0 ? (product + 50) / 100 : -((-product + 50) / 100);
    }

    /// <summary>The trait as shown to the player, such as "+12% damage". Empty when its def is gone.</summary>
    public string Describe() => IsLost && Lost == null ? string.Empty : Bonus?.Describe(EffectivePercent) ?? string.Empty;

    public void ExposeData()
    {
        Scribe_Values.Look(ref factionLoadId, "makersMarkFactionId");
        Scribe_Values.Look(ref factionName, "makersMarkFactionName");
        Scribe_Values.Look(ref category, "makersMarkCategory");
        Scribe_Values.Look(ref bonusDefName, "makersMarkBonus");
        Scribe_Values.Look(ref percent, "makersMarkPercent");
        Scribe_Values.Look(ref techLevel, "makersMarkTechLevel");
        // Defaults to 0, so faction traditions save as before and older saves load as version 0.
        Scribe_Values.Look(ref version, "makersMarkVersion", 0);
        Scribe_Values.Look(ref reduced, "makersMarkReduced", false);
        // Null for every faction and colony tradition, so they save as before and older saves load as not lost.
        Scribe_Values.Look(ref lostDefName, "makersMarkLostTradition", null);
        // Defaults for every tag that does not grow, so those save as before and older saves load ungrown.
        Scribe_Values.Look(ref deeds, "makersMarkDeeds", 0);
        Scribe_Values.Look(ref awakened, "makersMarkAwakened", false);
        Scribe_Values.Look(ref runicName, "makersMarkRunicName", null);
        Scribe_Values.Look(ref wornTicks, "makersMarkWornTicks", 0);
        Scribe_Values.Look(ref fedUntil, "makersMarkFedUntil", 0);
        Scribe_Values.Look(ref pullTicks, "makersMarkPullTicks", 0);
        Scribe_Values.Look(ref pullPawnId, "makersMarkPullPawn", -1);
        Scribe_Values.Look(ref pullAttached, "makersMarkPullAttached", false);
        Scribe_Values.Look(ref pullAwayTicks, "makersMarkPullAway", 0);
        Scribe_Values.Look(ref scarTicks, "makersMarkScarTicks", 0);
    }
}
