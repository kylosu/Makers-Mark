using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace MakersMark;

/// <summary>
/// Puts the holder's last fragment and a faction's seals into a settlement map that the vanilla base step did not build.
///
/// Both normally go in from a postfix on <see cref="GenStep_Settlement"/>'s ScatterAt. A faction whose bases come from another
/// generator, such as Vanilla Expanded Framework's custom structures (KCSG), which overrides ScatterAt without calling it, never
/// reaches that postfix: the fragment would then never be on the map, and taking the base would send it on to the faction's
/// next base, then the next. Once the map is made, this places them inside the faction's buildings instead.
/// </summary>
public static class SettlementMapFallback
{
    /// <summary>The map whose vanilla base step placed them; the fallback leaves that map alone.</summary>
    public static Map ScatteredIn;

    /// <summary>The cells the faction built on, or the middle of the map when it built nothing.</summary>
    private static CellRect BaseRect(Map map, Faction faction)
    {
        var cells = map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingArtificial).Where(t => t.Faction == faction).Select(t => t.Position).ToList();
        var rect = cells.Count == 0 ? CellRect.CenteredOn(map.Center, 10)
            : CellRect.FromLimits(cells.Min(c => c.x), cells.Min(c => c.z), cells.Max(c => c.x), cells.Max(c => c.z));
        return rect.ClipInsideMap(map);
    }

    public static void Fill(Map map)
    {
        if (map == null) return;
        if (map == ScatteredIn)
        {
            ScatteredIn = null;
            return;
        }
        if (!(map.Parent is Settlement settlement)) return;
        var faction = map.ParentFaction;
        if (faction == null || faction.IsPlayer) return;
        var rect = BaseRect(map, faction);
        LostChains.Current?.PlaceAtHolder(settlement, map, rect);
        SealSources.DropInSettlement(map, faction, rect);
    }
}

[HarmonyPatch]
public static class Patch_MapGenerator_SettlementFallback
{
    public static IEnumerable<MethodBase> TargetMethods() =>
        AccessTools.GetDeclaredMethods(typeof(MapGenerator)).Where(m => m.Name == nameof(MapGenerator.GenerateMap) && m.ReturnType == typeof(Map));

    public static void Postfix(Map __result) => SettlementMapFallback.Fill(__result);
}
