using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace MakersMark;

/// <summary>
/// The bespoke effect a lost tradition gives its item, on top of its trait. No faction can roll one. They work on an equipped
/// weapon or worn apparel, and on gear lying on the map where it makes sense.
/// </summary>
public enum LostEffect
{
    None,
    /// <summary>The item takes less damage to its hit points.</summary>
    SlowerWear,
    /// <summary>The item mends itself over time, in use or lying on the map.</summary>
    SelfRepair,
    /// <summary>The weapon does more damage to mechanoids.</summary>
    MechanoidDamage,
    /// <summary>Whoever wears the item carries more: per hauling trip, in their inventory and on a caravan.</summary>
    MoreCarry,
    /// <summary>The weapon's hits stagger the target, whatever its size, for longer than a vanilla stagger.</summary>
    Stagger,
    /// <summary>The wounds the weapon makes bleed more.</summary>
    Bleed,
    /// <summary>The weapon does more damage to animals.</summary>
    AnimalDamage,
    /// <summary>The pawn gets +12 points of melee dodge chance, from the weapon it wields or apparel it wears.</summary>
    MeleeDodge,
    /// <summary>The weapon's shots are never thrown off by the target's cover.</summary>
    IgnoresCover,
    /// <summary>The weapon's shots and blasts never harm a pawn whose faction is not hostile to the shooter's.</summary>
    NoFriendlyFire,
    /// <summary>Void. Each hit heals the wielder's wounds for part of the damage it deals. Behaviour comes with its own ticket.</summary>
    Lifedrain,
    /// <summary>Void. Each hit adds psychic pain to the target. Behaviour comes with its own ticket.</summary>
    Agony,
    /// <summary>Void. The wearer's wounds heal much faster and old scars fade. Behaviour comes with its own ticket.</summary>
    Regrowth,
    /// <summary>Void. Hostile invisible pawns near the wearer are made visible, on the gear sweep.</summary>
    Unblinking,
    /// <summary>Void. A target the weapon hits takes more damage from every attacker for a few seconds. Toll: Otherworldly hunger.</summary>
    Marked,
    /// <summary>A hit from the weapon deals a second, separate hit of EMP damage, which stuns machines.</summary>
    EmpOnHit,
    /// <summary>The weapon does more damage to insectoids.</summary>
    InsectoidDamage,
    /// <summary>The weapon does more damage to a big animal, one at or above the def's body size threshold.</summary>
    BigGameDamage,
    /// <summary>The weapon's hit does more damage to a target with no injuries, which is the first hit of a burst.</summary>
    OpeningShot,
    /// <summary>The wearer's wounds heal faster and the body fights disease a little faster.</summary>
    FasterHealing,
    /// <summary>The wearer negotiates better: trade prices, recruiting, enslaving and peace talks.</summary>
    BetterTrade,
    /// <summary>The wearer's Flammability is 0: no fire attaches to them and standing in a fire does nothing. A weapon's own flame hit still damages.</summary>
    Fireproof,
    /// <summary>The wearer's ToxicEnvironmentResistance is 1: no buildup from toxic fallout or tox gas, no lung rot from rot stink.</summary>
    GasImmunity,
    /// <summary>The wounds the weapon makes give more pain for as long as they last.</summary>
    WoundPain,
    /// <summary>A shot that hits the wearer has a small chance to do nothing.</summary>
    DeflectsShots,
    /// <summary>A doctor wearing the item tends a patient who is not in a bed as if they were in a good one.</summary>
    FieldMedic,
    /// <summary>Archotech. A hit may daze the target for a few seconds. Behaviour comes with its own ticket.</summary>
    PsychicDaze,
    /// <summary>Archotech. A hit may send the target fleeing. Behaviour comes with its own ticket.</summary>
    PsychicPanic,
    /// <summary>Archotech. The wearer's psychic sensitivity rises. Behaviour comes with its own ticket.</summary>
    PsychicAttunement,
    /// <summary>Archotech. The wearer takes more before breaking. Behaviour comes with its own ticket.</summary>
    CalmMind,
    /// <summary>Archotech. The wearer shrugs off psychic drones and dazes, and recovers faster from psychic shock. Behaviour comes with its own ticket.</summary>
    PsychicWard,
    /// <summary>Archotech. Colonists near the wearer feel calmer. Behaviour comes with its own ticket.</summary>
    SootheAura,
    /// <summary>An enemy the weapon downs never dies from the game's death-on-downed roll, so it can be captured.</summary>
    Merciful,
    /// <summary>A wild animal the wielder hurts rarely turns manhunter in revenge: the wielder's hunting stealth is at its cap.</summary>
    NoRevenge,
    /// <summary>The wearer shoots with no accuracy penalty from weather or smoke, and none from darkness.</summary>
    ClearSight,
    /// <summary>Archotech. The weapon's shots against a target with a mind are not spoilt by cover, weather, smoke or darkness.</summary>
    Mindsight,
    /// <summary>Void. Darkness never works against the wearer: no dark mood thought, no dark speed penalty, no harm from unnatural darkness.</summary>
    Shroud,
}

/// <summary>
/// Reads the effects an item carries from its lost traditions and applies them. An item with two lost traditions sharing an
/// effect has it once: effects are looked up as a set, never summed. Only the tags that fit the item's slots count.
/// </summary>
public static class LostEffects
{
    /// <summary>Damage the item takes while it has <see cref="LostEffect.SlowerWear"/>: 30% less.</summary>
    public const float WearFactor = 0.7f;

    /// <summary>Weapon damage to a mechanoid with <see cref="LostEffect.MechanoidDamage"/>: 25% more.</summary>
    public const float MechanoidDamageFactor = 1.25f;

    /// <summary>
    /// The tend quality <see cref="LostEffect.FieldMedic"/> adds for a patient not in a bed: 0.10, the same as Core's hospital bed
    /// (its MedicalTendQualityOffset), so the doctor tends on the ground as if in a good bed.
    /// </summary>
    public const float FieldMedicBonus = 0.10f;

    /// <summary>
    /// The wearer's carrying with <see cref="LostEffect.MoreCarry"/>: 50% more. It raises both of the game's separate numbers, the
    /// CarryingCapacity stat (how much one hauling trip moves) and MassUtility.Capacity (35 kg a body size, for inventory and caravans).
    /// </summary>
    public const float CarryFactor = 1.5f;

    /// <summary>
    /// How long a hit with <see cref="LostEffect.Stagger"/> slows the target: 3 seconds, against the 95 ticks of a vanilla melee
    /// hit or shotgun slug. Unlike a vanilla bullet stagger it lands on a target of any size, but see <see cref="StaggerTicksFor"/>.
    /// </summary>
    public const int StaggerTicks = 180;

    /// <summary>
    /// The stagger a hit gives this target: the full length up to body size 1, then shorter in proportion, so a thrumbo (size 4)
    /// gets 45 ticks. At full length, a few shooters could re-stagger a big animal before it recovered and it never reached
    /// them; the playtest batch makersmark-staggerplay showed it.
    /// </summary>
    public static int StaggerTicksFor(Pawn target) => UnityEngine.Mathf.RoundToInt(StaggerTicks / Math.Max(1f, target.BodySize));

    /// <summary>
    /// The EMP damage of the extra hit from <see cref="LostEffect.EmpOnHit"/>. The game's StunHandler stuns 30 ticks for each point,
    /// so 4 is a 2-second stun. Machines then adapt to EMP for about 37 seconds (the def's stunAdaptationTicks), so it cannot stunlock.
    /// </summary>
    public const float EmpDamage = 4f;

    /// <summary>The extra EMP hit for a wounding hit from a wielded weapon with <see cref="LostEffect.EmpOnHit"/>.</summary>
    public static void EmpOnHit(Thing target, DamageInfo dinfo)
    {
        if (WeaponWith(dinfo, LostEffect.EmpOnHit) == null) return;
        target.TakeDamage(new DamageInfo(DamageDefOf.EMP, EmpDamage, 0f, -1f, dinfo.Instigator));
    }

    /// <summary>The stun <see cref="EmpDamage"/> gives, for the info card.</summary>
    public const int EmpStunTicks = 120;

    /// <summary>
    /// The chance a shot that hits a pawn with <see cref="LostEffect.DeflectsShots"/> does nothing: 15%. A field so a test can force
    /// it; it is never changed in play. Lower it first if the effect proves too strong.
    /// </summary>
    public static float DeflectChance = 0.15f;

    /// <summary>The bleed rate of a wound made by a weapon with <see cref="LostEffect.Bleed"/>: 50% more.</summary>
    public const float BleedFactor = 1.5f;

    /// <summary>The pain of a wound made by a weapon with <see cref="LostEffect.WoundPain"/>: 50% more.</summary>
    public const float WoundPainFactor = 1.5f;

    /// <summary>Weapon damage to an animal with <see cref="LostEffect.AnimalDamage"/>: 25% more.</summary>
    public const float AnimalDamageFactor = 1.25f;

