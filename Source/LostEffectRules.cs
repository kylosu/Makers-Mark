using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace MakersMark;

/// <summary>A wounding hit from the wielder's own weapon, as a hit effect's <see cref="LostEffectRules.OnHit"/> receives it.</summary>
public readonly struct LandedHit
{
    /// <summary>What was hit: a pawn, or a turret for a row with <see cref="LostEffectRules.AlsoTurrets"/>.</summary>
    public readonly Thing Target;

    /// <summary>The wielder's weapon that carries the effect.</summary>
    public readonly Thing Weapon;

    public readonly DamageInfo Info;

    /// <summary>The damage the hit dealt, above zero.</summary>
    public readonly float Damage;

    public LandedHit(Thing target, Thing weapon, DamageInfo info, float damage)
    {
        Target = target;
        Weapon = weapon;
        Info = info;
        Damage = damage;
    }

    /// <summary>The target as a pawn, or null for a turret.</summary>
    public Pawn Pawn => Target as Pawn;

    public Pawn Wielder => Info.Instigator as Pawn;
}

/// <summary>
/// What one <see cref="LostEffect"/> is: the gear it fits, its toll, its info card line and, for a hit effect, what it does when a
/// hit lands. Add an effect as an enum value, one row in <see cref="LostEffectsTable.All"/> and its English keys; the load check
/// (<see cref="LostEffectsTable.Problems"/>) names anything missing.
/// </summary>
public sealed class LostEffectRules
{
    private static readonly NamedArgument[] NoArgs = new NamedArgument[0];

    public LostEffect Effect;

    /// <summary>
    /// The gear categories the effect does something on during the gear's normal use (docs/lost-traditions.md). A def that puts
    /// the effect on any other category is a config error.
    /// </summary>
    public GearCategory[] Categories = new GearCategory[0];

    /// <summary>The toll that comes with the effect: Void effects only.</summary>
    public LostToll Toll = LostToll.None;

    /// <summary>True when the effect shows a short text over the pawn it lands on, so it must have a <c>_Mote</c> key.</summary>
    public bool Mote;

    /// <summary>
    /// The values for the effect's <c>_Value</c> line on the info card, given the item when there is one. Read when the card is
    /// drawn, never at startup, because many read defs or settings that load later.
    /// </summary>
    public Func<Thing, NamedArgument[]> ValueArgs = _ => NoArgs;

    /// <summary>
    /// What a hit effect does when a wounding hit from the wielder's own weapon with the effect lands; null for every other effect.
    /// <see cref="LostHits"/> runs it, after its own checks and the row's target conditions.
    /// </summary>
    public Action<LandedHit> OnHit;

    /// <summary>A hit effect that also acts on the hit that kills its target. Lifedrain heals the wielder on a killing blow.</summary>
    public bool AlsoKillingBlow;

    /// <summary>A hit effect that needs its target spawned on a map.</summary>
    public bool NeedsSpawned;

    /// <summary>A hit effect that also acts on a hit to a turret, which the pawn damage hook never sees.</summary>
    public bool AlsoTurrets;

    public bool Fits(GearCategory category) => Array.IndexOf(Categories, category) >= 0;

    /// <summary>The effect's size as the info card shows it, such as "-30% damage taken".</summary>
    public string Value(Thing item = null)
    {
        var key = LostEffectsTable.Key(Effect, "Value");
        var args = ValueArgs(item);
        return (args.Length == 0 ? key.Translate() : key.Translate(args)).Resolve();
    }
}

/// <summary>The one row per <see cref="LostEffect"/>, and the check that every effect has its row and English text.</summary>
public static class LostEffectsTable
{
    private static readonly GearCategory[] Weapons = { GearCategory.Blade, GearCategory.Blunt, GearCategory.Bow, GearCategory.Pistol, GearCategory.Rifle, GearCategory.Shotgun, GearCategory.Heavy };
    private static readonly GearCategory[] Apparel = { GearCategory.Armour, GearCategory.Clothing, GearCategory.Headgear, GearCategory.Utility };

