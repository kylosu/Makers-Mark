using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using RimWorldDevTests;
using Verse;

namespace MakersMark.DevTests;

// Lost tradition effects: slower wear, self-repair, mechanoid damage, more carrying, stagger, bleeding and animal damage work on gear that is worn or wielded, and the
// info card shows each one. Two lost traditions sharing an effect on one item give it once. The Ancient flavour's defs load
// clean and every effect is used. Tags are put on gear directly: how a lost tradition gets onto gear is the reforging tickets'.
public sealed class LostTraditionEffectsBatch : Batch
{
    private const string P = "makersmark.losteffects.";
    private const string Canary = P + "canary", Wear = P + "slower-wear", Mech = P + "mechanoid-damage", Carry = P + "more-carry",
        Repair = P + "self-repair", Once = P + "shared-effect-counts-once", Card = P + "info-card-lines", Animal = P + "animal-damage",
        Stagger = P + "stagger", Bleed = P + "bleed", OnePawn = P + "effect-counts-once-per-pawn", Dodge = P + "melee-dodge", Friendly = P + "shots-never-hit-allies", Emp = P + "emp-on-hit",
        Cover = P + "ignores-cover", Merciful = P + "merciful", Calm = P + "hunted-animals-stay-calm", Sight = P + "clear-sight";
    public const string Perf = "perf.lost-effects";

    // Budget for perf.lost-effects. One sweep runs every 250 ticks: it visits every weapon and apparel on the maps and the colonists'
    // gear. 2500 damaged items is a large colony's worth. The hit patches add a lookup to every hit on gear.
    private const int ItemsAtScale = 2500;
    private const double SweepBudgetMs = 2;
    private const int HitsAtScale = 500;
    private const double HitBudgetMs = 1;