    /// <summary>The share of the damage a hit with <see cref="LostEffect.Lifedrain"/> heals the wielder for: 20%. A starting value.</summary>
    public static float LifedrainShare => LostHunger.Share;

    /// <summary>The most psychic pain a target can carry from hits with <see cref="LostEffect.Agony"/>: +30%. A starting value.</summary>
    public const float AgonyPainCap = 0.3f;

    /// <summary>How far from the wearer <see cref="LostEffect.Unblinking"/> reveals hostile invisible pawns: 12 cells. A starting value.</summary>
    public const float UnblinkingRadius = 12f;

    /// <summary>How much faster the wearer's wounds heal with <see cref="LostEffect.Regrowth"/>: three times as fast, so +200%. A starting value.</summary>
    public const float RegrowthHealFactor = 3f;

    /// <summary>
    /// The dodge chance <see cref="LostEffect.MeleeDodge"/> adds to the MeleeDodgeChance stat after its curve: 12 percentage
    /// points, the same for every fighter (a raw bonus before the curve gave a weak fighter four times what a master got).
    /// </summary>
    public const float MeleeDodgeBonus = 0.12f;
    /// <summary>Weapon damage to an insectoid with <see cref="LostEffect.InsectoidDamage"/>: 25% more.</summary>
    public const float InsectoidDamageFactor = 1.25f;

    /// <summary>
    /// Weapon damage to a big animal with <see cref="LostEffect.BigGameDamage"/>: 35% more. It stacks with Animal damage. The body
    /// size that counts as big is <see cref="LostTraditionDef.minTargetBodySize"/>, set in XML.
    /// </summary>
    public const float BigGameDamageFactor = 1.35f;

    /// <summary>Weapon damage to an unhurt target with <see cref="LostEffect.OpeningShot"/>: 30% more.</summary>
    public const float OpeningShotFactor = 1.3f;

    /// <summary>Ticks before the same effect shows another text mote over the same pawn: 3 seconds at normal speed.</summary>
    public const int MoteCooldownTicks = 180;

    /// <summary>The wearer's InjuryHealingFactor with <see cref="LostEffect.FasterHealing"/>: 50% faster. Void's Regrowth heals three times as fast, with a toll.</summary>
    public const float HealingFactor = 1.5f;

    /// <summary>
    /// The wearer's ImmunityGainSpeed with <see cref="LostEffect.FasterHealing"/>: 10% faster. Kept small because it decides whether
    /// a pawn survives a disease.
    /// </summary>
    public const float ImmunityFactor = 1.1f;

    /// <summary>
    /// The wearer's NegotiationAbility and TradePriceImprovement with <see cref="LostEffect.BetterTrade"/>: 25% more. The game caps
    /// TradePriceImprovement at 0.395 after the stat parts, so a top negotiator gains nothing from that half.
    /// </summary>
    public const float TradeFactor = 1.25f;

    /// <summary>
    /// The share of its hit points a self-repairing item mends each in-game hour. A field so a test can speed it up; it is
    /// never changed in play.
    /// </summary>
    public static float RepairPerHour = 0.01f;

    /// <summary>The item's lost tradition tags that fit its slots, in the order it holds them.</summary>
    private static IEnumerable<Tradition> LostTags(Thing thing)
    {
        var comp = CompMakerTags.Of(thing);
        if (comp == null) yield break;
        var tags = comp.Tags;
        int count = Math.Min(tags.Count, comp.SlotCapacity);
        for (int i = 0; i < count; i++)
            if (tags[i].lostDefName != null && tags[i].Lost != null) yield return tags[i];
    }

    public static bool Has(Thing thing, LostEffect effect)
    {
        foreach (var tag in LostTags(thing))
            if (tag.Lost.lostEffect == effect) return true;
        return false;
    }

    /// <summary>The item's first tag in its slots that gives the effect, or null. For state saved on the tag.</summary>
    public static Tradition TagWith(Thing thing, LostEffect effect)
    {
        foreach (var tag in LostTags(thing))
            if (tag.Lost.lostEffect == effect) return tag;
        return null;
    }

    /// <summary>True when the pawn wears a piece of apparel with the effect.</summary>
    public static bool Worn(Pawn pawn, LostEffect effect)
    {
        var worn = pawn?.apparel?.WornApparel;
        if (worn == null) return false;
        for (int i = 0; i < worn.Count; i++)
            if (Has(worn[i], effect)) return true;
        return false;
    }

    /// <summary>True when the pawn's primary weapon has the effect. A weapon in the inventory does not count.</summary>
    public static bool Wielded(Pawn pawn, LostEffect effect)
    {
        var weapon = pawn?.equipment?.Primary;
        return weapon != null && Has(weapon, effect);
    }

    /// <summary>
    /// True when the pawn has the effect from the weapon it wields or the apparel it wears, as a yes or no. This is the one place
    /// an effect on the pawn's own stats or state is looked up: a wearer or wielder effect counts once per pawn, so two items
    /// with the same effect never add up (docs/lost-traditions.md, "Rules for new effects"). Use <see cref="Worn"/> or
    /// <see cref="Wielded"/> only for an effect that must come from one place.
    /// </summary>
    public static bool OnPawn(Pawn pawn, LostEffect effect) => Wielded(pawn, effect) || Worn(pawn, effect);

    /// <summary>The names of the lost traditions, on the weapon the pawn wields and the apparel it wears, that give it the effect.</summary>
    public static string SourcesOnPawn(Pawn pawn, LostEffect effect)
    {
        var names = new List<string>();
        foreach (var thing in Gear(pawn))
            foreach (var tag in LostTags(thing))
                if (tag.Lost.lostEffect == effect && !names.Contains(tag.DisplayName)) names.Add(tag.DisplayName);
        return string.Join(", ", names);
    }

    /// <summary>The apparel the pawn wears, in the order the game lists it. Empty for a pawn that wears none.</summary>
    public static IEnumerable<Thing> WornGear(Pawn pawn)
    {
        var worn = pawn?.apparel?.WornApparel;
        if (worn == null) yield break;
        for (int i = 0; i < worn.Count; i++) yield return worn[i];
    }

    /// <summary>The gear a pawn gets effects from: the weapon it wields (a weapon in the inventory does not count), then the apparel it wears.</summary>
    public static IEnumerable<Thing> Gear(Pawn pawn)
    {
        var weapon = pawn?.equipment?.Primary;
        if (weapon != null) yield return weapon;
        foreach (var apparel in WornGear(pawn)) yield return apparel;
    }

    /// <summary>The first piece of <see cref="Gear"/> that matches, or null. Callers that count once per pawn use this for their gear walk.</summary>
    public static Thing FirstOnPawn(Pawn pawn, Func<Thing, bool> match)
    {
        foreach (var thing in Gear(pawn))
            if (match(thing)) return thing;
        return null;
    }

    /// <summary>The distinct effects the item carries, in the order its tags hold them.</summary>
    public static List<LostEffect> Of(Thing thing)
    {
        var result = new List<LostEffect>();
        foreach (var tag in LostTags(thing))
        {
            var effect = tag.Lost.lostEffect;
            if (effect != LostEffect.None && !result.Contains(effect)) result.Add(effect);
        }
        return result;
    }

    /// <summary>The names of the item's lost traditions that give the effect, for the info card.</summary>
    public static string Sources(Thing thing, LostEffect effect) =>
        string.Join(", ", LostTags(thing).Where(t => t.Lost.lostEffect == effect).Select(t => t.DisplayName));

