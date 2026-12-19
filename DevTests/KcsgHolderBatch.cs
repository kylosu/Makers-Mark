using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using RimWorldDevTests;
using Verse;

namespace MakersMark.DevTests;

// A base built by Vanilla Expanded Framework's custom structure generator (KCSG) holding the last fragment. KCSG gives such a
// faction's settlements its own map generator, whose base step overrides GenStep_Settlement.ScatterAt without calling it, so the
// vanilla-step postfix never runs there; the map-made fallback must place the fragment and, for a hostile specialist, its seals.
// Needs VEF and a faction mod with KCSG bases: run it with --mods vef. The set is mapped to no batch, so run-all leaves it out.
public sealed class KcsgHolderBatch : Batch
{
    private const string P = "makersmark.kcsgholder.";
    private const string Canary = P + "canary", Fragment = P + "a-kcsg-base-holding-the-last-fragment-has-it-inside",
        Seals = P + "a-hostile-specialists-kcsg-base-has-its-seals-inside", Control = P + "a-vanilla-base-still-gets-one-fragment-and-one-seal-stack";

    private const string KcsgExtension = "KCSG.CustomGenOption", KcsgGenerator = "KCSG_Base_Faction";

    public override string Id => "makersmark-kcsgholder";
    public override int SegmentCount => 1;
    public override int MapSize => 50;

