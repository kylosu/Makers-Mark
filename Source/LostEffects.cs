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
    /// <summary>The pawn dodges melee attacks like a fighter with more Melee levels, from the weapon it wields or apparel it wears.</summary>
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
    /// <summary>A hit from the weapon deals a second, separate hit of EMP damage, which stuns machines.</summary>
    EmpOnHit,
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
    /// <summary>A wild animal the wielder hurts never turns manhunter in revenge: the wielder's hunting stealth is total.</summary>
    NoRevenge,
    /// <summary>The wearer shoots with no accuracy penalty from weather or smoke, and none from darkness.</summary>
    ClearSight,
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

    /// <summary>The stun <see cref="EmpDamage"/> gives, for the info card.</summary>
    public const int EmpStunTicks = 120;

    /// <summary>The bleed rate of a wound made by a weapon with <see cref="LostEffect.Bleed"/>: 50% more.</summary>
    public const float BleedFactor = 1.5f;

    /// <summary>Weapon damage to an animal with <see cref="LostEffect.AnimalDamage"/>: 25% more.</summary>
    public const float AnimalDamageFactor = 1.25f;

    /// <summary>The share of the damage a hit with <see cref="LostEffect.Lifedrain"/> heals the wielder for: 20%. A starting value.</summary>
    public const float LifedrainShare = 0.2f;

    /// <summary>The most psychic pain a target can carry from hits with <see cref="LostEffect.Agony"/>: +30%. A starting value.</summary>
    public const float AgonyPainCap = 0.3f;

    /// <summary>How much faster the wearer's wounds heal with <see cref="LostEffect.Regrowth"/>: three times as fast, so +200%. A starting value.</summary>
    public const float RegrowthHealFactor = 3f;

    /// <summary>
    /// The raw points <see cref="LostEffect.MeleeDodge"/> adds to the MeleeDodgeChance stat before its curve: 6, about six Melee
    /// levels (the stat gains 1 raw point a level). The curve makes that about +12 points of dodge for a mid-skill fighter and +3
    /// for a master near its cap.
    /// </summary>
    public const float MeleeDodgeBonus = 6f;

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
        void Add(Thing thing)
        {
            if (thing == null || !Has(thing, effect)) return;
            foreach (var tag in LostTags(thing))
                if (tag.Lost.lostEffect == effect && !names.Contains(tag.DisplayName)) names.Add(tag.DisplayName);
        }
        Add(pawn?.equipment?.Primary);
        var worn = pawn?.apparel?.WornApparel;
        if (worn != null) for (int i = 0; i < worn.Count; i++) Add(worn[i]);
        return string.Join(", ", names);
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
            case LostEffect.MechanoidDamage:
            case LostEffect.AnimalDamage:
            case LostEffect.Stagger:
            case LostEffect.Bleed:
                return category.IsWeapon();
            // One value for the wielder and wearer rows of the pool; the wearer row adds its apparel categories when it is built.
            case LostEffect.MeleeDodge:
                return category == GearCategory.Blade || category == GearCategory.Blunt;
            case LostEffect.ClearSight:
                return category == GearCategory.Headgear;
            case LostEffect.IgnoresCover:
                return category == GearCategory.Rifle || category == GearCategory.Pistol;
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
            case LostEffect.PsychicDaze:
                return category.IsWeapon();
            case LostEffect.PsychicPanic:
                return category == GearCategory.Rifle || category == GearCategory.Blade;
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
    public static string Value(LostEffect effect)
    {
        float share;
        switch (effect)
        {
            case LostEffect.SlowerWear: share = 1f - WearFactor; break;
            case LostEffect.SelfRepair: share = RepairPerHour; break;
            case LostEffect.MechanoidDamage: share = MechanoidDamageFactor - 1f; break;
            case LostEffect.MoreCarry: share = CarryFactor - 1f; break;
            case LostEffect.Bleed: share = BleedFactor - 1f; break;
            case LostEffect.AnimalDamage: share = AnimalDamageFactor - 1f; break;
            case LostEffect.MeleeDodge:
                return ("MakersMark_LostEffect_" + effect + "_Value").Translate(MeleeDodgeBonus.ToString("0")).Resolve();
            case LostEffect.Lifedrain: share = LifedrainShare; break;
            case LostEffect.Agony: share = AgonyPainCap; break;
            case LostEffect.Regrowth: share = RegrowthHealFactor - 1f; break;
            case LostEffect.PsychicDaze:
            case LostEffect.PsychicPanic:
            case LostEffect.PsychicAttunement:
            case LostEffect.CalmMind:
            case LostEffect.PsychicWard:
            case LostEffect.SootheAura:
                // Archotech effects: no numbers on the card until their behaviour is built, so the value is a fixed line.
                return ("MakersMark_LostEffect_" + effect + "_Value").Translate().Resolve();
            case LostEffect.NoFriendlyFire:
            case LostEffect.Merciful:
            case LostEffect.NoRevenge:
                return ("MakersMark_LostEffect_" + effect + "_Value").Translate().Resolve();
            case LostEffect.EmpOnHit:
                return ("MakersMark_LostEffect_" + effect + "_Value").Translate(EmpStunTicks.TicksToSeconds().ToString("0.#")).Resolve();
            case LostEffect.Stagger:
                return ("MakersMark_LostEffect_" + effect + "_Value").Translate(StaggerTicks.TicksToSeconds().ToString("0.#")).Resolve();
            case LostEffect.ClearSight:
            case LostEffect.IgnoresCover:
                return ("MakersMark_LostEffect_" + effect + "_Value").Translate().Resolve();
            default: return "";
        }
        return ("MakersMark_LostEffect_" + effect + "_Value").Translate(Math.Round(share * 100f).ToString("0")).Resolve();
    }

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

    /// <summary>Ticks before the same effect shows another mote over the same pawn: 3 seconds at normal speed.</summary>
    public const int LandedCooldownTicks = 180;

    /// <summary>
    /// Shows the effect's text mote over the pawn it landed on, so the player sees what the tradition did. Does nothing for a
    /// pawn that is not spawned, is in fog or is on a map the player isn't viewing, and shows one mote per pawn and effect
    /// within <see cref="LandedCooldownTicks"/>; a mote that was not thrown does not start the cooldown.
    /// </summary>
    public static void ShowLanded(Pawn target, LostEffect effect)
    {
        if (target == null || !target.Spawned) return;
        var map = target.Map;
        if (!target.Position.ShouldSpawnMotesAt(map) || target.Position.Fogged(map)) return;
        var sweep = Current.Game?.GetComponent<LostEffectsSweep>();
        if (sweep != null && !sweep.TryStartLanded(target, effect)) return;
        MoteMaker.ThrowText(target.DrawPos, map, ("MakersMark_LostEffect_" + effect + "_Mote").Translate().Resolve(), UnityEngine.Color.white);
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

    // When each pawn last showed each effect's mote. Not saved: a loaded game starts empty, which only allows one extra mote.
    private readonly Dictionary<(int pawn, LostEffect effect), int> lastLanded = new Dictionary<(int, LostEffect), int>();

    /// <summary>True, and starts the cooldown, when the pawn has not shown this effect's mote in the last cooldown.</summary>
    public bool TryStartLanded(Pawn pawn, LostEffect effect)
    {
        int now = Find.TickManager.TicksGame;
        var key = (pawn.thingIDNumber, effect);
        if (lastLanded.TryGetValue(key, out int last) && now - last < LostEffects.LandedCooldownTicks) return false;
        lastLanded[key] = now;
        return true;
    }

    public override void GameComponentTick()
    {
        if (Find.TickManager.TicksGame % Interval != 0) return;
        Sweep(Interval);
        Wear(Interval);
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
            yield return new StatDrawEntry(StatCategoryDefOf.Basics, LostEffects.Label(effect), LostEffects.Value(effect), description, order--);
        }
    }
}