    /// <summary>
    /// True when the effect does something during the normal use of the category's gear. Weapons barely lose hit points or
    /// are worn, so wear, repair and carrying effects are for apparel; the hit effects are for weapons. See
    /// docs/lost-traditions.md.
    /// </summary>
    public static bool Fits(LostEffect effect, GearCategory category)
    {
        switch (effect)
        {
            case LostEffect.SlowerWear:
            case LostEffect.SelfRepair:
            case LostEffect.MoreCarry:
                return category.IsApparel();
            case LostEffect.FasterHealing:
                return category == GearCategory.Clothing;
            case LostEffect.BetterTrade:
                return category == GearCategory.Headgear || category == GearCategory.Clothing;
            case LostEffect.FieldMedic:
                return category == GearCategory.Utility;
            case LostEffect.MechanoidDamage:
            case LostEffect.AnimalDamage:
            case LostEffect.Stagger:
            case LostEffect.Bleed:
                return category.IsWeapon();
            // One value for the wielder and wearer rows of the pool; the wearer row adds its apparel categories when it is built.
            case LostEffect.MeleeDodge:
                return category == GearCategory.Blade || category == GearCategory.Blunt;
            case LostEffect.InsectoidDamage:
                return category == GearCategory.Blade || category == GearCategory.Blunt || category == GearCategory.Shotgun || category == GearCategory.Heavy;
            case LostEffect.BigGameDamage:
                return category == GearCategory.Rifle;
            case LostEffect.OpeningShot:
                return category == GearCategory.Bow || category == GearCategory.Rifle;
            case LostEffect.IgnoresCover:
                return category == GearCategory.Rifle || category == GearCategory.Pistol;
            case LostEffect.Mindsight:
                return category == GearCategory.Rifle;
            case LostEffect.WoundPain:
                return category == GearCategory.Pistol || category == GearCategory.Bow;
            case LostEffect.ClearSight:
                return category == GearCategory.Headgear;
            case LostEffect.NoRevenge:
                return category == GearCategory.Bow;
            case LostEffect.EmpOnHit:
                return category == GearCategory.Rifle || category == GearCategory.Heavy || category == GearCategory.Blunt;
            case LostEffect.Merciful:
                return category == GearCategory.Blunt;
            case LostEffect.NoFriendlyFire:
                return category == GearCategory.Heavy || category == GearCategory.Shotgun || category == GearCategory.Rifle;
            case LostEffect.Lifedrain:
                return category == GearCategory.Blade || category == GearCategory.Blunt;
            case LostEffect.Agony:
                return category == GearCategory.Pistol || category == GearCategory.Rifle;
            case LostEffect.Regrowth:
                return category == GearCategory.Armour || category == GearCategory.Clothing;
            case LostEffect.Unblinking:
                return category == GearCategory.Headgear;
            case LostEffect.Marked:
                return category == GearCategory.Shotgun || category == GearCategory.Bow;
            case LostEffect.Shroud:
                return category == GearCategory.Utility;
            case LostEffect.Fireproof:
                return category == GearCategory.Armour;
            case LostEffect.GasImmunity:
                return category == GearCategory.Headgear;
            case LostEffect.DeflectsShots:
                return category == GearCategory.Armour;
            case LostEffect.PsychicDaze:
                return category.IsWeapon();
            case LostEffect.PsychicPanic:
                return category == GearCategory.Rifle || category == GearCategory.Blade || category == GearCategory.Pistol;
            case LostEffect.PsychicAttunement:
            case LostEffect.PsychicWard:
                return category.IsApparel();
            case LostEffect.SootheAura:
                return category == GearCategory.Headgear || category == GearCategory.Armour || category == GearCategory.Utility;
            case LostEffect.CalmMind:
                return category == GearCategory.Headgear;
            default:
                return false;
        }
    }

    public static string Label(LostEffect effect) => ("MakersMark_LostEffect_" + effect + "_Label").Translate();

    /// <summary>The effect's size as the info card shows it, such as "-30% damage taken".</summary>
    public static string Value(LostEffect effect, Thing item = null)
    {
        float share;
        switch (effect)
        {
            case LostEffect.PsychicPanic:
                return ("MakersMark_LostEffect_" + effect + "_Value").Translate(Math.Round(PanicChance(item) * 100f).ToString("0")).Resolve();
            case LostEffect.SlowerWear: share = 1f - WearFactor; break;
            case LostEffect.SelfRepair: share = RepairPerHour; break;
            case LostEffect.MechanoidDamage: share = MechanoidDamageFactor - 1f; break;
            case LostEffect.MoreCarry: share = CarryFactor - 1f; break;
            case LostEffect.Bleed: share = BleedFactor - 1f; break;
            case LostEffect.WoundPain: share = WoundPainFactor - 1f; break;
            case LostEffect.FieldMedic: share = FieldMedicBonus; break;
            case LostEffect.AnimalDamage: share = AnimalDamageFactor - 1f; break;
            case LostEffect.MeleeDodge:
                return ("MakersMark_LostEffect_" + effect + "_Value").Translate(Math.Round(MeleeDodgeBonus * 100f).ToString("0")).Resolve();
            case LostEffect.FasterHealing:
                return ("MakersMark_LostEffect_" + effect + "_Value").Translate(Math.Round((HealingFactor - 1f) * 100f).ToString("0"), Math.Round((ImmunityFactor - 1f) * 100f).ToString("0")).Resolve();
            case LostEffect.BetterTrade: share = TradeFactor - 1f; break;
            case LostEffect.Lifedrain: share = LifedrainShare; break;
            case LostEffect.Agony: share = AgonyPainCap; break;
            case LostEffect.Regrowth: share = RegrowthHealFactor - 1f; break;
            case LostEffect.InsectoidDamage: share = InsectoidDamageFactor - 1f; break;
            case LostEffect.BigGameDamage: share = BigGameDamageFactor - 1f; break;
            case LostEffect.OpeningShot: share = OpeningShotFactor - 1f; break;
            case LostEffect.DeflectsShots: share = DeflectChance; break;
            case LostEffect.PsychicDaze:
                return ("MakersMark_LostEffect_" + effect + "_Value").Translate(Math.Round((LostDaze.Settings?.chance ?? 0f) * 100f).ToString("0")).Resolve();
            case LostEffect.PsychicAttunement:
                return ("MakersMark_LostEffect_" + effect + "_Value").Translate(Math.Round(LostPsychic.AttunementOffset * 100f).ToString("0")).Resolve();
            case LostEffect.CalmMind:
            case LostEffect.PsychicWard:
            case LostEffect.SootheAura:
                // Archotech effects: no numbers on the card until their behaviour is built, so the value is a fixed line.
                return ("MakersMark_LostEffect_" + effect + "_Value").Translate().Resolve();
            case LostEffect.NoFriendlyFire:
            case LostEffect.Fireproof:
            case LostEffect.GasImmunity:
            case LostEffect.Merciful:
            case LostEffect.NoRevenge:
            case LostEffect.Shroud:
                return ("MakersMark_LostEffect_" + effect + "_Value").Translate().Resolve();
            case LostEffect.Marked:
                return ("MakersMark_LostEffect_" + effect + "_Value").Translate(Math.Round((MarkedFactor - 1f) * 100f).ToString("0"), MarkedTicks.TicksToSeconds().ToString("0.#")).Resolve();
            case LostEffect.EmpOnHit:
                return ("MakersMark_LostEffect_" + effect + "_Value").Translate(EmpStunTicks.TicksToSeconds().ToString("0.#")).Resolve();
            case LostEffect.Stagger:
                return ("MakersMark_LostEffect_" + effect + "_Value").Translate(StaggerTicks.TicksToSeconds().ToString("0.#")).Resolve();
            case LostEffect.Unblinking:
                return ("MakersMark_LostEffect_" + effect + "_Value").Translate(UnblinkingRadius.ToString("0")).Resolve();
            case LostEffect.ClearSight:
            case LostEffect.IgnoresCover:
            case LostEffect.Mindsight:
                return ("MakersMark_LostEffect_" + effect + "_Value").Translate().Resolve();
            default: return "";
        }
        return ("MakersMark_LostEffect_" + effect + "_Value").Translate(Math.Round(share * 100f).ToString("0")).Resolve();
    }

    /// <summary>
    /// True when the thing has a mind for a psychic effect to reach: a pawn that is not a mechanoid and whose psychic sensitivity is
    /// above zero. Mindsight uses it, and Psychic daze's immunity should too.
    /// </summary>
    public static bool HasMind(Thing thing) =>
        thing is Pawn pawn && !pawn.RaceProps.IsMechanoid && pawn.GetStatValue(StatDefOf.PsychicSensitivity) > 0f;

    /// <summary>True when a shooter of this faction never harms the target: a pawn with a faction not hostile to the shooter's.</summary>
    public static bool Spares(Faction shooter, Pawn target) =>
        shooter != null && target?.Faction != null && !target.Faction.HostileTo(shooter);

    /// <summary>
    /// Mends the item by the share of its hit points the elapsed ticks earn, rounded randomly so a short sweep still adds up over
    /// time. Does nothing for an undamaged item or one without the effect.
    /// </summary>
    /// <summary>
    /// The attacker's wielded weapon when the hit came from it and it has the effect, else null. Only the wielder's own weapon
    /// counts, so a thrown grenade or a turret's shot does not.
    /// </summary>
    public static Thing WeaponWith(DamageInfo dinfo, LostEffect effect)
    {
        var weapon = WieldedWeapon(dinfo);
        return weapon != null && Has(weapon, effect) ? weapon : null;
    }

    /// <summary>
    /// The attacker's wielded weapon when the hit came from it, else null: its primary's def is the hit's weapon. A thrown grenade
    /// or a turret's shot does not count.
    /// </summary>
    public static ThingWithComps WieldedWeapon(DamageInfo dinfo)
    {
        if (!(dinfo.Instigator is Pawn attacker) || dinfo.Weapon == null) return null;
        var weapon = attacker.equipment?.Primary;
        return weapon != null && weapon.def == dinfo.Weapon ? weapon : null;
    }

