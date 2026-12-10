using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace MakersMark;

public class CompProperties_MakerTags : CompProperties
{
    public CompProperties_MakerTags() { compClass = typeof(CompMakerTags); }
}

/// <summary>
/// The faction tradition tags an item carries. A tag is a copy of the tradition the item was made under, so it keeps working
/// after the faction is gone. The item's quality sets how many tags it holds (<see cref="SlotCapacity"/>). Tags on different
/// stats apply in full; repeats on one stat shrink (100%, 50%, 25%). The tags change the item's stats through
/// <see cref="StatPart_MakerTag"/> and, for melee armour penetration, <see cref="Patch_VerbProperties_AdjustedArmorPenetration"/>.
/// </summary>
public class CompMakerTags : ThingComp
{
    private List<Tradition> tags = new List<Tradition>();

    // The tags' traits resolved once: stats are asked for far more often than tags change.
    private struct Resolved
    {
        public Tradition Source;
        public CraftBonusDef Bonus;
        /// <summary>The factor the tag puts on its stat after diminishing returns.</summary>
        public float Factor;
        /// <summary>How much of the tag's strength counts: 1 for the first tag on a stat, then 0.5, 0.25.</summary>
        public float Share;
    }
    private List<Resolved> resolved;
    // The trait strength setting the cached factors were worked out at.
    private int resolvedStrength;

    // What the tags in the item's slots add up to, worked out once like the factors above and dropped with them: effects are
    // asked for on every stat request and every hit, far more often than tags or quality change.
    private bool summed;
    private ulong effectMask;
    private int deedMask;

    /// <summary>Drops everything cached from the tags. Call after any change to the tags, their growth or the item's slots.</summary>
    private void Invalidate()
    {
        resolved = null;
        summed = false;
        // A worn or wielded item's effects feed its holder's stats, some of which the game caches for good.
        if (parent.ParentHolder is Pawn_ApparelTracker apparel) LostEffectComps.ClearGearStats(apparel.pawn);
        else if (parent.ParentHolder is Pawn_EquipmentTracker equipment) LostEffectComps.ClearGearStats(equipment.pawn);
    }

    private void Summarise()
    {
        effectMask = 0UL;
        deedMask = 0;
        int count = Math.Min(tags.Count, SlotCapacity);
        for (int i = 0; i < count; i++)
        {
            var def = tags[i].Lost;
            if (def == null) continue;
            effectMask |= LostEffects.Bit(def.lostEffect);
            if (def.Grows) deedMask |= 1 << (int)def.Deed;
        }
        summed = true;
    }

    /// <summary>The lost effects of the tags in the item's slots, one bit each (<see cref="LostEffects.Bit"/>).</summary>
    public ulong EffectMask
    {
        get
        {
            if (!summed) Summarise();
            return effectMask;
        }
    }

    public IReadOnlyList<Tradition> Tags => tags;

    /// <summary>How many tags an item of this quality can hold. The colony's own origin mark is separate and takes no slot.</summary>
    public static int SlotsFor(QualityCategory quality)
    {
        switch (quality)
        {
            case QualityCategory.Legendary: return 4;
            case QualityCategory.Masterwork: return 3;
            case QualityCategory.Good:
            case QualityCategory.Excellent: return 2;
            default: return 1;
        }
    }

    /// <summary>The strength of a tag at <paramref name="rank"/> among the item's tags on one stat (0 is the strongest): 100%, 50%, 25%.</summary>
    public static float ShareAt(int rank) => 1f / (1 << Math.Min(rank, 30));

    /// <summary>How many tags this item can hold, set by its quality.</summary>
    public int SlotCapacity => parent.TryGetQuality(out var quality) ? SlotsFor(quality) : 1;

    public int FreeSlots => Math.Max(0, SlotCapacity - tags.Count);

    public bool HasFreeSlot => tags.Count < SlotCapacity;

    /// <summary>True when the item already carries a tag of this faction and category.</summary>
    public bool Has(Tradition tradition) => tradition != null && tags.Any(t => t.SameAs(tradition));

    /// <summary>The item's tag comp, or null when the item cannot take tags (no quality, a unique or persona weapon, not gear).</summary>
    public static CompMakerTags Of(Thing thing) => (thing as ThingWithComps)?.GetComp<CompMakerTags>();

    /// <summary>
    /// Fills a free slot with a copy of the tradition. Does nothing, and returns false, when the item has no free slot or
    /// already carries a tag of the same faction and category (a second copy would only be a weaker repeat).
    /// </summary>
    public bool Add(Tradition tradition)
    {
        if (tradition == null || !HasFreeSlot || Has(tradition)) return false;
        tags.Add(Fresh(tradition));
        Invalidate();
        return true;
    }

