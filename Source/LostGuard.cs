using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using RimWorld.QuestGen;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace MakersMark;

/// <summary>
/// The lost chain quest's pick of site parts: the archive that holds the fragment, and the threat that guards it. Does what
/// vanilla's <c>QuestNode_GetSitePartDefsByTagsAndFaction</c> does, except that the guard's tag is the tradition's flavour's
/// (<see cref="LostFlavourRules.GuardTag"/>) in place of a tag written in the quest. The guard is left out when
/// <see cref="guardChance"/> rolls against it, and on a second try when no site part with the tag can be made (a guard from a
/// DLC that is not loaded must not stop the chain). The slate holds "lostTradition" and "points".
/// </summary>
public class QuestNode_GetLostSiteParts : QuestNode
{
    [NoTranslate]
    public SlateRef<string> stashTag;

    public SlateRef<float> guardChance;

    [NoTranslate]
    public SlateRef<string> storeAs;

    [NoTranslate]
    public SlateRef<string> storeFactionAs;

    protected override bool TestRunInt(Slate slate) => TrySetVars(slate);

    protected override void RunInt()
    {
        if (!TrySetVars(QuestGen.slate)) Log.Error("[Maker's Mark] Could not resolve the lost chain's site parts."); // not translated
    }

    private bool TrySetVars(Slate slate)
    {
        var def = slate.Get<LostTraditionDef>("lostTradition");
        float points = slate.Get("points", 0f);
        var factionToUse = slate.Get<Faction>("enemyFaction");
        string guard = def?.Rules.GuardTag;
        for (int attempt = 0; attempt < 2; attempt++)
        {
            var tags = new List<string> { stashTag.GetValue(slate) };
            if (guard != null && attempt == 0 && Rand.Chance(guardChance.GetValue(slate))) tags.Add(guard);
            // A mech cluster guards an Archotech site only by the XML chance; sleeping mechanoids carry the same tag.
            bool mechCluster = Rand.Chance(LostChains.Settings.mechClusterGuardChance);
            var candidates = tags.Select(tag =>
            {
                var all = SiteMakerHelper.SitePartDefsWithTag(tag);
                if (tag == LostFlavourRules.ArchotechGuardTag && !mechCluster) all = all.Where(part => part.defName != "MechCluster");
                var enough = all.Where(part => points >= part.minThreatPoints);
                return enough.Any() ? enough : all;
            });
            if (!SiteMakerHelper.TryFindSiteParams_MultipleSiteParts(candidates, out var siteParts, out var faction, factionToUse, disallowNonHostileFactions: true)) continue;
            slate.Set(storeAs.GetValue(slate), siteParts);
            slate.Set("sitePartCount", siteParts.Count);
            if (QuestGen.Working)
                QuestGen.AddQuestDescriptionConstants(siteParts.ToDictionary(part => part.defName + "_exists", part => "True"));
            string factionName = storeFactionAs.GetValue(slate);
            if (!factionName.NullOrEmpty()) slate.Set(factionName, faction);
            return true;
        }
        return false;
    }
}

/// <summary>
/// The guard of an Archotech chain's later sites (the ones made when the colony has found the fragment before, not by the quest). The
/// quest picks the first site's guard by the flavour's tag; these are made in code, so this does the same pick: a part with the
/// flavour's guard tag, the mech cluster only by the XML chance. Guarded under the quest's own condition (violent quests allowed),
/// not always; the persona core of the last-but-one site does not depend on the guard.
/// </summary>
public static class LostLaterGuards
{
    /// <summary>The site part and its parameters to guard fragment <paramref name="number"/>'s site, or null when it is not guarded (another flavour, the last fragment, or no part can be made).</summary>
    public static SitePartDefWithParams For(LostTraditionDef def, int number, PlanetTile tile)
    {
        if (def == null || def.flavour != LostFlavour.Archotech || number < 2 || number >= def.fragments) return null;
        // The quest's condition for a threat at all (LostChainDefs.xml siteThreatChance): none when violent quests are off.
        if (!Find.Storyteller.difficulty.allowViolentQuests) return null;
        float points = StorytellerUtility.DefaultThreatPointsNow(Find.World);
        bool mechCluster = Rand.Chance(LostChains.Settings.mechClusterGuardChance);
        var all = SiteMakerHelper.SitePartDefsWithTag(def.Rules.GuardTag).Where(part => mechCluster || part.defName != "MechCluster").ToList();
        var enough = all.Where(part => points >= part.minThreatPoints).ToList();
        var part = (enough.Count > 0 ? enough : all).Where(p => p.Worker.IsAvailable()).RandomElementWithFallback();
        if (part == null) return null;
        return new SitePartDefWithParams(part, part.Worker.GenerateDefaultParams(points, tile, null));
    }
}

