using HarmonyLib;
using RimWorld;
using Verse;

namespace MakersMark;

/// <summary>
/// The numbers of the two Archotech wearer effects that work on the mind, kept in XML so playtesting can tune them without a
/// rebuild: <see cref="LostEffect.PsychicAttunement"/> and <see cref="LostEffect.PsychicWard"/>.
/// </summary>
public class LostPsychicDef : Def
{
    /// <summary>Added to the wearer's psychic sensitivity (0.25 is 25 points). A pawn with no sensitivity stays deaf.</summary>
    public float attunementOffset = 0.25f;

    /// <summary>The share of its usual length a psychic shock lasts on a ward wearer.</summary>
    public float shockLengthFactor = 0.5f;
}

/// <summary>Reads <see cref="LostPsychicDef"/>: the one place the attunement and ward numbers are looked up.</summary>
public static class LostPsychic
{
    public static LostPsychicDef Settings => LostArchotechDefOf.MakersMark_LostPsychic;

    public static float AttunementOffset => Settings?.attunementOffset ?? 0f;

    public static float ShockLengthFactor => Settings?.shockLengthFactor ?? 1f;
}

/// <summary>
/// Psychic attunement: raises the wearer's PsychicSensitivity by a fixed amount, once however many pieces carry the effect. It is
/// a part on the stat rather than an offset on the item so two pieces do not add up. A pawn with no sensitivity (a mechanoid, or
/// someone psychically deaf) stays at none: the effect tunes a mind that is there. Added to the stat at startup by
/// <see cref="LostEffectComps"/>.
/// </summary>
public class StatPart_LostAttunement : StatPart
{
    public override void TransformValue(StatRequest req, ref float val)
    {
        if (val > 0f && req.HasThing && LostEffects.Worn(req.Thing as Pawn, LostEffect.PsychicAttunement)) val += LostPsychic.AttunementOffset;
    }

    public override string ExplanationPart(StatRequest req)
    {
        if (!req.HasThing || !(req.Thing is Pawn pawn) || !LostEffects.Worn(pawn, LostEffect.PsychicAttunement)) return null;
        return "MakersMark_LostEffect_AttunementPart".Translate(LostPsychic.AttunementOffset.ToStringPercent("0"), LostEffects.SourcesOnPawn(pawn, LostEffect.PsychicAttunement)).Resolve();
    }
}

/// <summary>
/// Psychic ward against drones: a ward wearer has no psychic drone thought, whichever way the drone reaches them. The thought's
/// worker is switched off for them, so their psychic sensitivity, and the soothes and psycasts that use it, are untouched.
/// </summary>
[HarmonyPatch(typeof(ThoughtWorker_PsychicDrone), "CurrentStateInternal")]
public static class Patch_ThoughtWorker_PsychicDrone_Ward
{
    public static void Postfix(Pawn p, ref ThoughtState __result)
    {
        if (__result.Active && LostEffects.Worn(p, LostEffect.PsychicWard)) __result = ThoughtState.Inactive;
    }
}

/// <summary>Psychic ward against shock: a psychic shock added to a ward wearer, from any source, lasts only part of its usual time.</summary>
[HarmonyPatch(typeof(Pawn_HealthTracker), nameof(Pawn_HealthTracker.AddHediff), new[] { typeof(Hediff), typeof(BodyPartRecord), typeof(DamageInfo?), typeof(DamageWorker.DamageResult) })]
public static class Patch_Pawn_HealthTracker_AddHediff_WardShock
{
    public static void Postfix(Hediff hediff)
    {
        if (hediff?.def != HediffDefOf.PsychicShock || !LostEffects.Worn(hediff.pawn, LostEffect.PsychicWard)) return;
        var timer = hediff.TryGetComp<HediffComp_Disappears>();
        if (timer != null) timer.ticksToDisappear = (int)(timer.ticksToDisappear * LostPsychic.ShockLengthFactor);
    }
}