    /// <summary>The Psychic panic chance of a hit with this item for a target of normal psychic sensitivity, from its def's XML; 0 without the effect.</summary>
    public static float PanicChance(Thing item)
    {
        if (item == null) return 0f;
        foreach (var tag in LostTags(item))
            if (tag.Lost.lostEffect == LostEffect.PsychicPanic) return tag.Lost.panicChance;
        return 0f;
    }

    /// <summary>
    /// Rolls a Psychic panic against the target and, on success, puts it in the PanicFlee mental state. The chance is scaled by the
    /// target's psychic sensitivity, so a mechanoid or a pawn with none is immune. A target already in a mental state, or one
    /// that is downed or not on a map, is left alone. Returns true when the target started fleeing.
    /// </summary>
    public static bool TryPanic(Pawn target, float chance)
    {
        if (target == null || target.Dead || !target.Spawned || target.Downed || target.InMentalState) return false;
        if (!HasMind(target) || target.mindState?.mentalStateHandler == null) return false;
        float sensitivity = target.GetStatValue(StatDefOf.PsychicSensitivity);
        if (!Rand.Chance(chance * sensitivity)) return false;
        if (!target.mindState.mentalStateHandler.TryStartMentalState(MentalStateDefOf.PanicFlee)) return false;
        ShowLanded(target, LostEffect.PsychicPanic);
        return true;
    }

    /// <summary>The body size from which an animal counts as big game for this weapon: the def's XML threshold.</summary>
    public static float BigGameSize(Thing weapon)
    {
        foreach (var tag in LostTags(weapon))
            if (tag.Lost.lostEffect == LostEffect.BigGameDamage) return tag.Lost.minTargetBodySize;
        return float.MaxValue;
    }

    /// <summary>
    /// True when the pawn has no injury that is still a wound. A permanent injury (an old scar, a missing part's stump) does not
    /// count against it, so a scarred veteran is still unhurt; a tended wound does count.
    /// </summary>
    public static bool Unhurt(Pawn pawn)
    {
        var hediffs = pawn.health?.hediffSet?.hediffs;
        if (hediffs == null) return true;
        for (int i = 0; i < hediffs.Count; i++)
            if (hediffs[i] is Hediff_Injury injury && !injury.IsPermanent()) return false;
        return true;
    }

    /// <summary>
    /// Adds one stack of <see cref="LostEffect.Agony"/> pain to the target: a hit that wounded it, from the wielder's own weapon.
    /// The hediff def holds the numbers (pain per stack, the cap, the fade). Mechanoids and pawns that feel no pain get nothing.
    /// The mote shows on the first stack only.
    /// </summary>
    public static void Agonise(Pawn target)
    {
        var def = LostVoidDefOf.MakersMark_LostAgony;
        if (def == null || target?.health == null || !FeelsPain(target)) return;
        bool first = target.health.hediffSet.GetFirstHediffOfDef(def) == null;
        HealthUtility.AdjustSeverity(target, def, def.initialSeverity);
        if (first) ShowLanded(target, LostEffect.Agony);
    }

    /// <summary>
    /// <see cref="LostEffect.Unblinking"/>: reveals every hostile invisible pawn within <see cref="UnblinkingRadius"/> of the wearer.
    /// Only pawns hostile to the wearer, so a colonist hidden by an invisibility psycast stays hidden. Sightstealers and revenants hide
    /// again on their own; the next sweep reveals them while they stay in range.
    /// </summary>
    public static void Unblink(Pawn wearer)
    {
        if (!wearer.Spawned || !Worn(wearer, LostEffect.Unblinking)) return;
        var pawns = wearer.Map.mapPawns.AllPawnsSpawned;
        for (int i = 0; i < pawns.Count; i++)
        {
            var other = pawns[i];
            if (other == wearer || !other.Position.InHorDistOf(wearer.Position, UnblinkingRadius)) continue;
            if (!other.HostileTo(wearer) || !other.IsPsychologicallyInvisible()) continue;
            other.GetInvisibilityComp()?.BecomeVisible();
        }
    }

    /// <summary>The damage factor of the mark, read from its hediff's stage so the number lives in XML only. 1.15 without Anomaly.</summary>
    public static float MarkedFactor =>
        LostVoidDefOf.MakersMark_LostMarked?.stages?.FirstOrDefault()?.statFactors?.FirstOrDefault(m => m.stat == StatDefOf.IncomingDamageFactor)?.value ?? 1.15f;

    /// <summary>How long the mark lasts, read from the hediff's disappear comp. 300 ticks without Anomaly.</summary>
    public static int MarkedTicks =>
        LostVoidDefOf.MakersMark_LostMarked?.CompProps<HediffCompProperties_Disappears>()?.disappearsAfterTicks.min ?? 300;

    /// <summary>
    /// Marks the target: one hediff that raises its incoming damage, refreshed and never stacked by a second hit. Adding the same
    /// hediff again merges without restarting the comp's timer, so an existing mark has its timer restarted instead. The mote shows
    /// on the first mark only.
    /// </summary>
    public static void Mark(Pawn target)
    {
        var def = LostVoidDefOf.MakersMark_LostMarked;
        if (def == null || target?.health == null) return;
        var existing = target.health.hediffSet.GetFirstHediffOfDef(def);
        if (existing != null)
        {
            existing.TryGetComp<HediffComp_Disappears>()?.ResetElapsedTicks();
            return;
        }
        target.health.AddHediff(def);
        ShowLanded(target, LostEffect.Marked);
    }

    /// <summary>False for a mechanoid or other non-flesh pawn, and for one whose pain factor is zero, from a gene or a hediff.</summary>
    public static bool FeelsPain(Pawn pawn)
    {
        if (pawn.RaceProps.IsMechanoid || !pawn.RaceProps.IsFlesh) return false;
        if (pawn.genes != null && pawn.genes.PainFactor <= 0f) return false;
        var hediffs = pawn.health.hediffSet.hediffs;
        for (int i = 0; i < hediffs.Count; i++)
            if (hediffs[i].PainFactor <= 0f) return false;
        return true;
    }

    /// <summary>
    /// Shows the effect's short text over the pawn it landed on, at most once per pawn and effect every
    /// <see cref="MoteCooldownTicks"/>. Does nothing, and starts no cooldown, for a pawn that is not spawned, not on the map the
    /// player is viewing or in a fogged cell. Returns true when a mote was thrown. Call it only after the effect did something.
    /// </summary>
    public static bool ShowLanded(Pawn target, LostEffect effect)
    {
        if (target == null || !target.Spawned) return false;
        var map = target.Map;
        if (map != Find.CurrentMap || !target.Position.ShouldSpawnMotesAt(map) || target.Position.Fogged(map)) return false;
        if (!LostEffectsSweep.TryStartMote(target.thingIDNumber, effect, Find.TickManager.TicksGame)) return false;
        MoteMaker.ThrowText(target.DrawPos, map, ("MakersMark_LostEffect_" + effect + "_Mote").Translate().Resolve(), UnityEngine.Color.white);
        return true;
    }

    public static void Repair(Thing thing, int ticks)
    {
        if (thing == null || !thing.def.useHitPoints || thing.HitPoints >= thing.MaxHitPoints || thing.HitPoints <= 0) return;
        if (!Has(thing, LostEffect.SelfRepair)) return;
        float mend = thing.MaxHitPoints * RepairPerHour * ticks / GenDate.TicksPerHour;
        int whole = (int)mend;
        if (Rand.Value < mend - whole) whole++;
        if (whole > 0) thing.HitPoints = Math.Min(thing.MaxHitPoints, thing.HitPoints + whole);
    }
}

/// <summary>
/// Mends self-repairing gear. An equipped weapon ticks only its verbs and worn apparel ticks no comps, so the item's own tick
/// cannot do it: this sweeps the colonists' gear and, on the same rare tick, the weapons and apparel lying on the maps.
/// </summary>
public sealed class LostEffectsSweep : GameComponent
{
    /// <summary>Ticks between sweeps: the length of a rare tick.</summary>
    public const int Interval = 250;

    public LostEffectsSweep(Game game) { }

    // The tick each pawn last showed each effect's mote. Not saved: a loaded game starts empty.
    private readonly Dictionary<(int pawn, LostEffect effect), int> lastMote = new Dictionary<(int, LostEffect), int>();

    /// <summary>True, and starts the cooldown, when the pawn has not shown this effect's mote within the cooldown.</summary>
    public static bool TryStartMote(int pawnId, LostEffect effect, int now)
    {
        var self = Current.Game?.GetComponent<LostEffectsSweep>();
        if (self == null) return true;
        var key = (pawnId, effect);
        if (self.lastMote.TryGetValue(key, out int last) && now - last < LostEffects.MoteCooldownTicks && now >= last) return false;
        self.lastMote[key] = now;
        return true;
    }

    public override void GameComponentTick()
    {
        if (Find.TickManager.TicksGame % Interval != 0) return;
        Sweep(Interval);
        Wear(Interval);
        Unblink();
        LostPull.Sweep(Interval);
    }