/// <summary>
/// Puts the effects comp on every item that can take a tag, the bleed mark on every injury def, and the carrying and deterioration
/// parts on their stats, at startup.
/// </summary>
[StaticConstructorOnStartup]
public static class LostEffectComps
{
    static LostEffectComps()
    {
        var carry = StatDefOf.CarryingCapacity;
        carry.parts ??= new List<StatPart>();
        if (!carry.parts.Any(p => p is StatPart_LostCarry)) carry.parts.Add(new StatPart_LostCarry { parentStat = carry });
        var dodge = StatDefOf.MeleeDodgeChance;
        dodge.parts ??= new List<StatPart>();
        if (!dodge.parts.Any(p => p is StatPart_LostMeleeDodge)) dodge.parts.Add(new StatPart_LostMeleeDodge { parentStat = dodge });
        var stealth = StatDefOf.HuntingStealth;
        stealth.parts ??= new List<StatPart>();
        if (!stealth.parts.Any(p => p is StatPart_LostStealth)) stealth.parts.Add(new StatPart_LostStealth { parentStat = stealth });
        var deterioration = StatDefOf.DeteriorationRate;
        deterioration.parts ??= new List<StatPart>();
        if (!deterioration.parts.Any(p => p is StatPart_LostDeterioration)) deterioration.parts.Add(new StatPart_LostDeterioration { parentStat = deterioration });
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
/// Dodges melee like a fighter <see cref="LostEffects.MeleeDodgeBonus"/> Melee levels better, for a pawn with
/// <see cref="LostEffect.MeleeDodge"/>. The stat's raw value is changed before its curve, so a skilled fighter gains less than a
/// middling one. Vanilla already denies dodging to a pawn aiming a ranged weapon, downed or surprised; this does not touch that.
/// </summary>
public class StatPart_LostMeleeDodge : StatPart
{
    public override void TransformValue(StatRequest req, ref float val)
    {
        if (req.HasThing && LostEffects.OnPawn(req.Thing as Pawn, LostEffect.MeleeDodge)) val += LostEffects.MeleeDodgeBonus;
    }

    public override string ExplanationPart(StatRequest req)
    {
        if (!req.HasThing || !(req.Thing is Pawn pawn) || !LostEffects.OnPawn(pawn, LostEffect.MeleeDodge)) return null;
        return "MakersMark_LostEffect_MeleeDodgePart".Translate(LostEffects.MeleeDodgeBonus.ToString("0"), LostEffects.SourcesOnPawn(pawn, LostEffect.MeleeDodge)).Resolve();
    }
}

/// <summary>
/// Total hunting stealth for a pawn with <see cref="LostEffect.NoRevenge"/>. The game multiplies a hurt wild animal's chance of
/// turning manhunter by one minus its attacker's HuntingStealth, so at 1 the chance is zero. Added to the stat at startup by
/// <see cref="LostEffectComps"/>.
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

/// <summary>
/// Hunted animals stay calm: the hunting stealth stat tops out at 90% (its post-process curve maps 100% to 90%), so the stat alone
/// leaves a revenge chance. This zeroes the chance for an instigator with the effect.
/// </summary>
[HarmonyPatch(typeof(PawnUtility), nameof(PawnUtility.GetManhunterOnDamageChance), new[] { typeof(Pawn), typeof(Thing), typeof(float) })]
public static class Patch_PawnUtility_GetManhunterOnDamageChance_NoRevenge
{
    public static void Postfix(Thing instigator, ref float __result)
    {
        if (instigator is Pawn pawn && LostEffects.OnPawn(pawn, LostEffect.NoRevenge)) __result = 0f;
    }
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
        var race = __instance.RaceProps;
        if (race.IsMechanoid)
        {
            if (LostEffects.WeaponWith(dinfo, LostEffect.MechanoidDamage) != null) dinfo.SetAmount(dinfo.Amount * LostEffects.MechanoidDamageFactor);
        }
        else if (race.Animal)
        {
            if (LostEffects.WeaponWith(dinfo, LostEffect.AnimalDamage) != null) dinfo.SetAmount(dinfo.Amount * LostEffects.AnimalDamageFactor);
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

    public static void Postfix(Verb verb, ref ShotReport __result)
    {
        if (verb == null) return;
        Adjust(verb.EquipmentSource, ref __result, verb.CasterPawn);
    }

    /// <summary>
    /// Applies each report-changing effect the weapon carries, and each the shooter has on their person. The weapon or the shooter
    /// may be null: a shooter without a weapon item still wears gear, and a turret has no pawn.
    /// </summary>
    public static void Adjust(Thing weapon, ref ShotReport report, Pawn shooter = null)
    {
        if (weapon != null && LostEffects.Has(weapon, LostEffect.IgnoresCover)) IgnoreCover(ref report);
        if (shooter != null && LostEffects.Worn(shooter, LostEffect.ClearSight)) ClearSight(ref report);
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

/// <summary>Stagger: a hit that wounds the target, from the wielder's own weapon with the effect, staggers it.</summary>
[HarmonyPatch(typeof(Pawn), nameof(Pawn.PostApplyDamage))]
public static class Patch_Pawn_PostApplyDamage_Stagger
{
    public static void Postfix(Pawn __instance, DamageInfo dinfo, float totalDamageDealt)
    {
        if (totalDamageDealt <= 0f || __instance.Dead || !__instance.Spawned || __instance.stances?.stagger == null) return;
        if (LostEffects.WeaponWith(dinfo, LostEffect.Stagger) != null) __instance.stances.stagger.StaggerFor(LostEffects.StaggerTicksFor(__instance));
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
        if (LostEffects.WeaponWith(dinfo, LostEffect.EmpOnHit) == null) return;
        __instance.TakeDamage(new DamageInfo(DamageDefOf.EMP, LostEffects.EmpDamage, 0f, -1f, dinfo.Instigator));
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
        if (LostEffects.WeaponWith(dinfo.Value, LostEffect.Bleed) == null) return;
        var mark = injury.TryGetComp<HediffComp_LostBleed>();
        if (mark != null) mark.boosted = true;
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

public class HediffCompProperties_LostBleed : HediffCompProperties
{
    public HediffCompProperties_LostBleed() { compClass = typeof(HediffComp_LostBleed); }
}

/// <summary>Marks a wound made by a weapon with <see cref="LostEffect.Bleed"/>. Added to every injury def at startup.</summary>
public class HediffComp_LostBleed : HediffComp
{
    public bool boosted;

    public override void CompExposeData() => Scribe_Values.Look(ref boosted, "makersMarkLostBleed", false);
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