    private static GearCategory[] Only(params GearCategory[] categories) => categories;

    /// <summary>A share as a whole percent, such as 0.25 as "25".</summary>
    private static NamedArgument Percent(float share) => Math.Round(share * 100f).ToString("0");

    private static NamedArgument Seconds(int ticks) => ticks.TicksToSeconds().ToString("0.#");

    private static Func<Thing, NamedArgument[]> Share(Func<float> share) => _ => new[] { Percent(share()) };

    // Every lambda here reads its numbers when it runs: the table is built while defs still load, before DefOfs are bound.
    public static readonly IReadOnlyList<LostEffectRules> All = new[]
    {
        // Ancient apparel.
        new LostEffectRules { Effect = LostEffect.SlowerWear, Categories = Apparel, ValueArgs = Share(() => 1f - LostEffects.WearFactor) },
        new LostEffectRules { Effect = LostEffect.SelfRepair, Categories = Apparel, ValueArgs = Share(() => LostEffects.RepairPerHour) },
        new LostEffectRules { Effect = LostEffect.MoreCarry, Categories = Apparel, ValueArgs = Share(() => LostEffects.CarryFactor - 1f) },
        new LostEffectRules { Effect = LostEffect.FasterHealing, Categories = Only(GearCategory.Clothing),
            ValueArgs = _ => new[] { Percent(LostEffects.HealingFactor - 1f), Percent(LostEffects.ImmunityFactor - 1f) } },
        new LostEffectRules { Effect = LostEffect.BetterTrade, Categories = Only(GearCategory.Headgear, GearCategory.Clothing), ValueArgs = Share(() => LostEffects.TradeFactor - 1f) },
        new LostEffectRules { Effect = LostEffect.FieldMedic, Categories = Only(GearCategory.Utility), ValueArgs = Share(() => LostEffects.FieldMedicBonus) },
        new LostEffectRules { Effect = LostEffect.ClearSight, Categories = Only(GearCategory.Headgear) },
        new LostEffectRules { Effect = LostEffect.Fireproof, Categories = Only(GearCategory.Armour) },
        new LostEffectRules { Effect = LostEffect.GasImmunity, Categories = Only(GearCategory.Headgear) },
        new LostEffectRules { Effect = LostEffect.DeflectsShots, Categories = Only(GearCategory.Armour), Mote = true, ValueArgs = Share(() => LostEffects.DeflectChance) },

        // Ancient weapons.
        new LostEffectRules { Effect = LostEffect.MechanoidDamage, Categories = Weapons, ValueArgs = Share(() => LostEffects.MechanoidDamageFactor - 1f) },
        new LostEffectRules { Effect = LostEffect.AnimalDamage, Categories = Weapons, ValueArgs = Share(() => LostEffects.AnimalDamageFactor - 1f) },
        new LostEffectRules { Effect = LostEffect.Bleed, Categories = Weapons, ValueArgs = Share(() => LostEffects.BleedFactor - 1f) },
        new LostEffectRules
        {
            Effect = LostEffect.Stagger, Categories = Weapons, Mote = true, NeedsSpawned = true,
            ValueArgs = _ => new[] { Seconds(LostEffects.StaggerTicks) },
            OnHit = hit =>
            {
                var target = hit.Pawn;
                if (target.stances?.stagger != null && target.stances.stagger.StaggerFor(LostEffects.StaggerTicksFor(target)))
                    LostEffects.ShowLanded(target, LostEffect.Stagger);
            },
        },
        // Wielder melee dodge. A wearer variant on Armour and Utility is agreed in docs/lost-traditions.md but not built; it would
        // add those categories here.
        new LostEffectRules { Effect = LostEffect.MeleeDodge, Categories = Only(GearCategory.Blade, GearCategory.Blunt), ValueArgs = Share(() => LostEffects.MeleeDodgeBonus) },
        new LostEffectRules { Effect = LostEffect.InsectoidDamage, Categories = Only(GearCategory.Blade, GearCategory.Blunt, GearCategory.Shotgun, GearCategory.Heavy), ValueArgs = Share(() => LostEffects.InsectoidDamageFactor - 1f) },
        new LostEffectRules { Effect = LostEffect.BigGameDamage, Categories = Only(GearCategory.Rifle), ValueArgs = Share(() => LostEffects.BigGameDamageFactor - 1f) },
        new LostEffectRules { Effect = LostEffect.OpeningShot, Categories = Only(GearCategory.Bow, GearCategory.Rifle), Mote = true, ValueArgs = Share(() => LostEffects.OpeningShotFactor - 1f) },
        new LostEffectRules { Effect = LostEffect.IgnoresCover, Categories = Only(GearCategory.Rifle, GearCategory.Pistol) },
        new LostEffectRules { Effect = LostEffect.WoundPain, Categories = Only(GearCategory.Pistol, GearCategory.Bow), ValueArgs = Share(() => LostEffects.WoundPainFactor - 1f) },
        new LostEffectRules { Effect = LostEffect.NoRevenge, Categories = Only(GearCategory.Bow) },
        new LostEffectRules
        {
            // EMP's extra hit has no weapon, so it never sets off this or any other hit effect.
            Effect = LostEffect.EmpOnHit, Categories = Only(GearCategory.Rifle, GearCategory.Heavy, GearCategory.Blunt), NeedsSpawned = true, AlsoTurrets = true,
            ValueArgs = _ => new[] { Seconds(LostEffects.EmpStunTicks) },
            OnHit = hit => hit.Target.TakeDamage(new DamageInfo(DamageDefOf.EMP, LostEffects.EmpDamage, 0f, -1f, hit.Info.Instigator)),
        },
        new LostEffectRules { Effect = LostEffect.Merciful, Categories = Only(GearCategory.Blunt), Mote = true },
        new LostEffectRules { Effect = LostEffect.NoFriendlyFire, Categories = Only(GearCategory.Heavy, GearCategory.Shotgun, GearCategory.Rifle) },

        // Void.
        new LostEffectRules
        {
            Effect = LostEffect.Lifedrain, Categories = Only(GearCategory.Blade, GearCategory.Blunt), Toll = LostToll.OtherworldlyHunger, AlsoKillingBlow = true,
            ValueArgs = Share(() => LostEffects.LifedrainShare),
            OnHit = hit => LostHunger.Heal(hit.Wielder, hit.Damage * LostHunger.Share),
        },
        new LostEffectRules
        {
            Effect = LostEffect.Agony, Categories = Only(GearCategory.Pistol, GearCategory.Rifle), Toll = LostToll.Unease, Mote = true,
            ValueArgs = Share(() => LostEffects.AgonyPainCap),
            OnHit = hit => LostEffects.Agonise(hit.Pawn),
        },
        new LostEffectRules { Effect = LostEffect.Regrowth, Categories = Only(GearCategory.Armour, GearCategory.Clothing), Toll = LostToll.Pull, ValueArgs = Share(() => LostEffects.RegrowthHealFactor - 1f) },
        new LostEffectRules { Effect = LostEffect.Unblinking, Categories = Only(GearCategory.Headgear), Toll = LostToll.Unease, ValueArgs = _ => new NamedArgument[] { LostEffects.UnblinkingRadius.ToString("0") } },
        new LostEffectRules
        {
            Effect = LostEffect.Marked, Categories = Only(GearCategory.Shotgun, GearCategory.Bow), Toll = LostToll.OtherworldlyHunger, Mote = true,
            ValueArgs = _ => new[] { Percent(LostEffects.MarkedFactor - 1f), Seconds(LostEffects.MarkedTicks) },
            OnHit = hit => LostEffects.Mark(hit.Pawn),
        },
        new LostEffectRules { Effect = LostEffect.Shroud, Categories = Only(GearCategory.Utility), Toll = LostToll.Pull },

        // Archotech.
        new LostEffectRules
        {
            Effect = LostEffect.PsychicDaze, Categories = Weapons, Mote = true,
            ValueArgs = Share(() => LostDaze.Settings?.chance ?? 0f),
            OnHit = hit => { if (Rand.Value < LostDaze.ChanceFor(hit.Pawn)) LostDaze.Daze(hit.Pawn); },
        },
        new LostEffectRules
        {
            Effect = LostEffect.PsychicPanic, Categories = Only(GearCategory.Rifle, GearCategory.Blade, GearCategory.Pistol), Mote = true,
            ValueArgs = item => new[] { Percent(LostEffects.PanicChance(item)) },
            OnHit = hit => LostEffects.TryPanic(hit.Pawn, LostEffects.PanicChance(hit.Weapon)),
        },
        new LostEffectRules { Effect = LostEffect.PsychicAttunement, Categories = Apparel, ValueArgs = Share(() => LostPsychic.AttunementOffset) },
        new LostEffectRules { Effect = LostEffect.PsychicWard, Categories = Apparel },
        new LostEffectRules { Effect = LostEffect.CalmMind, Categories = Only(GearCategory.Headgear) },
        new LostEffectRules { Effect = LostEffect.SootheAura, Categories = Only(GearCategory.Headgear, GearCategory.Armour, GearCategory.Utility) },
        new LostEffectRules { Effect = LostEffect.Mindsight, Categories = Only(GearCategory.Rifle) },
    };