    /// <summary>
    /// Credits each piece of apparel on a pawn with <paramref name="ticks"/> of being worn, for Runic gear that grows by days worn.
    /// Anyone's wear counts (a colonist, a guest, a raider); apparel lying on the ground or in storage is not on a pawn, so does not.
    /// </summary>
    public static void Wear(int ticks)
    {
        foreach (var map in Find.Maps)
        {
            var pawns = map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < pawns.Count; i++) WearOf(pawns[i], ticks);
        }
        // A caravan's colonists are not on a map; those on a map were counted above.
        foreach (var pawn in PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists)
            if (!pawn.Spawned) WearOf(pawn, ticks);
    }

    /// <summary>Applies <see cref="LostEffect.Unblinking"/> for each colonist on a map who wears it.</summary>
    public static void Unblink()
    {
        if (!ModsConfig.AnomalyActive) return;
        foreach (var map in Find.Maps)
        {
            var pawns = map.mapPawns.FreeColonistsSpawned;
            for (int i = 0; i < pawns.Count; i++) LostEffects.Unblink(pawns[i]);
        }
    }

    private static void WearOf(Pawn pawn, int ticks)
    {
        var worn = pawn.apparel?.WornApparel;
        if (worn == null) return;
        for (int i = 0; i < worn.Count; i++) CompMakerTags.Of(worn[i])?.Wear(ticks);
    }

    /// <summary>One sweep, crediting each item with <paramref name="ticks"/> of mending.</summary>
    public static void Sweep(int ticks)
    {
        foreach (var map in Find.Maps)
        {
            Mend(map.listerThings.ThingsInGroup(ThingRequestGroup.Weapon), ticks);
            Mend(map.listerThings.ThingsInGroup(ThingRequestGroup.Apparel), ticks);
        }
        foreach (var pawn in PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists)
        {
            if (pawn.equipment != null) Mend(pawn.equipment.AllEquipmentListForReading, ticks);
            if (pawn.apparel != null) Mend(pawn.apparel.WornApparel, ticks);
        }
    }

    // A plain loop: the lists can be long, and mending never adds or removes an item.
    private static void Mend<T>(IList<T> things, int ticks) where T : Thing
    {
        for (int i = 0; i < things.Count; i++) LostEffects.Repair(things[i], ticks);
    }
}

public class CompProperties_LostEffects : CompProperties
{
    public CompProperties_LostEffects() { compClass = typeof(CompLostEffects); }
}

/// <summary>Shows each lost tradition effect on the item's info card, one line each, under the Traits line.</summary>
public class CompLostEffects : ThingComp
{
    public override IEnumerable<StatDrawEntry> SpecialDisplayStats()
    {
        int order = 4898;
        foreach (var effect in LostEffects.Of(parent))
        {
            string description = ("MakersMark_LostEffect_" + effect + "_Desc").Translate().Resolve()
                + "\n\n" + "MakersMark_LostEffect_From".Translate(LostEffects.Sources(parent, effect)).Resolve();
            yield return new StatDrawEntry(StatCategoryDefOf.Basics, LostEffects.Label(effect), LostEffects.Value(effect, parent), description, order--);
            // The effect's toll goes right under it.
            var toll = LostTolls.For(effect);
            if (toll == LostToll.None) continue;
            string tollDescription = ("MakersMark_LostToll_" + toll + "_Desc").Translate().Resolve();
            yield return new StatDrawEntry(StatCategoryDefOf.Basics, LostTolls.Label(toll), LostTolls.Value(toll), tollDescription, order--);
        }
    }

    /// <summary>The state of each toll the item carries, one line each. Tolls send no letters or alerts: this line is where they show.</summary>
    public override string CompInspectStringExtra()
    {
        var lines = new List<string>();
        foreach (var toll in LostTolls.Of(parent))
        {
            var state = LostTolls.State(parent, toll);
            if (state != null) lines.Add(state);
        }
        return lines.Count == 0 ? null : string.Join("\n", lines);
    }
}

/// <summary>
/// Puts the effects comp on every item that can take a tag, the bleed mark on every injury def, and the carrying and deterioration
/// parts on their stats, at startup.
/// </summary>
[StaticConstructorOnStartup]
public static class LostEffectComps
{
    /// <summary>Adds the part to the stat unless it already has one of that class.</summary>
    public static void AddStatPart<T>(StatDef stat) where T : StatPart, new()
    {
        stat.parts ??= new List<StatPart>();
        if (!stat.parts.Any(p => p is T)) stat.parts.Add(new T { parentStat = stat });
        Uncache(stat);
    }

    private static void AddFactor(StatDef stat, LostEffect effect, float factor)
    {
        stat.parts ??= new List<StatPart>();
        if (!stat.parts.Any(p => p is StatPart_LostFactor f && f.effect == effect))
            stat.parts.Add(new StatPart_LostFactor { parentStat = stat, effect = effect, factor = factor });
        Uncache(stat);
    }

    /// <summary>
    /// The game caches a stat with no parts per thing for good. Without a DLC that gives such a stat a modifier (Biotech's genes
    /// do for InjuryHealingFactor), a part added here would never be read for a pawn that already had its value looked up.
    /// </summary>
    private static void Uncache(StatDef stat)
    {
        if (!stat.immutable) return;
        stat.immutable = false;
        stat.Worker.SetCacheability(false);
    }

    static LostEffectComps()
    {
        AddStatPart<StatPart_LostCarry>(StatDefOf.CarryingCapacity);
        AddStatPart<StatPart_LostMeleeDodge>(StatDefOf.MeleeDodgeChance);
        AddFactor(StatDefOf.InjuryHealingFactor, LostEffect.FasterHealing, LostEffects.HealingFactor);
        AddFactor(StatDefOf.ImmunityGainSpeed, LostEffect.FasterHealing, LostEffects.ImmunityFactor);
        AddFactor(StatDefOf.InjuryHealingFactor, LostEffect.Regrowth, LostEffects.RegrowthHealFactor);
        AddFactor(StatDefOf.TradePriceImprovement, LostEffect.BetterTrade, LostEffects.TradeFactor);
        AddFactor(StatDefOf.NegotiationAbility, LostEffect.BetterTrade, LostEffects.TradeFactor);
        AddStatPart<StatPart_LostFireproof>(StatDefOf.Flammability);
        AddStatPart<StatPart_LostGasImmunity>(StatDefOf.ToxicEnvironmentResistance);
        AddStatPart<StatPart_LostAttunement>(StatDefOf.PsychicSensitivity);
        AddStatPart<StatPart_LostStealth>(StatDefOf.HuntingStealth);
        AddStatPart<StatPart_LostDeterioration>(StatDefOf.DeteriorationRate);
        foreach (var def in DefDatabase<HediffDef>.AllDefsListForReading)
        {
            if (def.hediffClass == null || !typeof(Hediff_Injury).IsAssignableFrom(def.hediffClass)) continue;
            def.comps ??= new List<HediffCompProperties>();
            if (!def.comps.Any(c => c is HediffCompProperties_LostBleed)) def.comps.Add(new HediffCompProperties_LostBleed());
        }
        foreach (var def in DefDatabase<ThingDef>.AllDefsListForReading)
        {
            if (!typeof(ThingWithComps).IsAssignableFrom(def.thingClass) || !GearClassifier.TakesTags(def)) continue;
            def.comps ??= new List<CompProperties>();
            if (def.comps.Any(c => c.compClass == typeof(CompLostEffects))) continue;
            def.comps.Add(new CompProperties_LostEffects());
        }
    }
}

/// <summary>
/// More carrying per hauling trip for a pawn wearing gear with <see cref="LostEffect.MoreCarry"/>. Added to the CarryingCapacity
/// stat at startup by <see cref="LostEffectComps"/>: the stat already has parts, so it is not cached for good the way a partless
/// stat is.
/// </summary>
public class StatPart_LostCarry : StatPart
{
    public override void TransformValue(StatRequest req, ref float val)
    {
        if (req.HasThing && LostEffects.OnPawn(req.Thing as Pawn, LostEffect.MoreCarry)) val *= LostEffects.CarryFactor;
    }

    public override string ExplanationPart(StatRequest req) =>
        req.HasThing && LostEffects.OnPawn(req.Thing as Pawn, LostEffect.MoreCarry)
            ? "MakersMark_LostEffect_CarryPart".Translate(LostEffects.CarryFactor.ToString("0.###")).Resolve() : null;
}

/// <summary>
/// Multiplies a pawn stat by <see cref="factor"/> for a pawn with <see cref="effect"/>. Added to the stats of the wearer effects
/// that scale a stat, by <see cref="LostEffectComps"/>; the stat's own cap, if any, applies after it.
/// </summary>
public class StatPart_LostFactor : StatPart
{
    public LostEffect effect;
    public float factor = 1f;

    public override void TransformValue(StatRequest req, ref float val)
    {
        if (req.HasThing && LostEffects.OnPawn(req.Thing as Pawn, effect)) val *= factor;
    }

