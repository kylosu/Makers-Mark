using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace MakersMark;

/// <summary>
/// The Archotech flavour's source of first fragments: destroying an archotech device that fell with the mechanoids (the list in
/// <see cref="LostChainDef.archotechDevices"/>). Loot and terminals never draw an Archotech tradition
/// (<see cref="LostFlavourRules.FromLoot"/>), so this is its own drop path, kept apart from <see cref="LostChains.DropFirst"/>.
/// </summary>
public sealed partial class LostChains
{
    /// <summary>The unstarted traditions a destroyed archotech device may drop: only flavours that list devices as a source.</summary>
    public List<LostTraditionDef> UnstartedFromDevice() => Unstarted().Where(d => d.Rules.FromDevice).ToList();

    /// <summary>True when a destroyed device may drop a first fragment now: the shared cooldown is over and a drawn Archotech tradition has not started.</summary>
    public bool CanDropFromDevice => CooldownElapsed && UnstartedFromDevice().Count > 0;

    /// <summary>True when the building is one of the archotech devices that may drop a first fragment.</summary>
    public static bool IsDevice(ThingDef def) => def != null && Settings.archotechDevices.Contains(def);

    /// <summary>
    /// A device was killed on <paramref name="map"/> at <paramref name="position"/>: when the map is a player home map and a
    /// fragment may drop, one of an unstarted Archotech tradition lies with the device's leavings. Its chain starts placed and the
    /// cooldown runs; the letter and quest come when the colony has it, as for an Ancient first fragment. True when one dropped.
    /// </summary>
    public bool TryDropFromDevice(Map map, IntVec3 position)
    {
        if (map == null || !map.IsPlayerHome || !CanDropFromDevice) return false;
        int previousDrop = lastDropTick;
        var fragment = DropFrom(UnstartedFromDevice());
        if (fragment == null) return false;
        if (!GenPlace.TryPlaceThing(fragment, position, map, ThingPlaceMode.Near))
        {
            // Nowhere to put it: undo the draw so a later device can drop it.
            chains.RemoveAll(c => c.firstFragment == fragment);
            lastDropTick = previousDrop;
            fragment.Destroy();
            return false;
        }
        return true;
    }
}

/// <summary>
/// A building killed (<see cref="DestroyMode.KillFinalize"/>, by damage or fire) rather than deconstructed, cancelled or vanished
/// may drop an Archotech first fragment when it is one of the listed devices. Patched on <see cref="Building.Destroy"/>: the
/// fragment is placed after the building's own leavings, and the map and cell are read before, as a destroyed thing has neither.
/// </summary>
[HarmonyPatch(typeof(Building), nameof(Building.Destroy))]
public static class Patch_Building_Destroy_Fragment
{
    public static void Prefix(Building __instance, DestroyMode mode, out (Map Map, IntVec3 Position)? __state)
    {
        __state = null;
        if (mode != DestroyMode.KillFinalize && mode != DestroyMode.KillFinalizeLeavingsOnly) return;
        if (!__instance.Spawned || !LostChains.IsDevice(__instance.def)) return;
        __state = (__instance.Map, __instance.Position);
    }

    public static void Postfix((Map Map, IntVec3 Position)? __state)
    {
        if (__state is { } state) LostChains.Current?.TryDropFromDevice(state.Map, state.Position);
    }
}