    /// <summary>
    /// Replaces the tag in the filled slot <paramref name="slot"/> (0-based, in the order the tags were added) with a copy of
    /// the tradition. Returns false when the slot is not filled, or when another slot already holds a tag of the same faction
    /// and category.
    /// </summary>
    public bool Overwrite(int slot, Tradition tradition)
    {
        if (tradition == null || slot < 0 || slot >= tags.Count) return false;
        for (int i = 0; i < tags.Count; i++)
            if (i != slot && tags[i].SameAs(tradition)) return false;
        tags[slot] = Fresh(tradition);
        Invalidate();
        return true;
    }

    /// <summary>
    /// Adds a tradition at stamping time, before the item's quality is set, so it ignores the slot count: that cannot be known yet.
    /// Add the traditions strongest first. <see cref="QualityChanged"/> trims the item to its slots once the quality is set, keeping
    /// the earliest. Returns true when a tag was added.
    /// </summary>
    public bool AddBeforeQuality(Tradition tradition)
    {
        if (tradition == null || Has(tradition)) return false;
        tags.Add(Fresh(tradition));
        Invalidate();
        return true;
    }

    /// <summary>A copy of the tradition for a new tag. A tag with Otherworldly hunger starts fed.</summary>
    private static Tradition Fresh(Tradition tradition)
    {
        var tag = tradition.Copy();
        if (tag.Lost is { } def && LostEffectsTable.Of(def.lostEffect).Toll == LostToll.OtherworldlyHunger) LostHunger.Start(tag);
        return tag;
    }

    /// <summary>Called when the item's quality is set: drops the tags beyond its slots, latest first, and refreshes the cached stats.</summary>
    public void QualityChanged()
    {
        int capacity = SlotCapacity;
        if (tags.Count > capacity) tags.RemoveRange(capacity, tags.Count - capacity);
        Invalidate();
    }

    /// <summary>
    /// Credits <paramref name="amount"/> of <paramref name="deed"/> to every growing tag in the item's slots that counts it, up to
    /// its def's count, and awakens a tag that reaches it (<see cref="RunicGrowth.Awaken"/>). Returns true when a tag grew.
    /// </summary>
    public bool Grow(GrowthDeed deed, int amount = 1)
    {
        bool grew = false;
        int count = Math.Min(tags.Count, SlotCapacity);
        for (int i = 0; i < count; i++)
        {
            var tag = tags[i];
            var def = tag.Lost;
            if (def == null || !def.Grows || def.Deed != deed) continue;
            grew |= GrowTag(tag, def, amount);
        }
        // The cached factors read each tag's size.
        if (grew) Invalidate();
        return grew;
    }

    private bool GrowTag(Tradition tag, LostTraditionDef def, int amount)
    {
        bool grew = false;
        int cap = def.DeedCount;
        if (tag.deeds < cap)
        {
            tag.deeds = Math.Min(cap, tag.deeds + amount);
            grew = true;
        }
        if (tag.deeds >= cap) RunicGrowth.Awaken(parent, tag);
        return grew;
    }

    /// <summary>
    /// Credits <paramref name="ticks"/> of being worn to every tag that grows by days worn. Each tag keeps the part of a day it has
    /// not finished (<see cref="Tradition.wornTicks"/>), so a day counts once it has been worn for 60000 ticks in all, by anyone.
    /// </summary>
    public void Wear(int ticks)
    {
        // The sweep calls this for every piece of apparel anyone wears; nearly none has such a tag.
        if (!GrowsBy(GrowthDeed.DaysWorn)) return;
        bool grew = false;
        int count = Math.Min(tags.Count, SlotCapacity);
        for (int i = 0; i < count; i++)
        {
            var tag = tags[i];
            var def = tag.Lost;
            if (def == null || !def.Grows || def.Deed != GrowthDeed.DaysWorn || tag.deeds >= def.DeedCount) continue;
            tag.wornTicks += ticks;
            int days = tag.wornTicks / GenDate.TicksPerDay;
            if (days <= 0) continue;
            tag.wornTicks -= days * GenDate.TicksPerDay;
            grew |= GrowTag(tag, def, days);
        }
        if (grew) Invalidate();
    }

    /// <summary>True when a growing tag in the item's slots counts <paramref name="deed"/>.</summary>
    public bool GrowsBy(GrowthDeed deed)
    {
        if (!summed) Summarise();
        return (deedMask & (1 << (int)deed)) != 0;
    }

    /// <summary>The share of the tag in <paramref name="slot"/> that counts (1, 0.5, 0.25): below 1 when the item has a stronger tag on the same stat.</summary>
    public float ShareOf(int slot)
    {
        if (slot < 0 || slot >= tags.Count) return 1f;
        foreach (var r in Resolve())
            if (r.Source == tags[slot]) return r.Share;
        return 1f;
    }