    public override string ExplanationPart(StatRequest req)
    {
        if (!req.HasThing || !(req.Thing is Pawn pawn) || !LostEffects.OnPawn(pawn, effect)) return null;
        return "MakersMark_LostEffect_FactorPart".Translate(factor.ToString("0.###"), LostEffects.SourcesOnPawn(pawn, effect)).Resolve();
    }
}

/// <summary>
/// Flammability 0 for a pawn with <see cref="LostEffect.Fireproof"/>. The game then refuses to attach fire (it needs 0.01), skips the
/// pawn when a burning cell picks what to damage, and puts out a fire already on them. A weapon's own flame damage is a plain hit and
/// still lands.
/// </summary>
public class StatPart_LostFireproof : StatPart
{
    public override void TransformValue(StatRequest req, ref float val)
    {
        if (req.HasThing && LostEffects.OnPawn(req.Thing as Pawn, LostEffect.Fireproof)) val = 0f;
    }

    public override string ExplanationPart(StatRequest req)
    {
        if (!req.HasThing || !(req.Thing is Pawn pawn) || !LostEffects.OnPawn(pawn, LostEffect.Fireproof)) return null;
        return "MakersMark_LostEffect_FireproofPart".Translate(LostEffects.SourcesOnPawn(pawn, LostEffect.Fireproof)).Resolve();
    }
}

/// <summary>
/// Toxic environment resistance 1 for a pawn with <see cref="LostEffect.GasImmunity"/>: toxic fallout, tox gas damage and the
/// rot stink exposure hediff, which scales its growth by one minus this stat, all stop. See also <see cref="Patch_GasUtility_IsAffectedByExposure"/>.
/// </summary>
public class StatPart_LostGasImmunity : StatPart
{
    public override void TransformValue(StatRequest req, ref float val)
    {
        if (req.HasThing && LostEffects.OnPawn(req.Thing as Pawn, LostEffect.GasImmunity)) val = 1f;
    }

    public override string ExplanationPart(StatRequest req)
    {
        if (!req.HasThing || !(req.Thing is Pawn pawn) || !LostEffects.OnPawn(pawn, LostEffect.GasImmunity)) return null;
        return "MakersMark_LostEffect_GasImmunityPart".Translate(LostEffects.SourcesOnPawn(pawn, LostEffect.GasImmunity)).Resolve();
    }
}

/// <summary>
/// Biotech's tox gas also gives a ToxGasExposure hediff to anyone this method says is affected, whatever their resistance, so a
/// pawn with <see cref="LostEffect.GasImmunity"/> is not. The method is in the base assembly and only Biotech's gas calls it.
/// </summary>
[HarmonyPatch(typeof(GasUtility), nameof(GasUtility.IsAffectedByExposure))]
public static class Patch_GasUtility_IsAffectedByExposure
{
    public static void Postfix(Pawn pawn, ref bool __result)
    {
        if (__result && LostEffects.OnPawn(pawn, LostEffect.GasImmunity)) __result = false;
    }
}

/// <summary>
/// Explains the <see cref="LostEffect.MeleeDodge"/> bonus on the MeleeDodgeChance stat. The bonus itself is added after the
/// stat's curve by <see cref="Patch_StatWorker_FinalizeValue_MeleeDodge"/>, since a stat part only runs before it. Vanilla
/// already denies dodging to a pawn aiming a ranged weapon, downed or surprised; this does not touch that.
/// </summary>
public class StatPart_LostMeleeDodge : StatPart
{
    public override void TransformValue(StatRequest req, ref float val) { }

    public override string ExplanationPart(StatRequest req)
    {
        if (!req.HasThing || !(req.Thing is Pawn pawn) || !LostEffects.OnPawn(pawn, LostEffect.MeleeDodge)) return null;
        return "MakersMark_LostEffect_MeleeDodgePart".Translate(Math.Round(LostEffects.MeleeDodgeBonus * 100f).ToString("0"), LostEffects.SourcesOnPawn(pawn, LostEffect.MeleeDodge)).Resolve();
    }
}

/// <summary>
/// Adds <see cref="LostEffects.MeleeDodgeBonus"/> to the finished MeleeDodgeChance, after the game's post-process curve, so every
/// fighter gains the same. Once per pawn, however many items carry the effect.
/// </summary>
[HarmonyPatch(typeof(StatWorker), nameof(StatWorker.FinalizeValue))]
public static class Patch_StatWorker_FinalizeValue_MeleeDodge
{
    public static void Postfix(StatDef ___stat, StatRequest req, ref float val, bool applyPostProcess)
    {
        // A pawn that cannot move cannot dodge: the stat's capacity factor already makes it 0, so the flat bonus must not lift it.
        if (!applyPostProcess || ___stat != StatDefOf.MeleeDodgeChance) return;
        if (req.HasThing && req.Thing is Pawn pawn && LostEffects.OnPawn(pawn, LostEffect.MeleeDodge)
            && pawn.health.capacities.GetLevel(PawnCapacityDefOf.Moving) > 0f) val += LostEffects.MeleeDodgeBonus;
    }
}

/// <summary>
/// Total hunting stealth for a pawn with <see cref="LostEffect.NoRevenge"/>. The game multiplies a hurt wild animal's chance of
/// turning manhunter by one minus its attacker's HuntingStealth; the stat's curve tops out at 90%, so a hurt animal rarely turns
/// on the pawn but still can. Added to the stat at startup by <see cref="LostEffectComps"/>.
/// </summary>
public class StatPart_LostStealth : StatPart
{
    public override void TransformValue(StatRequest req, ref float val)
    {
        if (req.HasThing && LostEffects.OnPawn(req.Thing as Pawn, LostEffect.NoRevenge)) val = 1f;
    }

    public override string ExplanationPart(StatRequest req) =>
        req.HasThing && LostEffects.OnPawn(req.Thing as Pawn, LostEffect.NoRevenge)
            ? "MakersMark_LostEffect_StealthPart".Translate().Resolve() : null;
}

/// <summary>
/// More inventory and caravan capacity for a pawn wearing gear with <see cref="LostEffect.MoreCarry"/>. The game works that
/// capacity out from body size alone, not from the CarryingCapacity stat, so it needs its own patch.
/// </summary>
[HarmonyPatch(typeof(MassUtility), nameof(MassUtility.Capacity))]
public static class Patch_MassUtility_Capacity_MoreCarry
{
    public static void Postfix(Pawn p, System.Text.StringBuilder explanation, ref float __result)
    {
        if (__result <= 0f || !LostEffects.OnPawn(p, LostEffect.MoreCarry)) return;
        __result *= LostEffects.CarryFactor;
        explanation?.Append("\n  - " + "MakersMark_LostEffect_CarryPart".Translate(LostEffects.CarryFactor.ToString("0.###")).Resolve());
    }
}

/// <summary>
/// Slower wear also slows deterioration: gear left lying unroofed deteriorates at <see cref="LostEffects.WearFactor"/> of the
/// usual rate. Added to the DeteriorationRate stat at startup by <see cref="LostEffectComps"/>.
/// </summary>
public class StatPart_LostDeterioration : StatPart
{
    public override void TransformValue(StatRequest req, ref float val)
    {
        if (req.HasThing && LostEffects.Has(req.Thing, LostEffect.SlowerWear)) val *= LostEffects.WearFactor;
    }

    public override string ExplanationPart(StatRequest req) =>
        req.HasThing && LostEffects.Has(req.Thing, LostEffect.SlowerWear)
            ? "MakersMark_LostEffect_DeteriorationPart".Translate(LostEffects.WearFactor.ToString("0.###")).Resolve() : null;
}

/// <summary>Slower wear: the item takes less damage to its hit points, whether a weapon or apparel.</summary>
[HarmonyPatch(typeof(Thing), nameof(Thing.TakeDamage))]
public static class Patch_Thing_TakeDamage_SlowerWear
{
    public static void Prefix(Thing __instance, ref DamageInfo dinfo)
    {
        // Gear only, and the cheap type test first: this runs for every thing that takes damage.
        if (!(__instance is Apparel) && !__instance.def.IsWeapon) return;
        if (LostEffects.Has(__instance, LostEffect.SlowerWear)) dinfo.SetAmount(dinfo.Amount * LostEffects.WearFactor);
    }
}

