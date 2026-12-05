using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace MakersMark;

/// <summary>
/// The Void flavour's source of first fragments: studying an anomaly. Loot and terminals never draw a Void tradition
/// (<see cref="LostFlavourRules.FromLoot"/>), so this is its own drop path, kept apart from <see cref="LostChains.DropFirst"/>.
/// </summary>
public sealed partial class LostChains
{
    /// <summary>The world's Void traditions whose chains have not started.</summary>
    public List<LostTraditionDef> UnstartedVoid() => Unstarted().Where(d => d.flavour == LostFlavour.Void).ToList();

    /// <summary>
    /// True when studying may turn up a Void first fragment now: Void exists in this game (Anomaly with its content enabled, which
    /// can change mid-game), the cooldown shared with the other flavours is over and a drawn Void tradition has not started.
    /// </summary>
    public bool CanDropFromStudy => LostFlavours.Active(LostFlavour.Void) && CooldownElapsed && UnstartedVoid().Count > 0;

    /// <summary>
    /// One study session's roll for a Void first fragment. The chance is the knowledge the session gave times
    /// <see cref="LostChainDef.studyChancePerKnowledge"/>. On success the fragment lies next to the studier, found at once, so its
    /// letter goes out and its quest starts. True when one dropped.
    /// </summary>
    public bool TryDropFromStudy(Pawn studier, float knowledge)
    {
        if (knowledge <= 0f || studier == null || studier.MapHeld == null || !CanDropFromStudy) return false;
        if (!Rand.Chance(Mathf.Clamp01(knowledge * Settings.studyChancePerKnowledge))) return false;
        var def = UnstartedVoid().RandomElement();
        var fragment = LostFragments.Make(def, 1);
        if (!GenPlace.TryPlaceThing(fragment, studier.PositionHeld, studier.MapHeld, ThingPlaceMode.Near))
        {
            fragment.Destroy();
            return false;
        }
        var chain = new LostChain { traditionDefName = def.defName, step = ChainStep.Placed, firstFragment = fragment };
        chains.Add(chain);
        lastDropTick = Now;
        MarkFound(chain);
        return true;
    }
}

/// <summary>
/// Every study session on a thing with <see cref="CompStudiable"/> rolls for a Void first fragment, scaled by the anomaly
/// knowledge it gave. Patched on the base class: the monolith's override calls it. Sessions that give no knowledge (a study item
/// that is not an anomaly) never roll.
/// </summary>
[HarmonyPatch(typeof(CompStudiable), nameof(CompStudiable.Study))]
public static class Patch_CompStudiable_Study_Fragment
{
    public static void Postfix(Pawn studier, float anomalyKnowledgeAmount)
    {
        if (!ModsConfig.AnomalyActive || anomalyKnowledgeAmount <= 0f) return;
        LostChains.Current?.TryDropFromStudy(studier, anomalyKnowledgeAmount);
    }
}