    private static readonly IntVec3 SettlementMapSize = new IntVec3(100, 1, 100);

    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(Canary, Levels.Mechanical, "VEF and a faction with KCSG bases are loaded, and that faction has a settlement whose map KCSG generates"),
        new PlannedCase(Fragment, Levels.PlayerWorkflow, "the KCSG base holding the last fragment has it inside, among the faction's buildings, one copy; made again after leaving, it has it again, still one copy"),
        new PlannedCase(Seals, Levels.Mechanical, "a hostile specialist's KCSG base, at a settlement seal chance of 1, has that faction's seals inside"),
        new PlannedCase(Control, Levels.Mechanical, "a vanilla base holding the fragment, of a hostile specialist at chance 1, gets the fragment once and exactly one seal stack"),
    };

    // Found by type name, so this project needs no reference to VEF.
    private static bool IsKcsg(FactionDef def) => def?.modExtensions?.Any(e => e.GetType().FullName == KcsgExtension) == true;

    private static List<LostChain> ChainList(LostChains chains) => (List<LostChain>)AccessTools.Field(typeof(LostChains), "chains").GetValue(chains);

    private static Map SettlementMap(Settlement settlement) => GetOrGenerateMapUtility.GetOrGenerateMap(settlement.Tile, SettlementMapSize, null);

    private static void HeldBy(LostChains chains, LostTraditionDef def, Settlement holder)
    {
        ChainList(chains).RemoveAll(x => x.traditionDefName == def.defName);
        ChainList(chains).Add(new LostChain { traditionDefName = def.defName, step = ChainStep.LastRevealed, holder = holder });
    }

    // Every live copy of the tradition's last fragment: on maps and in caravans, and in settlement stocks.
    private static int Copies(LostTraditionDef def)
    {
        var found = new List<LostFragment>(LostFragments.Of(def));
        foreach (var s in Find.WorldObjects.Settlements)
            if (s.trader?.GetDirectlyHeldThings() is ThingOwner stock) found.AddRange(stock.OfType<LostFragment>());
        return found.Where(f => !f.Destroyed && f.TraditionDefName == def.defName && f.Number == 3).Distinct().Count();
    }

    private static LostFragment Inside(LostTraditionDef def, Map map) =>
        map == null ? null : LostFragments.Of(def).FirstOrDefault(f => f.Number == 3 && f.Spawned && f.Map == map);

    // The faction's built area, grown a little: things placed "near" a cell may land just beside it.
    private static CellRect Buildings(Map map, Faction faction)
    {
        var cells = map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingArtificial).Where(t => t.Faction == faction).Select(t => t.Position).ToList();
        return cells.Count == 0 ? CellRect.Empty
            : CellRect.FromLimits(cells.Min(c => c.x), cells.Min(c => c.z), cells.Max(c => c.x), cells.Max(c => c.z)).ExpandedBy(3);
    }

    private static List<Thing> SealStacks(Map map, Faction faction) =>
        map.listerThings.ThingsOfDef(MakersMarkSealDefOf.MakersMark_Seal).Where(t => t.Spawned && FactionSeals.IsSealOf(t, faction.loadID)).ToList();

    // Makes the faction a hostile specialist, borrowing another faction's specialty when it rolled none.
    private static bool MakeHostileSpecialist(Faction faction)
    {
        var world = MakersMarkWorld.Current;
        var data = world?.Get(faction);
        if (data == null) return false;
        if (data.specialty == null)
        {
            var template = Find.FactionManager.AllFactionsListForReading.Select(world.SpecialtyOf).FirstOrDefault(t => t != null && t.Bonus != null);
            if (template == null) return false;
            data.specialty = new Tradition(faction, template.category, template.Bonus, template.percent);
        }
        if (!faction.HostileTo(Faction.OfPlayer)) faction.TryAffectGoodwillWith(Faction.OfPlayer, -300, false, false, null, null);
        return SealSources.HasSeals(faction) && faction.HostileTo(Faction.OfPlayer);
    }

    private static Settlement SettlementOf(Faction faction)
    {
        var existing = Find.WorldObjects.Settlements.FirstOrDefault(s => s.Faction == faction && s.Spawned);
        if (existing != null) return existing;
        var settlement = (Settlement)WorldObjectMaker.MakeWorldObject(WorldObjectDefOf.Settlement);
        settlement.SetFaction(faction);
        settlement.Tile = TileFinder.RandomSettlementTileFor(faction);
        settlement.Name = SettlementNameGenerator.GenerateSettlementName(settlement);
        Find.WorldObjects.Add(settlement);
        return settlement;
    }

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        yield return Wait.Ticks(2);
        LostFragmentCounts.SetAll(3);
        var lost = LostTraditions.Current;
        var chains = LostChains.Current;
        var props = SealSources.Props;
        var settings = MakersMarkSettingsMod.Settings;
        float dropChance = props?.settlementDropChance ?? 0f;
        int sealPercent = settings.sealFrequencyPercent;
        try
        {
            Faction kcsgFaction;
            Settlement kcsgBase;
            LostTraditionDef def;
            {
                var c = ctx.Begin(Canary);
                c.Step(ModsConfig.IsActive("OskarPotocki.VanillaFactionsExpanded.Core"), "Vanilla Expanded Framework is active (run with --mods vef)");
                c.Step(DefDatabase<MapGeneratorDef>.GetNamedSilentFail(KcsgGenerator) != null, "KCSG's base map generator is loaded");
                var kcsgDefs = DefDatabase<FactionDef>.AllDefs.Where(d => IsKcsg(d) && d.humanlikeFaction && !d.hidden && !d.isPlayer).ToList();
                c.Observe("kcsg factions", string.Join(", ", kcsgDefs.Select(d => d.defName)));
                c.Step(kcsgDefs.Count > 0, "a faction def has KCSG bases");
                kcsgFaction = Find.FactionManager.AllFactionsListForReading.FirstOrDefault(f => IsKcsg(f.def) && !f.defeated && MakersMarkWorld.CanSpecialise(f));
                if (kcsgFaction == null && kcsgDefs.Count > 0)
                {
                    kcsgFaction = FactionGenerator.NewGeneratedFaction(new FactionGeneratorParms(kcsgDefs.First()));
                    Find.FactionManager.Add(kcsgFaction);
                    c.Setup("generated faction " + kcsgFaction.Name + " (" + kcsgFaction.def.defName + ")");
                }
                c.Step(kcsgFaction != null, "the world has a faction of it");
                if (kcsgFaction == null) yield break;
                kcsgBase = SettlementOf(kcsgFaction);
                c.Observe("base", kcsgBase.LabelCap + " of " + kcsgFaction.Name + " (" + kcsgFaction.def.defName + ")");
                c.Step(kcsgBase.Spawned && kcsgBase.Tile.Layer == Find.WorldGrid.Surface, "it has a settlement on the surface");
                c.Step(kcsgBase.MapGeneratorDef?.defName == KcsgGenerator, "KCSG generates that settlement's map");
                def = lost?.Drawn.Select(t => t.Lost).FirstOrDefault(d => d != null);
                c.Step(chains != null && def != null && props != null, "the world drew a lost tradition and the seal rates are loaded");
                if (chains == null || def == null || props == null || kcsgBase.MapGeneratorDef?.defName != KcsgGenerator) yield break;
                c.Conclude();
            }
            chains.Clear();

            {
                var c = ctx.Begin(Fragment);
                HeldBy(chains, def, kcsgBase);
                var holderMap = SettlementMap(kcsgBase);
                c.Step(holderMap != null && holderMap.generatorDef?.defName == KcsgGenerator, "(setup) the base's map was made by KCSG");
                var built = holderMap == null ? CellRect.Empty : Buildings(holderMap, kcsgFaction);
                c.Observe("faction buildings", built.IsEmpty ? "none" : built.ToString());
                c.Step(!built.IsEmpty, "(setup) KCSG built the faction's base");
                var inside = Inside(def, holderMap);
                c.Observe("fragment", inside == null ? "none" : inside.Position.ToString());
                c.Step(inside != null, "the base's map has the fragment");
                c.Step(inside != null && built.Contains(inside.Position), "and it lies among the faction's buildings");
                c.Step(inside != null && !LostChains.IsWithColony(inside), "not the colony's while it lies there");
                c.Step(Copies(def) == 1, "one copy");
                if (holderMap != null) Current.Game.DeinitAndRemoveMap(holderMap, false);
                chains.Poll();
                var chain = chains.Of(def);
                c.Step(chain?.holder == kcsgBase && chain.step == ChainStep.LastRevealed, "leaving the map without it keeps the holder");
                holderMap = SettlementMap(kcsgBase);
                c.Step(Inside(def, holderMap) != null && Copies(def) == 1, "the map made again has it again, still one copy");
                if (holderMap != null) Current.Game.DeinitAndRemoveMap(holderMap, false);
                chains.Clear();
                c.Conclude();
            }

            {
                var c = ctx.Begin(Seals);
                props.settlementDropChance = 1f;
                settings.sealFrequencyPercent = 100;
                c.Step(MakeHostileSpecialist(kcsgFaction), "(setup) the KCSG faction is a hostile specialist");
                var holderMap = SettlementMap(kcsgBase);
                c.Step(holderMap != null && holderMap.generatorDef?.defName == KcsgGenerator, "(setup) the base's map was made by KCSG");
                var built = holderMap == null ? CellRect.Empty : Buildings(holderMap, kcsgFaction);
                var stacks = holderMap == null ? new List<Thing>() : SealStacks(holderMap, kcsgFaction);
                c.Observe("seals", string.Join(", ", stacks.Select(t => t.stackCount + " at " + t.Position)));
                c.Step(stacks.Count > 0, "the base's map has the faction's seals");
                c.Step(stacks.Count > 0 && stacks.All(t => built.Contains(t.Position)), "and they lie among its buildings");
                c.Step(stacks.Count == 1, "one stack, not two");
                if (holderMap != null) Current.Game.DeinitAndRemoveMap(holderMap, false);
                c.Conclude();
            }

            {
                var c = ctx.Begin(Control);
                props.settlementDropChance = 1f;
                settings.sealFrequencyPercent = 100;
                var vanilla = Find.WorldObjects.Settlements.FirstOrDefault(s => s.Spawned && s.Faction != null && !s.Faction.IsPlayer && !IsKcsg(s.Faction.def)
                    && s.Faction.def.humanlikeFaction && MakersMarkWorld.CanSpecialise(s.Faction) && s.Tile.Layer == Find.WorldGrid.Surface);
                c.Step(vanilla != null, "(setup) a settlement of a faction without KCSG bases");
                if (vanilla == null) yield break;
                c.Observe("base", vanilla.LabelCap + " of " + vanilla.Faction.Name + " (" + vanilla.Faction.def.defName + ")");
                c.Step(MakeHostileSpecialist(vanilla.Faction), "(setup) its faction is a hostile specialist");
                HeldBy(chains, def, vanilla);
                var holderMap = SettlementMap(vanilla);
                c.Step(holderMap != null && holderMap.generatorDef?.defName != KcsgGenerator, "(setup) the base's map was made by the vanilla generator");
                c.Observe("generator", holderMap?.generatorDef?.defName);
                c.Step(Inside(def, holderMap) != null, "the base's map has the fragment");
                c.Step(Copies(def) == 1, "one copy");
                var stacks = holderMap == null ? new List<Thing>() : SealStacks(holderMap, vanilla.Faction);
                c.Observe("seals", string.Join(", ", stacks.Select(t => t.stackCount + " at " + t.Position)));
                c.Step(stacks.Count == 1, "exactly one seal stack");
                if (holderMap != null) Current.Game.DeinitAndRemoveMap(holderMap, false);
                chains.Clear();
                c.Conclude();
            }
        }
        finally
        {
            if (props != null) props.settlementDropChance = dropChance;
            settings.sealFrequencyPercent = sealPercent;
        }
    }
}