/// <summary>
/// Mechanoid and animal damage: a hit from the wielder's own weapon does more when it has the effect and the target is a
/// mechanoid or an animal.
/// </summary>
[HarmonyPatch(typeof(Pawn), "PreApplyDamage")]
public static class Patch_Pawn_PreApplyDamage_MechanoidDamage
{
    public static void Prefix(Pawn __instance, ref DamageInfo dinfo)
    {
        // Every effect here needs the wielder's own weapon; skip the rest of the work for any other hit.
        if (dinfo.Weapon == null || !(dinfo.Instigator is Pawn)) return;
        var race = __instance.RaceProps;
        if (race.IsMechanoid)
        {
            if (LostEffects.WeaponWith(dinfo, LostEffect.MechanoidDamage) != null) dinfo.SetAmount(dinfo.Amount * LostEffects.MechanoidDamageFactor);
        }
        else if (race.Animal)
        {
            if (LostEffects.WeaponWith(dinfo, LostEffect.AnimalDamage) != null) dinfo.SetAmount(dinfo.Amount * LostEffects.AnimalDamageFactor);
            if (race.Insect && LostEffects.WeaponWith(dinfo, LostEffect.InsectoidDamage) != null) dinfo.SetAmount(dinfo.Amount * LostEffects.InsectoidDamageFactor);
            var bigGame = LostEffects.WeaponWith(dinfo, LostEffect.BigGameDamage);
            if (bigGame != null && __instance.BodySize >= LostEffects.BigGameSize(bigGame)) dinfo.SetAmount(dinfo.Amount * LostEffects.BigGameDamageFactor);
        }
        // Read before the hit lands, so only the first hit of a burst finds the target unhurt.
        if (LostEffects.WeaponWith(dinfo, LostEffect.OpeningShot) != null && LostEffects.Unhurt(__instance))
        {
            dinfo.SetAmount(dinfo.Amount * LostEffects.OpeningShotFactor);
            LostEffects.ShowLanded(__instance, LostEffect.OpeningShot);
        }
    }
}

/// <summary>
/// The lost tradition effects that change a shot report, in one postfix on the report's builder: the targeting tooltip, the AI's
/// target scoring and the real roll in <c>Verb_LaunchProjectile.TryCastShot</c> all read the same report, so they agree. A new
/// effect that adjusts the report (Clear sight, Mindsight) adds a call to <see cref="Adjust"/> and its own method.
/// </summary>
[HarmonyPatch(typeof(ShotReport), nameof(ShotReport.HitReportFor))]
public static class Patch_ShotReport_HitReportFor
{
    private static readonly AccessTools.StructFieldRef<ShotReport, float> coverBlockChance =
        AccessTools.StructFieldRefAccess<ShotReport, float>("coversOverallBlockChance");
    private static readonly AccessTools.StructFieldRef<ShotReport, List<CoverInfo>> covers =
        AccessTools.StructFieldRefAccess<ShotReport, List<CoverInfo>>("covers");

    private static readonly AccessTools.StructFieldRef<ShotReport, float> weatherFactor =
        AccessTools.StructFieldRefAccess<ShotReport, float>("factorFromWeather");
    private static readonly AccessTools.StructFieldRef<ShotReport, float> gasFactor =
        AccessTools.StructFieldRefAccess<ShotReport, float>("factorFromCoveringGas");
    private static readonly AccessTools.StructFieldRef<ShotReport, float> darknessOffset =
        AccessTools.StructFieldRefAccess<ShotReport, float>("offsetFromDarkness");

    public static void Postfix(Verb verb, LocalTargetInfo target, ref ShotReport __result)
    {
        if (verb == null) return;
        Adjust(verb.EquipmentSource, ref __result, verb.CasterPawn, target.Thing);
    }

    /// <summary>
    /// Applies each report-changing effect the weapon carries, and each the shooter has on their person. The weapon or the shooter
    /// may be null: a shooter without a weapon item still wears gear, and a turret has no pawn. The target is only read by effects
    /// that depend on what it is (Mindsight).
    /// </summary>
    public static void Adjust(Thing weapon, ref ShotReport report, Pawn shooter = null, Thing target = null)
    {
        if (weapon != null && LostEffects.Has(weapon, LostEffect.IgnoresCover)) IgnoreCover(ref report);
        if (shooter != null && LostEffects.Worn(shooter, LostEffect.ClearSight)) ClearSight(ref report);
        if (weapon != null && LostEffects.HasMind(target) && LostEffects.Has(weapon, LostEffect.Mindsight))
        {
            IgnoreCover(ref report);
            ClearSight(ref report);
        }
    }

    /// <summary>
    /// Clears the weather and smoke penalties, and a darkness penalty. A positive darkness offset stays so an ideoligion that
    /// loves the dark keeps its bonus.
    /// </summary>
    private static void ClearSight(ref ShotReport report)
    {
        weatherFactor(ref report) = 1f;
        gasFactor(ref report) = 1f;
        if (darknessOffset(ref report) < 0f) darknessOffset(ref report) = 0f;
    }

    /// <summary>
    /// Clears the cover the report counted. This removes the miss into cover only: a projectile can still strike a wall or sandbag
    /// standing in its path.
    /// </summary>
    private static void IgnoreCover(ref ShotReport report)
    {
        coverBlockChance(ref report) = 0f;
        covers(ref report)?.Clear();
    }
}

/// <summary>
/// Shots never hit allies, bullets: <c>Projectile.CanHit</c> gates the free intercept, the intended target and the landing cell,
/// so a shot from a weapon with the effect cannot touch a pawn whose faction is not hostile to the launcher's, stray or aimed.
/// </summary>
[HarmonyPatch(typeof(Projectile), "CanHit")]
public static class Patch_Projectile_CanHit_NoFriendlyFire
{
    private static readonly AccessTools.FieldRef<Projectile, Thing> weapon = AccessTools.FieldRefAccess<Projectile, Thing>("equipment");

    public static void Postfix(Projectile __instance, Thing thing, ref bool __result)
    {
        if (!__result || !(thing is Pawn pawn) || pawn.Faction == null) return;
        var gun = weapon(__instance);
        if (gun == null || !LostEffects.Has(gun, LostEffect.NoFriendlyFire)) return;
        if (LostEffects.Spares(__instance.Launcher?.Faction, pawn)) __result = false;
    }
}

/// <summary>
/// Shots never hit allies, blasts: an explosion keeps only its instigator and weapon def and never asks CanHit, so the damage
/// itself is absorbed. Walls, gear and turrets are not pawns and still take it.
/// </summary>
[HarmonyPatch(typeof(Pawn), "PreApplyDamage")]
public static class Patch_Pawn_PreApplyDamage_NoFriendlyFire
{
    public static bool Prefix(Pawn __instance, DamageInfo dinfo, out bool absorbed)
    {
        absorbed = false;
        if (__instance.Faction == null || dinfo.Def == null || !(dinfo.Def.isRanged || dinfo.Def.isExplosive)) return true;
        if (LostEffects.WeaponWith(dinfo, LostEffect.NoFriendlyFire) == null) return true;
        if (!LostEffects.Spares(((Pawn)dinfo.Instigator).Faction, __instance)) return true;
        absorbed = true;
        return false;
    }
}

/// <summary>
/// Deflects shots: a ranged hit on a wearer with the effect has a chance to do nothing, absorbed like a shield belt's. One roll per
/// hit and no state, so several deflecting pieces on one pawn give one chance. Melee, explosions and damage that ignores armour
/// are left alone.
/// </summary>
[HarmonyPatch(typeof(Pawn), "PreApplyDamage")]
public static class Patch_Pawn_PreApplyDamage_DeflectsShots
{
    public static bool Prefix(Pawn __instance, DamageInfo dinfo, ref bool absorbed)
    {
        var def = dinfo.Def;
        if (def == null || !def.isRanged || def.armorCategory == null) return true;
        if (!LostEffects.Worn(__instance, LostEffect.DeflectsShots) || Rand.Value >= LostEffects.DeflectChance) return true;
        absorbed = true;
        LostEffects.ShowLanded(__instance, LostEffect.DeflectsShots);
        return false;
    }
}

/// <summary>Stagger: a hit that wounds the target, from the wielder's own weapon with the effect, staggers it.</summary>
[HarmonyPatch(typeof(Pawn), nameof(Pawn.PostApplyDamage))]
public static class Patch_Pawn_PostApplyDamage_Stagger
{
    public static void Postfix(Pawn __instance, DamageInfo dinfo, float totalDamageDealt)
    {
        if (totalDamageDealt <= 0f || __instance.Dead || !__instance.Spawned || __instance.stances?.stagger == null) return;
        if (LostEffects.WeaponWith(dinfo, LostEffect.Stagger) != null && __instance.stances.stagger.StaggerFor(LostEffects.StaggerTicksFor(__instance)))
            LostEffects.ShowLanded(__instance, LostEffect.Stagger);
    }
}

/// <summary>Psychic panic: a wounding hit from the wielder's own weapon with the effect may send the target fleeing.</summary>
[HarmonyPatch(typeof(Pawn), nameof(Pawn.PostApplyDamage))]
public static class Patch_Pawn_PostApplyDamage_PsychicPanic
{
    public static void Postfix(Pawn __instance, DamageInfo dinfo, float totalDamageDealt)
    {
        if (totalDamageDealt <= 0f || __instance.Dead) return;
        var weapon = LostEffects.WeaponWith(dinfo, LostEffect.PsychicPanic);
        if (weapon != null) LostEffects.TryPanic(__instance, LostEffects.PanicChance(weapon));
    }
}