/// <summary>
/// The guard of a Void chain's site: a group of Anomaly's <c>Entities</c> faction (shamblers, fleshbeasts, sightstealers, noctols
/// or gorehulks), one kind picked per site, of as many as its threat points buy. Made only with Anomaly (its defs are in the
/// Anomaly load folder), and the quest does not pick it for another flavour (their guard tags differ).
/// </summary>
public class SitePartWorker_VoidGuard : SitePartWorker
{
    /// <summary>The pawn group kinds a guard may be, by def name (each is one of the Entities faction's pawn group makers).</summary>
    public static readonly string[] KindNames = { "Shamblers", "Fleshbeasts", "Sightstealers", "Noctols", "Gorehulks" };

    public override bool IsAvailable() => base.IsAvailable() && ModsConfig.AnomalyActive && Faction.OfEntities != null && Kinds().Count > 0;

    public override SitePartParams GenerateDefaultParams(float myThreatPoints, PlanetTile tile, Faction faction)
    {
        var parms = base.GenerateDefaultParams(myThreatPoints, tile, faction);
        var kind = KindFor(parms);
        if (kind != null) parms.threatPoints = Mathf.Max(parms.threatPoints, Faction.OfEntities.def.MinPointsToGeneratePawnGroup(kind));
        return parms;
    }

    /// <summary>The kinds of the list that exist and that the Entities faction can make a group of.</summary>
    public static List<PawnGroupKindDef> Kinds()
    {
        var entities = Faction.OfEntities?.def;
        var kinds = new List<PawnGroupKindDef>();
        if (entities == null) return kinds;
        foreach (var name in KindNames)
        {
            var kind = DefDatabase<PawnGroupKindDef>.GetNamedSilentFail(name);
            if (kind != null && entities.pawnGroupMakers != null && entities.pawnGroupMakers.Any(maker => maker.kindDef == kind)) kinds.Add(kind);
        }
        return kinds;
    }

    /// <summary>The site's guard kind, from its random value so the part, its label and its map agree.</summary>
    public static PawnGroupKindDef KindFor(SitePartParams parms)
    {
        var kinds = Kinds();
        return kinds.Count == 0 ? null : kinds[Mathf.Abs(parms.randomValue % kinds.Count)];
    }
}

/// <summary>Spawns the Void guard of a chain site around the archive and sets it to defend the place. Linked with the part's site by its GenStepDef.</summary>
public class GenStep_VoidGuard : GenStep
{
    public override int SeedPart => 1930482715;

    public override void Generate(Map map, GenStepParams parms)
    {
        var part = parms.sitePart;
        var faction = Faction.OfEntities;
        var kind = part == null ? null : SitePartWorker_VoidGuard.KindFor(part.parms);
        if (faction == null || kind == null) return;
        if (!SiteGenStepUtility.TryFindRootToSpawnAroundRectOfInterest(out var rect, out var near, map)) return;
        var guards = PawnGroupMakerUtility.GeneratePawns(new PawnGroupMakerParms
        {
            groupKind = kind, tile = map.Tile, faction = faction, points = part.parms.threatPoints, seed = part.parms.randomValue,
        }).ToList();
        var spawned = new List<Pawn>();
        foreach (var pawn in guards)
        {
            if (!SiteGenStepUtility.TryFindSpawnCellAroundOrNear(rect, near, map, out var cell))
            {
                Find.WorldPawns.PassToWorld(pawn);
                continue;
            }
            GenSpawn.Spawn(pawn, cell, map);
            spawned.Add(pawn);
        }
        if (spawned.Count == 0) return;
        var center = near.IsValid ? near : rect.CenterCell;
        LordMaker.MakeNewLord(faction, new LordJob_DefendPoint(center, 8f, 16f, addFleeToil: false), map, spawned);
    }
}