    private static readonly Dictionary<LostEffect, LostEffectRules> ByEffect = All.GroupBy(r => r.Effect).ToDictionary(g => g.Key, g => g.First());

    // The row for None and for an effect missing its row: fits nothing, has no toll and does nothing. The load check names a missing row.
    private static readonly LostEffectRules Empty = new LostEffectRules { Effect = LostEffect.None };

    /// <summary>The hit effects, in table order: the order <see cref="LostHits"/> runs them on one hit.</summary>
    public static readonly LostEffectRules[] HitEffects = All.Where(r => r.OnHit != null).ToArray();

    public static LostEffectRules Of(LostEffect effect) => ByEffect.TryGetValue(effect, out var rules) ? rules : Empty;

    public static string Key(LostEffect effect, string part) => "MakersMark_LostEffect_" + effect + "_" + part;

    /// <summary>
    /// What is missing from the table or the English text: an effect with no row or two rows, a row that fits no gear, and a
    /// missing <c>_Label</c>, <c>_Value</c>, <c>_Desc</c> or, for a row with a mote, <c>_Mote</c> key. English only; the other
    /// languages are the translation tooling's job. Empty when all is well.
    /// </summary>
    public static List<string> Problems()
    {
        var problems = new List<string>();
        var english = LanguageDatabase.defaultLanguage;
        foreach (LostEffect effect in Enum.GetValues(typeof(LostEffect)))
        {
            if (effect == LostEffect.None) continue;
            if ((int)effect >= 64) problems.Add($"effect {effect} is value {(int)effect}: an item's effect mask holds 64"); // not translated
            int rows = All.Count(r => r.Effect == effect);
            if (rows != 1)
            {
                problems.Add($"effect {effect} has {rows} rows in LostEffectsTable.All, not one"); // not translated
                continue;
            }
            var rules = Of(effect);
            if (rules.Categories.Length == 0) problems.Add($"effect {effect} fits no gear category"); // not translated
            var parts = rules.Mote ? new[] { "Label", "Value", "Desc", "Mote" } : new[] { "Label", "Value", "Desc" };
            foreach (var part in parts)
                if (english != null && !english.HaveTextForKey(Key(effect, part)))
                    problems.Add($"effect {effect} has no English key {Key(effect, part)}"); // not translated
        }
        return problems;
    }
}

/// <summary>Logs every problem <see cref="LostEffectsTable.Problems"/> finds, once the game has loaded its defs and languages.</summary>
[StaticConstructorOnStartup]
public static class LostEffectsTableCheck
{
    static LostEffectsTableCheck()
    {
        foreach (var problem in LostEffectsTable.Problems())
            Log.Error("[Maker's Mark] Lost effect table: " + problem); // not translated
    }
}