/// <summary>Marked: a wounding hit from the wielder's own fed weapon with the effect marks the target. A hungry weapon marks nothing.</summary>
[HarmonyPatch(typeof(Pawn), nameof(Pawn.PostApplyDamage))]
public static class Patch_Pawn_PostApplyDamage_Marked
{
    public static void Postfix(Pawn __instance, DamageInfo dinfo, float totalDamageDealt)
    {
        if (totalDamageDealt <= 0f || __instance.Dead) return;
        var weapon = LostEffects.WeaponWith(dinfo, LostEffect.Marked);
        if (weapon != null && LostHunger.Fed(weapon, LostEffect.Marked)) LostEffects.Mark(__instance);
    }
}

/// <summary>Agony: a wounding hit from the wielder's own weapon with the effect adds a stack of psychic pain to the target.</summary>
[HarmonyPatch(typeof(Pawn), nameof(Pawn.PostApplyDamage))]
public static class Patch_Pawn_PostApplyDamage_Agony
{
    public static void Postfix(Pawn __instance, DamageInfo dinfo, float totalDamageDealt)
    {
        if (totalDamageDealt <= 0f || __instance.Dead) return;
        if (LostEffects.WeaponWith(dinfo, LostEffect.Agony) != null) LostEffects.Agonise(__instance);
    }
}

/// <summary>
/// EMP on hit: a wounding hit from the wielder's own weapon with the effect adds a separate EMP hit on the same target. It has the
/// attacker as instigator and no weapon, so WeaponWith never matches it and it cannot trigger this or any other hit effect.
/// </summary>
[HarmonyPatch(typeof(Pawn), nameof(Pawn.PostApplyDamage))]
public static class Patch_Pawn_PostApplyDamage_EmpOnHit
{
    public static void Postfix(Pawn __instance, DamageInfo dinfo, float totalDamageDealt)
    {
        if (totalDamageDealt <= 0f || __instance.Dead || !__instance.Spawned) return;
        LostEffects.EmpOnHit(__instance, dinfo);
    }
}

/// <summary>EMP on hit for turrets: they are buildings, so the pawn hook never sees them. Their CompStunnable takes the EMP hit the same way.</summary>
[HarmonyPatch(typeof(Building), nameof(Building.PostApplyDamage))]
public static class Patch_Building_PostApplyDamage_EmpOnHit
{
    public static void Postfix(Building __instance, DamageInfo dinfo, float totalDamageDealt)
    {
        if (totalDamageDealt <= 0f || __instance.Destroyed || !__instance.Spawned || !(__instance is Building_Turret)) return;
        LostEffects.EmpOnHit(__instance, dinfo);
    }
}

/// <summary>
/// Bleed: a wound made by the wielder's own weapon with the effect is marked as it is added, and bleeds more for as long as
/// it bleeds. The mark is a comp every injury def carries, so it is saved with the wound.
/// </summary>
[HarmonyPatch(typeof(Pawn_HealthTracker), nameof(Pawn_HealthTracker.AddHediff), new[] { typeof(Hediff), typeof(BodyPartRecord), typeof(DamageInfo?), typeof(DamageWorker.DamageResult) })]
public static class Patch_Pawn_HealthTracker_AddHediff_Bleed
{
    public static void Prefix(Hediff hediff, DamageInfo? dinfo)
    {
        if (!dinfo.HasValue || !(hediff is Hediff_Injury injury)) return;
        var weapon = LostEffects.WieldedWeapon(dinfo.Value);
        if (weapon == null) return;
        var mark = injury.TryGetComp<HediffComp_LostBleed>();
        if (mark == null) return;
        if (LostEffects.Has(weapon, LostEffect.Bleed)) mark.boosted = true;
        if (LostEffects.Has(weapon, LostEffect.WoundPain)) mark.painful = true;
    }
}

[HarmonyPatch(typeof(Hediff_Injury), nameof(Hediff_Injury.BleedRate), MethodType.Getter)]
public static class Patch_Hediff_Injury_BleedRate
{
    public static void Postfix(Hediff_Injury __instance, ref float __result)
    {
        if (__result <= 0f) return;
        var mark = __instance.TryGetComp<HediffComp_LostBleed>();
        if (mark != null && mark.boosted) __result *= LostEffects.BleedFactor;
    }
}

/// <summary>
/// Wounds hurt more: the pain of a wound marked by <see cref="LostEffect.WoundPain"/>. HediffSet caches total pain and dirties
/// the cache when a hediff is added, after the mark is set in the AddHediff prefix, so no cache call is needed here.
/// </summary>
[HarmonyPatch(typeof(Hediff_Injury), nameof(Hediff_Injury.PainOffset), MethodType.Getter)]
public static class Patch_Hediff_Injury_PainOffset
{
    public static void Postfix(Hediff_Injury __instance, ref float __result)
    {
        if (__result <= 0f) return;
        var mark = __instance.TryGetComp<HediffComp_LostBleed>();
        if (mark != null && mark.painful) __result *= LostEffects.WoundPainFactor;
    }
}

public class HediffCompProperties_LostBleed : HediffCompProperties
{
    public HediffCompProperties_LostBleed() { compClass = typeof(HediffComp_LostBleed); }
}

/// <summary>
/// Marks a wound made by a weapon with <see cref="LostEffect.Bleed"/> or <see cref="LostEffect.WoundPain"/>. Added to every injury def at startup.</summary>
public class HediffComp_LostBleed : HediffComp
{
    public bool boosted;
    public bool painful;

    public override void CompExposeData()
    {
        Scribe_Values.Look(ref boosted, "makersMarkLostBleed", false);
        Scribe_Values.Look(ref painful, "makersMarkLostPain", false);
    }

    /// <summary>
    /// The game folds a new untended wound into an existing one of the same kind and part, then throws the new one away. The
    /// survivor takes both marks, so the effect is not lost with the discarded wound.
    /// </summary>
    public override void CompPostMerged(Hediff other)
    {
        var mark = other.TryGetComp<HediffComp_LostBleed>();
        if (mark == null) return;
        boosted |= mark.boosted;
        painful |= mark.painful;
    }
}

/// <summary>
/// Tends a patient who is not in a bed as if they were in a good one, for a doctor with <see cref="LostEffect.FieldMedic"/>. A stat
/// part on MedicalTendQuality would not do, since it cannot see the patient. The game works the quality out in this one method, for
/// every real tend; the debug tables pass no patient, which is skipped.
/// </summary>
[HarmonyPatch(typeof(TendUtility), nameof(TendUtility.CalculateBaseTendQuality), typeof(Pawn), typeof(Pawn), typeof(float), typeof(float))]
public static class Patch_TendUtility_CalculateBaseTendQuality_FieldMedic
{
    public static void Postfix(Pawn doctor, Pawn patient, float medicineQualityMax, ref float __result)
    {
        if (patient == null || patient.CurrentBed() != null || !LostEffects.OnPawn(doctor, LostEffect.FieldMedic)) return;
        __result = Math.Min(__result + LostEffects.FieldMedicBonus, medicineQualityMax);
    }
}

/// <summary>
/// Merciful: the game rolls death-on-downed inline in <c>Pawn_HealthTracker.CheckForStateChange</c>, taking the chance from the
/// public field <c>overrideDeathOnDownedChance</c> first (-1 when unset). While a hit from the wielder's own weapon with the
/// effect is handled the field is 0, and the finalizer always puts it back, because the field is saved with the pawn.
/// </summary>
[HarmonyPatch(typeof(Pawn_HealthTracker), nameof(Pawn_HealthTracker.CheckForStateChange))]
public static class Patch_Pawn_HealthTracker_CheckForStateChange_Merciful
{
    private static readonly AccessTools.FieldRef<Pawn_HealthTracker, Pawn> pawnOf = AccessTools.FieldRefAccess<Pawn_HealthTracker, Pawn>("pawn");

    public struct State
    {
        public bool applied, wasDowned;
        public float old;
    }

    public static void Prefix(Pawn_HealthTracker __instance, DamageInfo? dinfo, out State __state)
    {
        __state = default;
        if (!dinfo.HasValue || LostEffects.WeaponWith(dinfo.Value, LostEffect.Merciful) == null) return;
        __state.applied = true;
        __state.wasDowned = __instance.Downed;
        __state.old = __instance.overrideDeathOnDownedChance;
        __instance.overrideDeathOnDownedChance = 0f;
    }

    public static void Finalizer(Pawn_HealthTracker __instance, State __state)
    {
        if (!__state.applied) return;
        __instance.overrideDeathOnDownedChance = __state.old;
        // The pawn went down on this hit and is still alive: the roll it was spared.
        var pawn = pawnOf(__instance);
        if (!__state.wasDowned && __instance.Downed && !pawn.Dead) LostEffects.ShowLanded(pawn, LostEffect.Merciful);
    }
}