    /// <summary>
    /// The factor the item's tags put on <paramref name="stat"/>: 1 when none apply. <paramref name="wearer"/> selects the
    /// traits that change the pawn wearing the item (move speed, carrying capacity) rather than the item's own stats.
    /// </summary>
    public float FactorFor(StatDef stat, bool wearer)
    {
        float factor = 1f;
        foreach (var r in Resolve())
            if (r.Bonus.kind == BonusKind.Stat && r.Bonus.stat == stat && r.Bonus.wearer == wearer) factor *= r.Factor;
        return factor;
    }

    /// <summary>The factor the item's tags put on melee armour penetration: 1 when none apply.</summary>
    public float MeleePenetrationFactor()
    {
        float factor = 1f;
        foreach (var r in Resolve())
            if (r.Bonus.kind == BonusKind.MeleeArmorPenetration) factor *= r.Factor;
        return factor;
    }

    // Only the tags that fit the item's slots count, whatever a crafting step has added so far. The factors are rebuilt when the
    // trait strength setting has changed since, so a running game shows the new strength without a reload.
    private List<Resolved> Resolve()
    {
        int strength = MakersMarkSettingsMod.Settings.traitStrengthPercent;
        if (resolved == null || resolvedStrength != strength)
        {
            resolved = ResolveAll(tags.Take(SlotCapacity));
            resolvedStrength = strength;
        }
        return resolved;
    }

    /// <summary>
    /// The total factor a set of tags puts on the stat that <paramref name="bonus"/> changes, after repeats shrink: 1 when none
    /// of them touches it. For previewing tags an item does not carry yet, such as a reforge.
    /// </summary>
    public static float CombinedFactor(IEnumerable<Tradition> set, CraftBonusDef bonus)
    {
        float factor = 1f;
        foreach (var r in ResolveAll(set))
            if (SameStat(r.Bonus, bonus)) factor *= r.Factor;
        return factor;
    }

    /// <summary>The share (1, 0.5, 0.25) of <paramref name="tag"/> that counts within a set of tags.</summary>
    public static float ShareIn(IEnumerable<Tradition> set, Tradition tag)
    {
        foreach (var r in ResolveAll(set))
            if (r.Source == tag) return r.Share;
        return 1f;
    }

    private static List<Resolved> ResolveAll(IEnumerable<Tradition> set)
    {
        var list = new List<Resolved>();
        foreach (var tag in set)
        {
            // A lost tradition whose def is gone (Ideology removed from the save) goes quiet: no stat, as no effect.
            var bonus = tag.IsLost && tag.Lost == null ? null : tag.Bonus;
            if (bonus != null) list.Add(new Resolved { Source = tag, Bonus = bonus, Share = 1f, Factor = bonus.FactorAt(tag.EffectivePercent) });
        }
        // Tags on different stats stack in full. Repeats on one stat shrink: the strongest counts in full, the next at half,
        // then a quarter, so the order the tags were added in does not change the result.
        for (int i = 0; i < list.Count; i++)
        {
            int rank = 0;
            float mine = Math.Abs(list[i].Factor - 1f);
            for (int j = 0; j < list.Count; j++)
            {
                if (j == i || !SameStat(list[i].Bonus, list[j].Bonus)) continue;
                float other = Math.Abs(list[j].Factor - 1f);
                if (other > mine || (other == mine && j < i)) rank++;
            }
            if (rank == 0) continue;
            var r = list[i];
            r.Share = ShareAt(rank);
            r.Factor = 1f + (r.Factor - 1f) * r.Share;
            list[i] = r;
        }
        return list;
    }

