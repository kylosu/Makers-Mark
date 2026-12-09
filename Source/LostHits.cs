using HarmonyLib;
using RimWorld;
using Verse;

namespace MakersMark;

/// <summary>
/// Runs the hit effects: when a wounding hit from the wielder's own weapon lands, each hit effect the weapon carries does what its
/// row's <see cref="LostEffectRules.OnHit"/> says, in table order. The checks every hit effect shares live here: the hit dealt
/// damage, it came from the attacker's wielded weapon (not a thrown grenade or a turret's shot), the target is alive unless the
/// row acts on a killing blow, the target is spawned where the row needs it, and an effect with Otherworldly hunger stops while
/// its item is hungry.
/// </summary>
public static class LostHits
{
    public static void Landed(Thing target, DamageInfo dinfo, float damage, bool turret)
    {
        // Most hits come from no weapon or a weapon with no lost tradition; leave before any per-effect work.
        if (damage <= 0f || dinfo.Weapon == null) return;
        var weapon = LostEffects.WieldedWeapon(dinfo);
        if (weapon == null) return;
        ulong effects = LostEffects.Mask(weapon);
        if ((effects & LostEffects.AnyEffect) == 0UL) return;

        var hit = new LandedHit(target, weapon, dinfo, damage);
        var rows = LostEffectsTable.HitEffects;
        for (int i = 0; i < rows.Length; i++)
        {
            var rules = rows[i];
            if ((effects & LostEffects.Bit(rules.Effect)) == 0UL) continue;
            if (turret && !rules.AlsoTurrets) continue;
            // An effect's own extra hit (EMP's) re-enters here with no weapon, so it returns above and never chains.
            bool dead = target is Pawn pawn ? pawn.Dead : target.Destroyed;
            if (dead && !rules.AlsoKillingBlow) continue;
            if (rules.NeedsSpawned && !target.Spawned) continue;
            if (rules.Toll == LostToll.OtherworldlyHunger && LostTolls.Enabled && !LostHunger.Fed(weapon, rules.Effect)) continue;
            rules.OnHit(hit);
        }
    }
}

[HarmonyPatch(typeof(Pawn), nameof(Pawn.PostApplyDamage))]
public static class Patch_Pawn_PostApplyDamage_LostHits
{
    public static void Postfix(Pawn __instance, DamageInfo dinfo, float totalDamageDealt) =>
        LostHits.Landed(__instance, dinfo, totalDamageDealt, turret: false);
}

/// <summary>Turrets are buildings, so the pawn hook never sees a hit on one.</summary>
[HarmonyPatch(typeof(Building), nameof(Building.PostApplyDamage))]
public static class Patch_Building_PostApplyDamage_LostHits
{
    public static void Postfix(Building __instance, DamageInfo dinfo, float totalDamageDealt)
    {
        if (__instance is Building_Turret) LostHits.Landed(__instance, dinfo, totalDamageDealt, turret: true);
    }
}