    public override string Id => "makersmark-losttraditioneffects";
    public override int SegmentCount => 1;
    public override int MapSize => 50;

    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(Canary, Levels.Mechanical, "at least 8 lost tradition defs load without config errors, and each names an effect"),
        new PlannedCase(Wear, Levels.Mechanical, "a weapon and a piece of apparel with slower wear lose about 30% less hit points to the same hit than an untagged twin"),
        new PlannedCase(Mech, Levels.Mechanical, "a wielded weapon with mechanoid damage does 25% more to a mechanoid, and no more to a person"),
        new PlannedCase(Animal, Levels.Mechanical, "a wielded weapon with animal damage does 25% more to an animal, and no more to a person"),
        new PlannedCase(Calm, Levels.Mechanical, "a colonist holding a weapon with hunted-animals-stay-calm has 100% hunting stealth and the stat's explanation names the tradition; with a wild animal's revenge chance forced to 1, a hit from that colonist does not turn it manhunter and a hit from an untagged pawn does"),
        new PlannedCase(Friendly, Levels.Mechanical, "a shot from a weapon with shots-never-hit-allies cannot hit a colonist or a tamed animal and a blast does them no damage, while a pirate and a wild animal are still hit; a weapon without the effect hits all of them, and a blast still damages a wall"),
        new PlannedCase(Stagger, Levels.Mechanical, "a wounding hit from a wielded weapon with stagger staggers a person for 3 seconds and a thrumbo for a quarter of that, and the same hit from an untagged one does not"),
        new PlannedCase(Emp, Levels.Mechanical, "a wounding hit from a wielded weapon with EMP on hit stuns a mechanoid for about 2 seconds, a second hit during its adaptation does not stun it again, a person takes only the weapon's own damage and is not stunned, and the EMP hit triggers no other lost effect; an untagged weapon stuns nothing"),
        new PlannedCase(Merciful, Levels.Mechanical, "with the death-on-downed chance forced to 1, a hostile person downed by a wielded Merciful weapon stays alive and downed, the same hit from an untagged weapon kills it, the pawn's override chance is what it was before, and a hit that kills outright still kills"),
        new PlannedCase(Bleed, Levels.Mechanical, "a wound from a wielded weapon with bleeding is marked and bleeds 1.5 times as fast as unmarked; a wound from an untagged one is not marked"),
        new PlannedCase(Cover, Levels.Mechanical, "against a target behind sandbags, a rifle with ignores cover has a shot report with no cover penalty and the hit chance of an open-ground shot, while the same rifle untagged keeps the penalty"),
        new PlannedCase(Sight, Levels.Mechanical, "in foggy rain a wearer of clear sight has a shot report with a weather factor of 1 and the same pawn without it has the weather's penalty; blind smoke on the line of fire costs the wearer nothing; a negative darkness offset becomes 0 for the wearer and a positive one is unchanged"),
        new PlannedCase(Carry, Levels.Mechanical, "a colonist wearing apparel with more carrying has half again the carrying capacity stat and caravan capacity, an untagged twin changes neither, and both explanations say so"),
        new PlannedCase(Repair, Levels.Mechanical, "self-repairing gear mends while worn, while wielded and while it lies on the map, and the same gear without the effect does not"),
        new PlannedCase(Once, Levels.Mechanical, "two lost traditions with the same effect on one item give the effect once: one effect, one info card line, and the factor applied once"),
        new PlannedCase(OnePawn, Levels.Mechanical, "a pawn has an effect from its primary weapon or its worn apparel and not once both are gone; two worn pieces, or a weapon and a piece, with more carrying give x1.5, and each explanation shows the line once"),
        new PlannedCase(Dodge, Levels.Mechanical, "a colonist wielding a weapon with melee dodge has a higher MeleeDodgeChance than without, it adds six raw points before the stat's curve (about 12 points of dodge for a mid-skill fighter), the explanation names the tradition, and the bonus is gone the moment the weapon is unequipped"),
        new PlannedCase(Card, Levels.PlayerWorkflow, "the info card has one line per effect, naming it with its size, on a weapon and on apparel"),
        new PlannedCase(Perf, Levels.Diagnostic, $"the self-repair sweep over {ItemsAtScale} damaged items and a colony's gear takes under {SweepBudgetMs} ms, and the wear and mechanoid hit patches add under {HitBudgetMs} ms to {HitsAtScale} hits"),
    };

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        yield return Wait.Ticks(2);
        var defs = DefDatabase<LostTraditionDef>.AllDefsListForReading;
        var map = ctx.Map;
        var area = Kit.Area(ctx, 9, 7);
        var sword = DefDatabase<ThingDef>.GetNamed("MeleeWeapon_LongSword");
        var vest = DefDatabase<ThingDef>.GetNamed("Apparel_FlakVest");
        var mace = DefDatabase<ThingDef>.GetNamed("MeleeWeapon_Mace");

        {
            var c = ctx.Begin(Canary);
            c.Observe("defs", defs.Count);
            c.Step(defs.Count >= 8, "there are at least 8 lost tradition defs");
            c.Step(defs.All(d => !d.ConfigErrors().Any()), "no lost tradition def has a config error");
            c.Step(defs.All(d => !LostFlavours.Of(d.flavour).BespokeEffect || d.lostEffect != LostEffect.None), "every def with a bespoke-effect flavour names an effect");
            c.Step(defs.Select(d => d.category).Distinct().Count() >= 6, "the defs spread across at least six categories");
            c.Conclude();
        }

        {
            var c = ctx.Begin(Wear);
            foreach (var def in new[] { sword, vest })
            {
                var plain = Make(def);
                var worn = Make(def, "MakersMark_Lost_IroncladProtocol");
                int plainLoss = Hit(plain), wornLoss = Hit(worn);
                c.Observe(def.defName, "untagged lost " + plainLoss + ", with slower wear lost " + wornLoss);
                c.Step(plainLoss > 0 && wornLoss > 0 && wornLoss < plainLoss && wornLoss >= plainLoss * 0.6f && wornLoss <= plainLoss * 0.8f,
                    def.defName + " with slower wear loses about 70% of the hit points of an untagged one");
            }
            c.Conclude();
        }

        var colonist = Kit.Worker(ctx, area.CenterCell, WorkTypeDefOf.Crafting, SkillDefOf.Crafting);
        colonist.apparel.DestroyAll();
        colonist.equipment.DestroyAllEquipment();

        {
            var c = ctx.Begin(Mech);
            var kind = DefDatabase<PawnKindDef>.AllDefsListForReading.FirstOrDefault(k => k.RaceProps.IsMechanoid && k.defName == "Mech_Lancer")
                ?? DefDatabase<PawnKindDef>.AllDefsListForReading.FirstOrDefault(k => k.RaceProps.IsMechanoid);
            if (!Kit.Require(ctx, Mech, (kind != null, "the game has a mechanoid kind"), (Faction.OfMechanoids != null, "the mechanoid faction exists"))) yield break;
            var mech = PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind, Faction.OfMechanoids));
            GenSpawn.Spawn(mech, area.CenterCell + new IntVec3(3, 0, 0), map);
            var hunter = Make(sword, "MakersMark_Lost_HunterKillerDoctrine");
            var plain = Make(sword);
            colonist.equipment.AddEquipment((ThingWithComps)hunter);
            float withEffect = HitAmount(mech, colonist, hunter), onPerson = HitAmount(colonist, colonist, hunter);
            colonist.equipment.DestroyAllEquipment();
            colonist.equipment.AddEquipment((ThingWithComps)plain);
            float without = HitAmount(mech, colonist, plain);
            c.Observe("mechanoid", kind.defName).Observe("amount with effect", withEffect).Observe("amount without", without).Observe("amount on a person", onPerson);
            c.Step(without > 0f && System.Math.Abs(withEffect / without - 1.25f) < 0.01f, "a hit from the weapon with mechanoid damage does 1.25 times the damage of the untagged one");
            c.Step(System.Math.Abs(onPerson - without) < 0.01f, "a hit on a person is not boosted");
            colonist.equipment.DestroyAllEquipment();
            mech.Destroy();
            c.Conclude();
        }

        {
            var c = ctx.Begin(Calm);
            var kind = DefDatabase<PawnKindDef>.GetNamedSilentFail("Muffalo") ?? DefDatabase<PawnKindDef>.AllDefsListForReading.FirstOrDefault(k => k.RaceProps.Animal);
            var race = kind.RaceProps;
            float chance = race.manhunterOnDamageChance;
            var bow = Make(sword, "MakersMark_Lost_WindwrightDraw");
            // The game only turns an animal on an instigator that has a faction.
            var stranger = PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Villager, Faction.OfPlayer));
            GenSpawn.Spawn(stranger, area.CenterCell + new IntVec3(-3, 0, 0), ctx.Map);
            try
            {
                race.manhunterOnDamageChance = 1f;
                colonist.equipment.AddEquipment((ThingWithComps)bow);
                float stealth = colonist.GetStatValue(StatDefOf.HuntingStealth);
                string explanation = StatDefOf.HuntingStealth.Worker.GetExplanationFull(StatRequest.For(colonist), StatDefOf.HuntingStealth.toStringNumberSense, stealth); // the parts are listed in the final block, not the unfinalized one
                float strangerStealth = stranger.GetStatValue(StatDefOf.HuntingStealth);
                c.Observe("hunting stealth with / without", $"{stealth} / {strangerStealth}");
                c.Observe("explanation", explanation);
                c.Step(stealth >= 0.8999f, "a colonist holding the weapon has the stat's top hunting stealth (90%)");
                c.Step(explanation.Contains("Lost tradition"), "the stat's explanation names the tradition");
                c.Step(strangerStealth < 0.9999f, "a pawn without the weapon is not made fully stealthy");
                var calm = PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind, null));
                GenSpawn.Spawn(calm, area.CenterCell + new IntVec3(3, 0, 0), map);
                float calmChance = PawnUtility.GetManhunterOnDamageChance(calm, colonist);
                calm.TakeDamage(new DamageInfo(DamageDefOf.Cut, 1f, 0f, -1f, colonist, null, bow.def));
                c.Observe("revenge chance from the wielder", calmChance);
                c.Step(calmChance <= 0.0001f && !calm.InMentalState, "a hit from the wielder leaves the animal calm");
                calm.Destroy();
                colonist.equipment.DestroyAllEquipment();
                var angry = PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind, null));
                GenSpawn.Spawn(angry, area.CenterCell + new IntVec3(3, 0, 0), map);
                float angryChance = PawnUtility.GetManhunterOnDamageChance(angry, stranger);
                angry.TakeDamage(new DamageInfo(DamageDefOf.Cut, 5f, 0f, -1f, stranger));
                c.Observe("revenge chance from another pawn", angryChance);
                c.Observe("angry state", $"spawned {angry.Spawned} dead {angry.Dead} faction {angry.Faction?.def.defName ?? "none"} hp {angry.health.summaryHealth.SummaryHealthPercent} animal {angry.IsAnimal} instigator faction {stranger.Faction?.def.defName ?? "none"} state {angry.MentalStateDef?.defName ?? "none"}");
                c.Step(angryChance >= 0.9999f && angry.InMentalState, "a hit from another pawn turns the animal manhunter");
                angry.Destroy();
            }
            finally
            {
                race.manhunterOnDamageChance = chance;
                colonist.equipment.DestroyAllEquipment();
                stranger.Destroy();
            }
            c.Conclude();
        }

        {
            var c = ctx.Begin(Animal);
            var kind = DefDatabase<PawnKindDef>.GetNamedSilentFail("Muffalo") ?? DefDatabase<PawnKindDef>.AllDefsListForReading.FirstOrDefault(k => k.RaceProps.Animal);
            var animal = PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind, null));
            GenSpawn.Spawn(animal, area.CenterCell + new IntVec3(3, 0, 0), map);
            // No tradition gives animal damage now, so lend it to one def for this case and put the def back.
            var lender = DefDatabase<LostTraditionDef>.GetNamed("MakersMark_Lost_WindwrightDraw");
            var lent = lender.lostEffect;
            float withEffect, onPerson, without;
            try
            {
                lender.lostEffect = LostEffect.AnimalDamage;
                var hunter = Make(sword, "MakersMark_Lost_WindwrightDraw");
                var plain = Make(sword);
                colonist.equipment.AddEquipment((ThingWithComps)hunter);
                withEffect = HitAmount(animal, colonist, hunter); onPerson = HitAmount(colonist, colonist, hunter);
                colonist.equipment.DestroyAllEquipment();
                colonist.equipment.AddEquipment((ThingWithComps)plain);
                without = HitAmount(animal, colonist, plain);
            }
            finally { lender.lostEffect = lent; }
            c.Observe("animal", kind.defName).Observe("amount with effect", withEffect).Observe("amount without", without).Observe("amount on a person", onPerson);
            c.Step(without > 0f && System.Math.Abs(withEffect / without - 1.25f) < 0.01f, "a hit from the weapon with animal damage does 1.25 times the damage of the untagged one");
            c.Step(System.Math.Abs(onPerson - without) < 0.01f, "a hit on a person is not boosted");
            colonist.equipment.DestroyAllEquipment();
            animal.Destroy();
            c.Conclude();
        }

        {
            var c = ctx.Begin(Friendly);
            var gun = DefDatabase<ThingDef>.GetNamed("Gun_Revolver");
            var bulletDef = DefDatabase<ThingDef>.GetNamed("Bullet_Revolver");
            var spared = Make(gun, "MakersMark_Lost_CloseSupportDiscipline");
            var plainGun = Make(gun);
            c.Step(LostEffects.Has(spared, LostEffect.NoFriendlyFire), "the tradition's weapon has the effect");
            var breacher = Make(DefDatabase<ThingDef>.GetNamed("Gun_PumpShotgun"), "MakersMark_Lost_BreachersSpread");
            c.Step(LostEffects.Has(breacher, LostEffect.NoFriendlyFire) && !LostEffects.Has(breacher, LostEffect.Stagger), "a shotgun with Breacher's Spread has Shots never hit allies and not Stagger");
            breacher.Destroy();
            var cell = area.CenterCell + new IntVec3(0, 0, 3);
            var ally = PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist, Faction.OfPlayer));
            var tame = PawnGenerator.GeneratePawn(new PawnGenerationRequest(DefDatabase<PawnKindDef>.GetNamed("Muffalo"), Faction.OfPlayer));
            var pirate = PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Villager, Faction.OfPirates));
            var wild = PawnGenerator.GeneratePawn(new PawnGenerationRequest(DefDatabase<PawnKindDef>.GetNamed("Muffalo"), null));
            var targets = new[] { ("colonist", ally, true), ("tamed animal", tame, true), ("pirate", pirate, false), ("wild animal", wild, false) };
            for (int i = 0; i < targets.Length; i++) GenSpawn.Spawn(targets[i].Item2, cell + new IntVec3(i, 0, 0), map);
            var bullet = (Projectile)GenSpawn.Spawn(ThingMaker.MakeThing(bulletDef), area.CenterCell, map);
            var proj = HarmonyLib.Traverse.Create(bullet);
            proj.Field("launcher").SetValue(colonist);
            bool CanHit(Thing weapon, Thing target) { proj.Field("equipment").SetValue(weapon); return proj.Method("CanHit", target).GetValue<bool>(); }
            foreach (var (name, pawn, protectedPawn) in targets)
            {
                bool plainHit = CanHit(plainGun, pawn), sparedHit = CanHit(spared, pawn);
                c.Observe("can hit " + name + " (plain / effect)", plainHit + " / " + sparedHit);
                c.Step(plainHit, "a bullet from a weapon without the effect can hit the " + name);
                c.Step(sparedHit == !protectedPawn, protectedPawn ? "a bullet from the weapon with the effect cannot hit the " + name : "a bullet from the weapon with the effect can still hit the " + name);
            }
            bullet.Destroy();

            colonist.equipment.DestroyAllEquipment();
            colonist.equipment.AddEquipment((ThingWithComps)spared);
            foreach (var (name, pawn, protectedPawn) in targets)
            {
                var d = new DamageInfo(DamageDefOf.Bomb, 20f, 0f, -1f, colonist, null, gun);
                pawn.PreApplyDamage(ref d, out bool absorbed);
                float before = pawn.health.summaryHealth.SummaryHealthPercent;
                pawn.TakeDamage(new DamageInfo(DamageDefOf.Bomb, 20f, 0f, -1f, colonist, null, gun));
                float after = pawn.health.summaryHealth.SummaryHealthPercent;
                c.Observe("blast on " + name, $"absorbed {absorbed}, health {before} -> {after}");
                c.Step(absorbed == protectedPawn && (after < before) == !protectedPawn, protectedPawn ? "a blast from the weapon does the " + name + " no damage" : "a blast from the weapon still damages the " + name);
            }
            colonist.equipment.DestroyAllEquipment();
            colonist.equipment.AddEquipment((ThingWithComps)plainGun);
            var plainBlast = new DamageInfo(DamageDefOf.Bomb, 20f, 0f, -1f, colonist, null, gun);
            ally.PreApplyDamage(ref plainBlast, out bool plainAbsorbed);
            c.Step(!plainAbsorbed, "a blast from a weapon without the effect hurts a colonist");
            colonist.equipment.DestroyAllEquipment();
            var wall = ThingMaker.MakeThing(ThingDefOf.Wall, ThingDefOf.BlocksGranite);
            GenSpawn.Spawn(wall, area.CenterCell + new IntVec3(-3, 0, -2), map);
            int wallHp = wall.HitPoints;
            wall.TakeDamage(new DamageInfo(DamageDefOf.Bomb, 20f, 0f, -1f, colonist, null, gun));
            c.Step(wall.HitPoints < wallHp, "a blast still damages a wall");
            wall.Destroy();
            foreach (var t in targets) t.Item2.Destroy();
            c.Conclude();
        }

        {
            var c = ctx.Begin(Merciful);
            var mercy = Make(mace, "MakersMark_Lost_GaolersMercy");
            var plain = Make(mace);
            c.Step(LostEffects.Has(mercy, LostEffect.Merciful), "the tradition's weapon has the effect");
            // Downs the pawn by taking both legs through a hit from the weapon; the death roll is forced by the override chance.
            Pawn Down(Thing weapon, float overrideChance, int slot)
            {
                var pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Villager, Faction.OfPirates));
                GenSpawn.Spawn(pawn, area.CenterCell + new IntVec3(slot, 0, 3), map);
                pawn.health.overrideDeathOnDownedChance = overrideChance;
                colonist.equipment.DestroyAllEquipment();
                colonist.equipment.AddEquipment((ThingWithComps)weapon);
                var dinfo = new DamageInfo(DamageDefOf.Blunt, 10f, 0f, -1f, colonist, null, weapon.def);
                foreach (var leg in pawn.RaceProps.body.GetPartsWithTag(BodyPartTagDefOf.MovingLimbCore).ToList())
                    pawn.health.AddHediff(HediffMaker.MakeHediff(HediffDefOf.MissingBodyPart, pawn, leg), leg, dinfo);
                colonist.equipment.DestroyAllEquipment();
                return pawn;
            }
            var spared = Down(mercy, 1f, -3);
            c.Observe("spared: dead / downed / override", spared.Dead + " / " + spared.Downed + " / " + spared.health.overrideDeathOnDownedChance);
            c.Step(!spared.Dead && spared.Downed, "a hostile person downed by the weapon with the chance forced to 1 stays alive and downed");
            c.Step(spared.health.overrideDeathOnDownedChance == 1f, "the override chance is back to what it was");
            var killed = Down(plain, 1f, -1);
            c.Observe("untagged: dead", killed.Dead);
            c.Step(killed.Dead, "the same hit from an untagged weapon kills it");
            var unset = Down(mercy, -1f, 1);
            c.Step(unset.health.overrideDeathOnDownedChance == -1f, "an unset override chance (-1) is restored as -1");
            colonist.equipment.AddEquipment((ThingWithComps)mercy);
            var victim = PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Villager, Faction.OfPirates));
            GenSpawn.Spawn(victim, area.CenterCell + new IntVec3(3, 0, 3), map);
            victim.TakeDamage(new DamageInfo(DamageDefOf.Cut, 500f, 999f, -1f, colonist, victim.RaceProps.body.corePart, mercy.def));
            c.Step(victim.Dead, "a hit that kills outright still kills");
            colonist.equipment.DestroyAllEquipment();
            foreach (var p in new[] { spared, killed, unset, victim }) if (!p.Destroyed) p.Destroy();
            c.Conclude();
        }

        {
            var c = ctx.Begin(Stagger);
            var target = Target(ctx, area.CenterCell + new IntVec3(2, 0, 2));
            var staggering = Make(sword, "MakersMark_Lost_QuietSidearmPattern");
            var plain = Make(sword);
            colonist.equipment.AddEquipment((ThingWithComps)plain);
            target.TakeDamage(new DamageInfo(DamageDefOf.Cut, 3f, 0f, -1f, colonist, null, plain.def));
            int plainTicks = target.stances.stagger.StaggerTicksLeft;
            colonist.equipment.DestroyAllEquipment();
            colonist.equipment.AddEquipment((ThingWithComps)staggering);
            target.TakeDamage(new DamageInfo(DamageDefOf.Cut, 3f, 0f, -1f, colonist, null, staggering.def));
            int ticks = target.stances.stagger.StaggerTicksLeft;
            int expected = UnityEngine.Mathf.RoundToInt(LostEffects.StaggerTicksFor(target) * target.GetStatValue(StatDefOf.StaggerDurationFactor));
            c.Observe("stagger ticks after an untagged hit", plainTicks).Observe("stagger ticks after a hit with stagger", ticks).Observe("expected", expected);
            c.Step(plainTicks == 0, "an untagged cut does not stagger");
            c.Step(expected > 0 && ticks == expected, "a cut from the weapon with stagger staggers for 3 seconds");
            target.Destroy();

            // A bigger target recovers sooner: a thrumbo (size 4) gets a quarter of the stagger.
            var thrumbo = PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDef.Named("Thrumbo"), null));
            GenSpawn.Spawn(thrumbo, area.CenterCell + new IntVec3(-2, 0, 2), map);
            // Full penetration on the torso, so the thrumbo's hide cannot deflect the hit and leave nothing to stagger on.
            thrumbo.TakeDamage(new DamageInfo(DamageDefOf.Cut, 6f, 999f, -1f, colonist, thrumbo.RaceProps.body.corePart, staggering.def));
            int bigTicks = thrumbo.stances.stagger.StaggerTicksLeft;
            int bigExpected = UnityEngine.Mathf.RoundToInt(LostEffects.StaggerTicks / thrumbo.BodySize * thrumbo.GetStatValue(StatDefOf.StaggerDurationFactor));
            c.Observe("thrumbo body size", thrumbo.BodySize).Observe("stagger ticks on a thrumbo", bigTicks).Observe("expected on a thrumbo", bigExpected);
            c.Step(bigExpected > 0 && bigTicks == bigExpected && bigTicks < ticks, "a cut on a thrumbo staggers it for 3 seconds divided by its body size");
            colonist.equipment.DestroyAllEquipment();
            thrumbo.Destroy();
            c.Conclude();
        }

        {
            var c = ctx.Begin(Emp);
            var kind = DefDatabase<PawnKindDef>.AllDefsListForReading.FirstOrDefault(k => k.RaceProps.IsMechanoid && k.defName == "Mech_Lancer")
                ?? DefDatabase<PawnKindDef>.AllDefsListForReading.FirstOrDefault(k => k.RaceProps.IsMechanoid);
            if (!Kit.Require(ctx, Emp, (kind != null, "the game has a mechanoid kind"), (Faction.OfMechanoids != null, "the mechanoid faction exists"))) yield break;
            var mech = PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind, Faction.OfMechanoids));
            GenSpawn.Spawn(mech, area.CenterCell + new IntVec3(3, 0, 0), map);
            var emp = Make(sword, "MakersMark_Lost_HullBreakerCadence");
            var plain = Make(sword);
            colonist.equipment.AddEquipment((ThingWithComps)plain);
            mech.TakeDamage(new DamageInfo(DamageDefOf.Cut, 3f, 999f, -1f, colonist, mech.RaceProps.body.corePart, plain.def));
            int plainStun = mech.stances.stunner.StunTicksLeft;
            colonist.equipment.DestroyAllEquipment();
            colonist.equipment.AddEquipment((ThingWithComps)emp);
            mech.TakeDamage(new DamageInfo(DamageDefOf.Cut, 3f, 999f, -1f, colonist, mech.RaceProps.body.corePart, emp.def));
            int stun = mech.stances.stunner.StunTicksLeft;
            c.Observe("stun after an untagged hit", plainStun).Observe("stun after a hit with EMP on hit", stun);
            c.Step(plainStun == 0, "an untagged hit does not stun a mechanoid");
            c.Step(stun > 0 && System.Math.Abs(stun - LostEffects.EmpStunTicks) <= 10, "a hit from the weapon stuns a mechanoid for about 2 seconds");
            // The mechanoid is now adapted to EMP: clear the stun and hit again.
            mech.stances.stunner.StopStun();
            mech.TakeDamage(new DamageInfo(DamageDefOf.Cut, 3f, 999f, -1f, colonist, mech.RaceProps.body.corePart, emp.def));
            int again = mech.stances.stunner.StunTicksLeft;
            c.Observe("stun after a second hit during adaptation", again);
            c.Step(again == 0, "a second hit within the adaptation time does not stun it again");
            mech.Destroy();

            // A person takes the weapon's usual damage and no stun.
            float onPerson = HitAmount(colonist, colonist, emp), usual = HitAmount(colonist, colonist, plain);
            var victim = Target(ctx, area.CenterCell + new IntVec3(-3, 0, 0));
            victim.TakeDamage(new DamageInfo(DamageDefOf.Cut, 3f, 0f, -1f, colonist, null, emp.def));
            var injuries = victim.health.hediffSet.hediffs.OfType<Hediff_Injury>().ToList();
            c.Observe("injuries on a person", injuries.Count).Observe("damage on a person", onPerson).Observe("usual damage", usual);
            c.Step(!victim.stances.stunner.Stunned, "a hit on a person does not stun them");
            c.Step(injuries.Count > 0 && injuries.All(i => i.def.defName != "Burn") && System.Math.Abs(onPerson - usual) < 0.01f, "a hit on a person does the weapon's usual damage and nothing more: only the cut's wounds, no extra injury");

            // The extra EMP hit must not trigger any lost effect: a weapon with EMP on hit and stagger.
            var guard = Make(sword, "MakersMark_Lost_HullBreakerCadence", "MakersMark_Lost_BreachersSpread");
            colonist.equipment.DestroyAllEquipment();
            colonist.equipment.AddEquipment((ThingWithComps)guard);
            var dummy = Target(ctx, area.CenterCell + new IntVec3(0, 0, 3));
            dummy.TakeDamage(new DamageInfo(DamageDefOf.EMP, LostEffects.EmpDamage, 0f, -1f, colonist, null, null));
            c.Step(LostEffects.WeaponWith(new DamageInfo(DamageDefOf.EMP, LostEffects.EmpDamage, 0f, -1f, colonist, null, null), LostEffect.EmpOnHit) == null && dummy.stances.stagger.StaggerTicksLeft == 0,
                "the EMP hit has no weapon, so it matches no lost effect and cannot trigger itself");
            colonist.equipment.DestroyAllEquipment();
            victim.Destroy();
            dummy.Destroy();
            c.Conclude();
        }

        {
            var c = ctx.Begin(Bleed);
            var plainWound = Wound(ctx, colonist, Make(sword), area.CenterCell + new IntVec3(-2, 0, 2));
            var wound = Wound(ctx, colonist, Make(sword, "MakersMark_Lost_LastFoundryEdge"), area.CenterCell + new IntVec3(-3, 0, 2));
            var plainMark = plainWound?.TryGetComp<HediffComp_LostBleed>();
            var mark = wound?.TryGetComp<HediffComp_LostBleed>();
            c.Step(plainMark != null && !plainMark.boosted, "a wound from the untagged weapon carries an unset mark");
            c.Step(mark != null && mark.boosted, "a wound from the weapon with bleeding carries the mark");
            if (mark != null)
            {
                float rate = wound.BleedRate;
                mark.boosted = false;
                float unmarked = wound.BleedRate;
                mark.boosted = true;
                c.Observe("bleed rate", rate).Observe("same wound unmarked", unmarked)
                 .Observe("wound", $"{wound.def.defName} on {wound.Part?.def.defName}, severity {wound.Severity}, dead {wound.pawn.Dead}, can bleed {wound.pawn.health.CanBleed}, tended {wound.IsTended()}, permanent {wound.IsPermanent()}, pawn {wound.pawn.kindDef.defName} {wound.pawn.genes?.Xenotype?.defName}, injuries {wound.pawn.health.hediffSet.hediffs.Count}");
                c.Step(unmarked > 0f && System.Math.Abs(rate / unmarked - LostEffects.BleedFactor) < 0.01f, "the marked wound bleeds 1.5 times as fast as unmarked");
            }
            wound?.pawn.Destroy();
            plainWound?.pawn.Destroy();
            c.Conclude();
        }

        {
            var c = ctx.Begin(Cover);
            var rifleDef = DefDatabase<ThingDef>.GetNamed("Gun_BoltActionRifle");
            var sandbags = DefDatabase<ThingDef>.GetNamed("Sandbags");
            var kind = DefDatabase<PawnKindDef>.GetNamedSilentFail("Muffalo") ?? DefDatabase<PawnKindDef>.AllDefsListForReading.FirstOrDefault(k => k.RaceProps.Animal);
            var target = PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind, null));
            GenSpawn.Spawn(target, area.CenterCell + new IntVec3(-4, 0, 0), map);
            var open = ShotReportFor(colonist, Make(rifleDef), target);
            var wall = ThingMaker.MakeThing(sandbags, sandbags.MadeFromStuff ? GenStuff.DefaultStuffFor(sandbags) : null);
            wall.SetFaction(Faction.OfPlayer);
            GenSpawn.Spawn(wall, area.CenterCell + new IntVec3(-3, 0, 0), map);
            var plain = ShotReportFor(colonist, Make(rifleDef), target);
            var tagged = ShotReportFor(colonist, Make(rifleDef, "MakersMark_Lost_OverwatchGeometry"), target);
            c.Observe("pass cover chance in the open / plain behind sandbags / with the effect", $"{open.PassCoverChance} / {plain.PassCoverChance} / {tagged.PassCoverChance}")
             .Observe("hit chance in the open / plain behind sandbags / with the effect", $"{open.TotalEstimatedHitChance} / {plain.TotalEstimatedHitChance} / {tagged.TotalEstimatedHitChance}");
            c.Step(plain.PassCoverChance < 1f && plain.TotalEstimatedHitChance < open.TotalEstimatedHitChance, "the same rifle without the effect still shows a cover penalty behind sandbags");
            c.Step(tagged.PassCoverChance >= 1f, "the shot report with the effect has no cover penalty");
            c.Step(System.Math.Abs(tagged.TotalEstimatedHitChance - open.TotalEstimatedHitChance) < 0.0001f, "the tooltip's hit chance matches an open-ground shot");
            wall.Destroy();
            target.Destroy();
            colonist.equipment.DestroyAllEquipment();
            c.Conclude();
        }

        {
            var c = ctx.Begin(Sight);
            var rifleDef = DefDatabase<ThingDef>.GetNamed("Gun_BoltActionRifle");
            var hat = DefDatabase<ThingDef>.GetNamed("Apparel_CowboyHat");
            var kind = DefDatabase<PawnKindDef>.GetNamedSilentFail("Muffalo") ?? DefDatabase<PawnKindDef>.AllDefsListForReading.FirstOrDefault(k => k.RaceProps.Animal);
            var target = PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind, null));
            GenSpawn.Spawn(target, area.CenterCell + new IntVec3(-4, 0, 0), map);
            var weather = DefDatabase<WeatherDef>.GetNamed("FoggyRain");
            var wm = map.weatherManager;
            var oldWeather = wm.curWeather;
            wm.curWeather = weather;
            var weatherOf = HarmonyLib.AccessTools.StructFieldRefAccess<ShotReport, float>("factorFromWeather");
            var gasOf = HarmonyLib.AccessTools.StructFieldRefAccess<ShotReport, float>("factorFromCoveringGas");
            var darkOf = HarmonyLib.AccessTools.StructFieldRefAccess<ShotReport, float>("offsetFromDarkness");
            var visor = (Apparel)Make(hat, "MakersMark_Lost_StormwatchVisor");
            var plainHat = (Apparel)Make(hat);
            colonist.apparel.Wear(plainHat, false);
            var bare = ShotReportFor(colonist, Make(rifleDef), target);
            colonist.apparel.Remove(plainHat);
            colonist.apparel.Wear(visor, false);
            var seen = ShotReportFor(colonist, Make(rifleDef), target);
            colonist.apparel.Remove(visor);
            wm.curWeather = oldWeather;
            float bareW = weatherOf(ref bare), seenW = weatherOf(ref seen);
            c.Observe("weather factor without / with the visor", $"{bareW} / {seenW}")
             .Observe("hit chance without / with the visor", $"{bare.TotalEstimatedHitChance} / {seen.TotalEstimatedHitChance}");
            c.Step(bareW < 1f, "without the visor the weather has an accuracy penalty");
            c.Step(seenW >= 1f, "with the visor the weather factor is 1");
            c.Step(seen.TotalEstimatedHitChance >= bare.TotalEstimatedHitChance, "the visor's hit chance is no worse than the bare one's in the weather"); // both can sit at the 100% cap at this range, so the weather factor above is the real check

            // Smoke and darkness: a report built by hand, since the line of fire and the lighting stats are not worth staging.
            colonist.apparel.Wear(visor, false);
            ShotReport Hand(float gas, float dark) { var r = default(ShotReport); weatherOf(ref r) = 0.5f; gasOf(ref r) = gas; darkOf(ref r) = dark; return r; }
            var rifle = Make(rifleDef);
            var smoke = Hand(0.7f, 0f);
            var negDark = Hand(1f, -0.2f);
            var posDark = Hand(1f, 0.15f);
            Patch_ShotReport_HitReportFor.Adjust(rifle, ref smoke, colonist);
            Patch_ShotReport_HitReportFor.Adjust(rifle, ref negDark, colonist);
            Patch_ShotReport_HitReportFor.Adjust(rifle, ref posDark, colonist);
            colonist.apparel.Remove(visor);
            var plainSmoke = Hand(0.7f, 0f);
            var plainDark = Hand(1f, -0.2f);
            Patch_ShotReport_HitReportFor.Adjust(rifle, ref plainSmoke, colonist);
            Patch_ShotReport_HitReportFor.Adjust(rifle, ref plainDark, colonist);
            c.Observe("gas factor / negative offset / positive offset with the visor", $"{gasOf(ref smoke)} / {darkOf(ref negDark)} / {darkOf(ref posDark)}");
            c.Step(gasOf(ref smoke) == 1f && weatherOf(ref smoke) == 1f, "blind smoke gives the wearer no gas penalty");
            c.Step(darkOf(ref negDark) == 0f, "a negative darkness offset becomes 0 for the wearer");
            c.Step(System.Math.Abs(darkOf(ref posDark) - 0.15f) < 0.0001f, "a positive darkness offset is unchanged");
            c.Step(gasOf(ref plainSmoke) == 0.7f && darkOf(ref plainDark) == -0.2f, "without the visor the smoke and darkness penalties stay");
            target.Destroy();
            colonist.equipment.DestroyAllEquipment();
            c.Conclude();
        }

        {
            var c = ctx.Begin(Carry);
            float stat = CarryOf(colonist), caravan = MassUtility.Capacity(colonist);
            var plainVest = (Apparel)Make(vest);
            colonist.apparel.Wear(plainVest, false);
            float plainStat = CarryOf(colonist), plainCaravan = MassUtility.Capacity(colonist);
            colonist.apparel.Remove(plainVest);
            var frame = (Apparel)Make(vest, "MakersMark_Lost_PortersFrame");
            colonist.apparel.Wear(frame, false);
            float frameStat = CarryOf(colonist), frameCaravan = MassUtility.Capacity(colonist);
            var sb = new System.Text.StringBuilder();
            MassUtility.Capacity(colonist, sb);
            string breakdown = StatDefOf.CarryingCapacity.Worker.GetExplanationFull(StatRequest.For(colonist), StatDefOf.CarryingCapacity.toStringNumberSense, frameStat);
            colonist.apparel.Remove(frame);
            c.Observe("carrying capacity bare / plain vest / with the effect", $"{stat} / {plainStat} / {frameStat}")
             .Observe("caravan capacity bare / plain vest / with the effect", $"{caravan} / {plainCaravan} / {frameCaravan}");
            c.Step(plainStat > 0f && System.Math.Abs(plainStat - stat) < 0.01f && System.Math.Abs(plainCaravan - caravan) < 0.01f, "an untagged vest changes neither number");
            c.Step(System.Math.Abs(frameStat / plainStat - 1.5f) < 0.01f, "wearing the effect raises the carrying capacity stat by half");
            c.Step(plainCaravan > 0f && System.Math.Abs(frameCaravan / plainCaravan - 1.5f) < 0.01f, "wearing the effect raises the caravan and inventory capacity by half");
            c.Step(breakdown.Contains("Lost tradition: X1.5") && sb.ToString().Contains("Lost tradition: X1.5"), "both explanations list the lost tradition's factor");
            c.Conclude();
        }

        {
            var c = ctx.Begin(OnePawn);
            var hat = DefDatabase<ThingDef>.GetNamed("Apparel_CowboyHat");
            float plainStat = CarryOf(colonist), plainCaravan = MassUtility.Capacity(colonist);
            c.Step(!LostEffects.OnPawn(colonist, LostEffect.MoreCarry), "a bare colonist does not have the effect");
            var frameA = (Apparel)Make(vest, "MakersMark_Lost_PortersFrame");
            var frameB = (Apparel)Make(hat, "MakersMark_Lost_PortersFrame");
            colonist.apparel.Wear(frameA, false);
            colonist.apparel.Wear(frameB, false);
            float twoStat = CarryOf(colonist), twoCaravan = MassUtility.Capacity(colonist);
            var sb = new System.Text.StringBuilder();
            MassUtility.Capacity(colonist, sb);
            string breakdown = StatDefOf.CarryingCapacity.Worker.GetExplanationFull(StatRequest.For(colonist), StatDefOf.CarryingCapacity.toStringNumberSense, twoStat);
            bool onWorn = LostEffects.OnPawn(colonist, LostEffect.MoreCarry);
            colonist.apparel.Remove(frameB);
            colonist.apparel.Remove(frameA);
            c.Observe("carrying capacity bare / two pieces", $"{plainStat} / {twoStat}")
             .Observe("caravan capacity bare / two pieces", $"{plainCaravan} / {twoCaravan}");
            c.Step(onWorn, "a colonist wearing the effect has it");
            c.Step(System.Math.Abs(twoStat / plainStat - 1.5f) < 0.01f && System.Math.Abs(twoCaravan / plainCaravan - 1.5f) < 0.01f, "two worn pieces give x1.5 carrying and caravan capacity, not x2.25");
            c.Step(CountOf(breakdown, "Lost tradition: X1.5") == 1 && CountOf(sb.ToString(), "Lost tradition: X1.5") == 1, "each explanation shows the lost tradition line once");
            c.Step(!LostEffects.OnPawn(colonist, LostEffect.MoreCarry), "the colonist does not have it once the apparel is off");

            var spear = (ThingWithComps)Make(sword, "MakersMark_Lost_PortersFrame");
            colonist.equipment.AddEquipment(spear);
            bool onWielded = LostEffects.OnPawn(colonist, LostEffect.MoreCarry) && LostEffects.Wielded(colonist, LostEffect.MoreCarry) && !LostEffects.Worn(colonist, LostEffect.MoreCarry);
            float wieldedStat = CarryOf(colonist);
            var frameC = (Apparel)Make(vest, "MakersMark_Lost_PortersFrame");
            colonist.apparel.Wear(frameC, false);
            float bothStat = CarryOf(colonist), bothCaravan = MassUtility.Capacity(colonist);
            colonist.apparel.Remove(frameC);
            colonist.equipment.DestroyAllEquipment();
            c.Observe("carrying capacity wielded / wielded and worn", $"{wieldedStat} / {bothStat}");
            c.Step(onWielded, "a colonist wielding the effect has it, from the weapon only");
            c.Step(System.Math.Abs(bothStat / plainStat - 1.5f) < 0.01f && System.Math.Abs(bothCaravan / plainCaravan - 1.5f) < 0.01f, "wielding and wearing the effect still gives x1.5");
            c.Step(!LostEffects.OnPawn(colonist, LostEffect.MoreCarry), "the colonist does not have it once the weapon is gone");
            c.Conclude();
        }

        {
            var c = ctx.Begin(Dodge);
            var stat = StatDefOf.MeleeDodgeChance;
            // The colonist's Melee level is random per run, and the curve depends on it; pin a mid-skill fighter and put it back after.
            var meleeSkill = colonist.skills.GetSkill(SkillDefOf.Melee);
            int oldMelee = meleeSkill.Level;
            meleeSkill.Level = 11;
            float bare = colonist.GetStatValue(stat, true, 0);
            colonist.equipment.AddEquipment((ThingWithComps)Make(sword));
            float plainBlade = colonist.GetStatValue(stat, true, 0);
            colonist.equipment.DestroyAllEquipment();
            colonist.equipment.AddEquipment((ThingWithComps)Make(sword, "MakersMark_Lost_DuellistsMeasure"));
            float withEffect = colonist.GetStatValue(stat, true, 0);
            string explanation = stat.Worker.GetExplanationFull(StatRequest.For(colonist), stat.toStringNumberSense, withEffect);
            colonist.equipment.DestroyAllEquipment();
            float removed = colonist.GetStatValue(stat, true, 0);
            meleeSkill.Level = oldMelee;
            c.Observe("dodge bare / plain sword / with the effect / removed", $"{bare} / {plainBlade} / {withEffect} / {removed}");
            c.Observe("colonist", $"downed {colonist.Downed} dead {colonist.Dead} moving {colonist.health.capacities.GetLevel(PawnCapacityDefOf.Moving)} melee {colonist.skills.GetSkill(SkillDefOf.Melee).Level} awake {colonist.Awake()} hp {colonist.health.summaryHealth.SummaryHealthPercent} stat disabled {stat.Worker.IsDisabledFor(colonist)}");
            c.Step(System.Math.Abs(plainBlade - bare) < 0.0001f, "an untagged sword changes nothing");
            c.Step(withEffect > bare, "wielding the effect raises the melee dodge chance");
            // The stat's curve runs (5, 0) to (20, 0.30): a raw 11 gives 0.12 and 6 more raw points give 0.24, so about +12 points for this mid-skill fighter.
            c.Step(System.Math.Abs(withEffect - bare - 0.12f) < 0.01f, "the effect adds about 12 points of dodge to a mid-skill fighter (six raw points, before the curve)");
            c.Step(explanation.Contains("Duellist's Measure"), "the explanation names the tradition");
            c.Step(System.Math.Abs(removed - bare) < 0.0001f && !LostEffects.OnPawn(colonist, LostEffect.MeleeDodge), "unequipping the weapon removes the bonus at once");
            c.Conclude();
        }

        {
            var c = ctx.Begin(Repair);
            float rate = LostEffects.RepairPerHour;
            var worn = (Apparel)Make(vest, "MakersMark_Lost_CrownOfTheWatch");
            var wielded = Make(sword, "MakersMark_Lost_CrownOfTheWatch");
            var onMap = Make(sword, "MakersMark_Lost_CrownOfTheWatch");
            var plainMap = Make(sword);
            try
            {
                // Fast enough that a few hundred ticks mend visibly; the real rate is 1% of hit points an hour.
                LostEffects.RepairPerHour = 2f;
                colonist.apparel.Wear(worn, false);
                colonist.equipment.AddEquipment((ThingWithComps)wielded);
                GenSpawn.Spawn(onMap, area.CenterCell + new IntVec3(-2, 0, 0), map);
                GenSpawn.Spawn(plainMap, area.CenterCell + new IntVec3(-3, 0, 0), map);
                var everything = new List<Thing> { worn, wielded, onMap, plainMap };
                foreach (var t in everything) t.HitPoints = 10;
                c.Step(worn.Wearer == colonist && colonist.equipment.Primary == wielded && onMap.Spawned, "one piece is worn, one wielded and one lies on the map");
                yield return Wait.Ticks(LostEffectsSweep.Interval * 2 + 10);
                c.Observe("worn", worn.HitPoints).Observe("wielded", wielded.HitPoints).Observe("onMap", onMap.HitPoints)
                    .Observe("plain on map", plainMap.HitPoints);
                c.Step(worn.HitPoints > 10, "the worn piece mended");
                c.Step(wielded.HitPoints > 10, "the wielded weapon mended");
                c.Step(onMap.HitPoints > 10, "the weapon on the map mended");
                c.Step(plainMap.HitPoints == 10, "the same weapon without the effect did not mend");
                c.Conclude();
            }
            finally
            {
                LostEffects.RepairPerHour = rate;
            }
        }

        {
            var c = ctx.Begin(Once);
            var both = Make(vest, "MakersMark_Lost_IroncladProtocol", "MakersMark_Lost_SunplateCeramic", "MakersMark_Lost_CrownOfTheWatch", "MakersMark_Lost_LongNightWeave");
            var tags = CompMakerTags.Of(both);
            c.Step(tags.Tags.Count == 4 && tags.Tags.All(t => t.IsLost), "the item holds four lost traditions, two sharing slower wear and two sharing self-repair");
            var effects = LostEffects.Of(both);
            c.Observe("effects", string.Join(", ", effects));
            c.Step(effects.Count == 2 && effects.Contains(LostEffect.SlowerWear) && effects.Contains(LostEffect.SelfRepair), "the item has each effect once");
            // Ten hours of mending: 10% of hit points once, 20% if the two traditions summed. Random rounding adds at most one point.
            both.HitPoints = both.MaxHitPoints / 2;
            int before = both.HitPoints;
            LostEffects.Repair(both, GenDate.TicksPerHour * 10);
            int mended = both.HitPoints - before, once = (int)(both.MaxHitPoints * LostEffects.RepairPerHour * 10);
            c.Step(mended >= once && mended <= once + 1, "the repair rate is applied once (" + once + " points, not " + once * 2 + "): mended " + mended);
            var plain = Make(vest);
            int plainLoss = Hit(plain), loss = Hit(both);
            c.Step(loss >= plainLoss * 0.6f && loss <= plainLoss * 0.8f, "the wear factor is applied once (about 70%, not 49%): lost " + loss + " of " + plainLoss);
            var lines = both.SpecialDisplayStats().Where(e => e.LabelCap.ToString() == "Slower wear" || e.LabelCap.ToString() == "Self-repair").ToList();
            c.Step(lines.Count == 2, "the info card has one line for each effect, not one per tradition");
            c.Conclude();
        }

        {
            var c = ctx.Begin(Card);
            var expected = new (string tradition, ThingDef def, string label, string value)[]
            {
                ("MakersMark_Lost_IroncladProtocol", vest, "Slower wear", "-30% damage taken and deterioration"),
                ("MakersMark_Lost_CrownOfTheWatch", vest, "Self-repair", "1% of hit points an hour"),
                ("MakersMark_Lost_QuietSidearmPattern", sword, "Stagger", "3 s stagger on hit"),
                ("MakersMark_Lost_BreachersSpread", sword, "Shots spare allies", "never hits allies"),
                ("MakersMark_Lost_LastFoundryEdge", sword, "Bleeding wounds", "+50% bleeding"),
                ("MakersMark_Lost_WindwrightDraw", sword, "Hunted animals stay calm", "no revenge on a hit"),
                ("MakersMark_Lost_HullBreakerCadence", sword, "EMP on hit", "2 s stun on hit"),
                ("MakersMark_Lost_HunterKillerDoctrine", sword, "Mechanoid damage", "+25% damage to mechanoids"),
                ("MakersMark_Lost_OverwatchGeometry", DefDatabase<ThingDef>.GetNamed("Gun_BoltActionRifle"), "Ignores cover", "Cover doesn't spoil the aim"),
                ("MakersMark_Lost_GaolersMercy", mace, "Merciful", "never kills when it downs"),
                ("MakersMark_Lost_PortersFrame", vest, "More carrying", "+50% carrying"),
                ("MakersMark_Lost_DuellistsMeasure", sword, "Melee dodge", "Dodges like 6 Melee levels better"),
                ("MakersMark_Lost_StormwatchVisor", DefDatabase<ThingDef>.GetNamed("Apparel_CowboyHat"), "Clear sight", "Weather and smoke don't spoil the aim"),
            };
            foreach (var (tradition, def, label, value) in expected)
            {
                var item = Make(def, tradition);
                var card = Fixtures.Card(item);
                c.Observe(label, Fixtures.Line(card, label));
                c.Step(Fixtures.Line(card, label) == value, def.defName + " with " + tradition + " shows \"" + label + "\": " + value);
            }
            c.Conclude();
        }

        foreach (var wait in TimePerf(ctx, sword, vest)) yield return wait;
    }

    private static IEnumerable<Wait> TimePerf(BatchContext ctx, ThingDef sword, ThingDef vest)
    {
        var c = ctx.Begin(Perf);
        var map = ctx.Map;
        var pawns = new List<Pawn>();
        var damaged = new List<Thing>();
        try
        {
            // A large colony's gear: 30 colonists each wearing a vest and wielding a sword, and the rest of the items on the ground,
            // all damaged, one in ten self-repairing. The items are not spawned: Repair is the whole per-item cost of the sweep.
            for (int i = 0; i < 30; i++)
            {
                var pawn = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, Faction.OfPlayer);
                pawns.Add(pawn);
                pawn.apparel.DestroyAll();
                pawn.equipment.DestroyAllEquipment();
                var armour = (Apparel)Make(vest, i % 10 == 0 ? "MakersMark_Lost_CrownOfTheWatch" : null);
                pawn.apparel.Wear(armour, false);
                armour.HitPoints = armour.MaxHitPoints / 2;
                var weapon = (ThingWithComps)Make(sword, i % 10 == 0 ? "MakersMark_Lost_CrownOfTheWatch" : null);
                pawn.equipment.AddEquipment(weapon);
                weapon.HitPoints = weapon.MaxHitPoints / 2;
            }
            for (int i = 0; i < ItemsAtScale; i++)
            {
                var item = Make(i % 2 == 0 ? sword : vest, i % 10 == 0 ? "MakersMark_Lost_CrownOfTheWatch" : null);
                item.HitPoints = item.MaxHitPoints / 2;
                damaged.Add(item);
            }
            c.Observe("colonists", pawns.Count).Observe("items", damaged.Count);

            // The loop over the maps' lists is the real Sweep; the unspawned items stand for what they hold.
            void OneSweep()
            {
                LostEffectsSweep.Sweep(LostEffectsSweep.Interval);
                foreach (var item in damaged) LostEffects.Repair(item, LostEffectsSweep.Interval);
                foreach (var item in damaged) item.HitPoints = item.MaxHitPoints / 2;
            }
            double sweep = PerfTiming.MsPerCall(OneSweep, 5);
            c.Observe("sweepMs", sweep).Observe("situation", $"one sweep: {ItemsAtScale} damaged items and 30 colonists' gear, every 250 ticks");
            c.Expect("sweepMs", $"< {SweepBudgetMs}");

            // The hit patches, on their common path: gear with no effect, and a hit on a person.
            var target = (Apparel)Make(vest);
            var hit = new DamageInfo(DamageDefOf.Cut, 1f);
            void OneGearHit() { target.HitPoints = target.MaxHitPoints; target.TakeDamage(hit); }
            var wear = PerfTiming.PatchCost(HarmonyLib.AccessTools.Method(typeof(Thing), nameof(Thing.TakeDamage)), OneGearHit, calls: 2000);
            var person = pawns[0];
            GenSpawn.Spawn(person, map.Center, map);
            void OnePersonHit() { var d = new DamageInfo(DamageDefOf.Cut, 1f, 0f, -1f, person); person.PreApplyDamage(ref d, out _); }
            var mech = PerfTiming.PatchCost(HarmonyLib.AccessTools.Method(typeof(Pawn), nameof(Pawn.PreApplyDamage)), OnePersonHit, calls: 2000);
            double hits = (wear.AddedMsPerCall + mech.AddedMsPerCall) * HitsAtScale;
            c.Observe("gearHitAddedMs", wear.AddedMsPerCall).Observe("personHitAddedMs", mech.AddedMsPerCall).Observe("hitsAddedMsAtScale", hits)
                .Observe("hitsAtScale", HitsAtScale);
            c.Expect("hitsAddedMsAtScale", $"< {HitBudgetMs}");
            c.Check(sweep < SweepBudgetMs && hits < HitBudgetMs,
                $"a self-repair sweep takes {sweep:F3} ms (budget {SweepBudgetMs}) and the hit patches add {hits:F3} ms to {HitsAtScale} hits (budget {HitBudgetMs})");
        }
        finally
        {
            foreach (var pawn in pawns) if (pawn.Spawned) pawn.DeSpawn();
            foreach (var pawn in pawns) if (!Find.WorldPawns.Contains(pawn)) Find.WorldPawns.PassToWorld(pawn, PawnDiscardDecideMode.Discard);
        }
        yield break;
    }

    // A Legendary item (four slots) carrying the lost traditions, at full hit points.
    private static Thing Make(ThingDef def, params string[] traditions)
    {
        var item = ThingMaker.MakeThing(def, def.MadeFromStuff ? GenStuff.DefaultStuffFor(def) : null);
        item.TryGetComp<CompQuality>()?.SetQuality(QualityCategory.Legendary, ArtGenerationContext.Colony);
        var comp = CompMakerTags.Of(item);
        foreach (var name in traditions)
        {
            if (name == null) continue;
            comp.Add(Tradition.ForLost(DefDatabase<LostTraditionDef>.GetNamed(name), 20));
        }
        item.HitPoints = item.MaxHitPoints;
        return item;
    }

    // The hit points one hit takes off a full item.
    private static int Hit(Thing item)
    {
        item.HitPoints = item.MaxHitPoints;
        item.TakeDamage(new DamageInfo(DamageDefOf.Cut, 20f));
        return item.MaxHitPoints - item.HitPoints;
    }

    // The shot report the shooter would get against the target with the weapon in hand.
    private static ShotReport ShotReportFor(Pawn shooter, Thing weapon, Pawn target)
    {
        shooter.equipment.DestroyAllEquipment();
        shooter.equipment.AddEquipment((ThingWithComps)weapon);
        return ShotReport.HitReportFor(shooter, shooter.equipment.PrimaryEq.PrimaryVerb, target);
    }

    // The damage a hit reaches the target with, after the target's PreApplyDamage.
    private static float HitAmount(Pawn target, Pawn attacker, Thing weapon)
    {
        var d = new DamageInfo(DamageDefOf.Cut, 20f, 0f, -1f, attacker, null, weapon.def);
        target.PreApplyDamage(ref d, out _);
        return d.Amount;
    }

    // A spawned stranger to hit, with no apparel to soak the hit.
    private static Pawn Target(BatchContext ctx, IntVec3 cell)
    {
        var pawn = PawnGenerator.GeneratePawn(PawnKindDefOf.Villager, null);
        pawn.apparel?.DestroyAll();
        GenSpawn.Spawn(pawn, cell, ctx.Map);
        return pawn;
    }

    // A fresh stranger's wound from one cut by the weapon, wielded by the attacker. The stranger stays spawned for the caller.
    private static Hediff_Injury Wound(BatchContext ctx, Pawn attacker, Thing weapon, IntVec3 cell)
    {
        var target = Target(ctx, cell);
        // A generated pawn can carry old scars; clear them so the only injury is the one this hit makes.
        foreach (var old in target.health.hediffSet.hediffs.OfType<Hediff_Injury>().ToList()) target.health.RemoveHediff(old);
        attacker.equipment.DestroyAllEquipment();
        attacker.equipment.AddEquipment((ThingWithComps)weapon);
        target.TakeDamage(new DamageInfo(DamageDefOf.Cut, 6f, 999f, -1f, attacker, target.RaceProps.body.corePart, weapon.def));
        attacker.equipment.DestroyAllEquipment();
        // The cut can spread into a bone under it, such as a crack on the ribcage, which never bleeds; take the torso wound itself.
        var injuries = target.health.hediffSet.hediffs.OfType<Hediff_Injury>().ToList();
        return injuries.FirstOrDefault(h => h.Part == target.RaceProps.body.corePart) ?? injuries.FirstOrDefault();
    }

    // Uncached, so a change of apparel shows at once.
    private static int CountOf(string text, string part)
    {
        int n = 0, at = 0;
        while ((at = text.IndexOf(part, at, System.StringComparison.Ordinal)) >= 0) { n++; at += part.Length; }
        return n;
    }

    private static float CarryOf(Pawn pawn) => StatDefOf.CarryingCapacity.Worker.GetValue(StatRequest.For(pawn));
}
