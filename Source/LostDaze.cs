using HarmonyLib;
using RimWorld;
using Verse;

namespace MakersMark;

/// <summary>The Archotech defs the code reaches for. Base game, so never null.</summary>
[DefOf]
public static class LostArchotechDefOf
{
    public static HediffDef MakersMark_LostDaze;
    public static LostPsychicDef MakersMark_LostPsychic;

    static LostArchotechDefOf() { DefOfHelper.EnsureInitializedInCtor(typeof(LostArchotechDefOf)); }
}

/// <summary>Settings of <see cref="LostEffect.PsychicDaze"/>, kept in XML on the daze hediff def.</summary>
public class LostDazeSettings : DefModExtension
{
    /// <summary>Chance a hit dazes a target of normal psychic sensitivity; the chance is this times the target's sensitivity.</summary>
    public float chance = 0.15f;
}

/// <summary>
/// Psychic daze: a hit from the wielder's own weapon with the effect may daze the target. The daze is a mild hediff with a
/// consciousness offset and a timer, so it never downs a healthy pawn and never stacks: a new one resets the timer.
/// </summary>
public static class LostDaze
{
    public static LostDazeSettings Settings => LostArchotechDefOf.MakersMark_LostDaze?.GetModExtension<LostDazeSettings>();

    /// <summary>
    /// True when the pawn cannot be dazed: a mechanoid, a pawn with no psychic sensitivity, or a wearer of the Psychic ward. The
    /// one place the immunity is decided.
    /// </summary>
    public static bool Immune(Pawn pawn)
    {
        return pawn?.health == null || !LostEffects.HasMind(pawn) || LostEffects.Worn(pawn, LostEffect.PsychicWard);
    }

    /// <summary>The chance a hit dazes this pawn: the base chance times its psychic sensitivity, 0 when it is immune.</summary>
    public static float ChanceFor(Pawn pawn)
    {
        var settings = Settings;
        if (settings == null || Immune(pawn)) return 0f;
        return settings.chance * pawn.GetStatValue(StatDefOf.PsychicSensitivity, true, 0);
    }

    /// <summary>Dazes the pawn, or refreshes a daze it already has. A new daze shows its mote, a refresh does not. False when immune.</summary>
    public static bool Daze(Pawn pawn)
    {
        var def = LostArchotechDefOf.MakersMark_LostDaze;
        if (def == null || Immune(pawn)) return false;
        var existing = pawn.health.hediffSet.GetFirstHediffOfDef(def);
        if (existing != null)
        {
            var timer = existing.TryGetComp<HediffComp_Disappears>();
            if (timer != null) timer.ticksToDisappear = timer.Props.disappearsAfterTicks.RandomInRange;
            return true;
        }
        pawn.health.AddHediff(def);
        LostEffects.ShowLanded(pawn, LostEffect.PsychicDaze);
        return true;
    }
}

/// <summary>Psychic daze: a wounding hit from the wielder's own weapon with the effect may daze the target.</summary>
[HarmonyPatch(typeof(Pawn), nameof(Pawn.PostApplyDamage))]
public static class Patch_Pawn_PostApplyDamage_PsychicDaze
{
    public static void Postfix(Pawn __instance, DamageInfo dinfo, float totalDamageDealt)
    {
        if (totalDamageDealt <= 0f || __instance.Dead) return;
        if (LostEffects.WeaponWith(dinfo, LostEffect.PsychicDaze) == null) return;
        if (Rand.Value < LostDaze.ChanceFor(__instance)) LostDaze.Daze(__instance);
    }
}
