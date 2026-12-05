using HarmonyLib;
using RimWorld;
using Verse;

namespace MakersMark;

// Shroud: darkness never works against the wearer. The game has three separate effects of darkness on a pawn, and each is switched
// off here for a wearer, always through LostEffects.Worn (the effect comes from worn apparel only). Aim is left alone: darkness only
// changes it through Ideology precepts, which give bonuses.

/// <summary>The "in darkness" mood thought (<c>ThoughtWorker_Dark</c>) is inactive for a wearer.</summary>
[HarmonyPatch(typeof(ThoughtWorker_Dark), "CurrentStateInternal")]
public static class Patch_ThoughtWorker_Dark_Shroud
{
    public static void Postfix(Pawn p, ref ThoughtState __result)
    {
        if (__result.Active && LostEffects.Worn(p, LostEffect.Shroud)) __result = ThoughtState.Inactive;
    }
}

/// <summary>
/// The dark slowdown on move speed, global work speed and reading, and the lower surgery success, are all one stat part. The stat's
/// explanation reads the same method, so the stat card drops the line for a wearer too.
/// </summary>
[HarmonyPatch(typeof(StatPart_Glow), "ActiveFor")]
public static class Patch_StatPart_Glow_Shroud
{
    public static bool Prefix(Thing t, ref bool __result)
    {
        if (!(t is Pawn pawn) || !LostEffects.Worn(pawn, LostEffect.Shroud)) return true;
        __result = false;
        return false;
    }
}

/// <summary>
/// Unnatural darkness picks who gets the DarknessExposure hediff with this method (the game's own tick, and also its pathing and
/// job checks that keep pawns out of the dark danger), so a wearer is neither exposed nor made to avoid it.
/// </summary>
[HarmonyPatch(typeof(GameCondition_UnnaturalDarkness), nameof(GameCondition_UnnaturalDarkness.AffectedByDarkness))]
public static class Patch_UnnaturalDarkness_AffectedByDarkness_Shroud
{
    public static void Postfix(Pawn pawn, ref bool __result)
    {
        if (__result && LostEffects.Worn(pawn, LostEffect.Shroud)) __result = false;
    }
}

/// <summary>
/// A wearer who puts the item on while already exposed loses the hediff: the game removes it when this says so, and it only asks
/// whether the pawn is still in the darkness.
/// </summary>
[HarmonyPatch(typeof(Hediff_DarknessExposure), nameof(Hediff.ShouldRemove), MethodType.Getter)]
public static class Patch_Hediff_DarknessExposure_ShouldRemove_Shroud
{
    public static void Postfix(Hediff __instance, ref bool __result)
    {
        if (!__result && LostEffects.Worn(__instance.pawn, LostEffect.Shroud)) __result = true;
    }
}