    /// <summary>True when both traits change the same thing (same kind, stat and wearer flag), so they shrink each other.</summary>
    public static bool SameStat(CraftBonusDef a, CraftBonusDef b) => a.kind == b.kind && a.stat == b.stat && a.wearer == b.wearer;

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Collections.Look(ref tags, "makersMarkTags", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            tags ??= new List<Tradition>();
            Invalidate();
            foreach (var tag in tags) RunicGrowth.NameOnLoad(parent, tag);
        }
    }

    /// <summary>The name a fully awakened Runic tag in the item's slots gave it, or null when it has none.</summary>
    public string RunicName
    {
        get
        {
            int count = Math.Min(tags.Count, SlotCapacity);
            for (int i = 0; i < count; i++)
                if (tags[i].awakened && !tags[i].runicName.NullOrEmpty()) return tags[i].runicName;
            return null;
        }
    }

    /// <summary>
    /// Puts an awakened item's name in its label. A relic keeps its own label (its precept replaces the label with the relic's name):
    /// it shows the Runic name on its info card only. This comp is added last, so it sees the label after the style comp's change.
    /// </summary>
    public override string TransformLabel(string label)
    {
        string name = RunicName;
        if (name == null || parent.StyleSourcePrecept is Precept_Relic) return label;
        return RunicGrowth.Labelled(name, label);
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra() => Reforging.Gizmos(parent);

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        // Gear put down again after a master carried it keeps its reforge order; put the marker back.
        if (!respawningAfterLoad) ReforgeOrders.Current?.Notify_Spawned(parent);
    }

    public override IEnumerable<StatDrawEntry> SpecialDisplayStats()
    {
        // One line under Maker Record's maker lines (4900 and up), in the same category: each trait's effect, with the faction
        // and category of each in the text shown when the line is clicked.
        int count = Math.Min(tags.Count, SlotCapacity);
        if (count == 0) yield break;
        var lines = new List<string>(count);
        bool reduced = false;
        for (int i = 0; i < count; i++)
        {
            lines.Add("MakersMark_TagsDescLine".Translate(TagValue(i)).Resolve());
            reduced |= ShareOf(i) < 1f;
        }
        string description = "MakersMark_TagsDesc".Translate().Resolve() + "\n\n" + string.Join("\n", lines);
        if (reduced) description += "\n\n" + "MakersMark_TagsShareDesc".Translate().Resolve();
        description += "\n\n" + "MakersMark_TagSlotsDesc".Translate(tags.Count, SlotCapacity).Resolve();
        yield return new StatDrawEntry(StatCategoryDefOf.Basics, "MakersMark_TagsLabel".Translate(), Effects(count), description, 4899);
        // One line per growing tag, under the Traits line: its size now, its cap and how far it has come.
        for (int i = 0; i < count; i++)
            if (tags[i].Grows) yield return RunicGrowth.CardLine(tags[i]);
        // The name of an awakened item, which a relic does not show in its label.
        string name = RunicName;
        if (name != null)
            yield return new StatDrawEntry(StatCategoryDefOf.Basics, "MakersMark_RunicName_CardLabel".Translate(), name,
                "MakersMark_RunicName_CardDesc".Translate(name).Resolve(), 4897);
    }

    // Hover tooltip, shown in a pawn's Gear tab among other places: the same one line as the info card. Some tag effects are
    // folded into derived info card rows (melee damage per second), so this is where a player sees an item's traits without
    // opening its card.
    public override string CompTipStringExtra()
    {
        int count = Math.Min(tags.Count, SlotCapacity);
        return count == 0 ? null : "MakersMark_TagTip".Translate("MakersMark_TagsLabel".Translate(), Effects(count)).Resolve();
    }

    /// <summary>The first <paramref name="count"/> traits' effects, joined by commas, such as "+12% damage, +10% attack speed".</summary>
    private string Effects(int count) => string.Join(", ", tags.Take(count).Select(t => t.Describe()));

    /// <summary>A tag as the info card and tooltip show it, such as "Free Town (Blade): +12% damage (counts 50%)".</summary>
    private string TagValue(int slot)
    {
        var tag = tags[slot];
        string value = "MakersMark_TagValue".Translate(tag.DisplayName, tag.category.Label(), tag.Describe()).Resolve();
        float share = ShareOf(slot);
        if (share < 1f) value += " " + "MakersMark_TagShare".Translate(SharePercent(share)).Resolve();
        if (tag.awakened && !tag.runicName.NullOrEmpty()) value += " " + "MakersMark_TagNamed".Translate(tag.runicName).Resolve();
        return value;
    }

    private static string SharePercent(float share) => (share * 100f).ToString("0.#") + "%";
}

/// <summary>An item's quality sets its slots, so a change of quality trims the tags a crafting step added before it was known.</summary>
[HarmonyPatch(typeof(CompQuality), nameof(CompQuality.SetQuality))]
public static class Patch_CompQuality_SetQuality
{
    public static void Postfix(CompQuality __instance) => __instance.parent.GetComp<CompMakerTags>()?.QualityChanged();
}

/// <summary>Puts the tag comp on every weapon and piece of apparel that can take a tag, at startup.</summary>
[StaticConstructorOnStartup]
public static class MakerTagComps
{
    static MakerTagComps()
    {
        // In code, like Maker Record's own comp, so modded gear is covered. Unique and persona weapons and gear without a
        // quality are left out: they never take a tag.
        foreach (var def in DefDatabase<ThingDef>.AllDefsListForReading)
        {
            if (!typeof(ThingWithComps).IsAssignableFrom(def.thingClass) || !GearClassifier.TakesTags(def)) continue;
            def.comps ??= new List<CompProperties>();
            if (def.comps.Any(c => c.compClass == typeof(CompMakerTags))) continue;
            def.comps.Add(new CompProperties_MakerTags());
        }
    }
}
