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
        Cover = P + "ignores-cover", Insect = P + "insectoid-damage", BigGame = P + "big-game-damage", Opening = P + "opening-shot",
        Heal = P + "faster-healing", Trade = P + "better-trade",
        Fire = P + "fireproof", Gas = P + "gas-immunity",
        Agony = P + "agony", Unease = P + "unease-toll", Unblink = P + "unblinking", Lifedrain = P + "lifedrain", Hunger = P + "hunger-toll", Marked = P + "marked", TollsOff = P + "tolls-off",
        Regrowth = P + "regrowth-and-pull", Shroud = P + "shroud-and-pull",
        Pain = P + "wounds-hurt-more", Panic = P + "psychic-panic",
        Deflect = P + "deflects-shots",
        Medic = P + "field-medic", Daze = P + "psychic-daze",
        Attune = P + "psychic-attunement", Ward = P + "psychic-ward",
        Merciful = P + "merciful", Calm = P + "hunted-animals-stay-calm", Sight = P + "clear-sight", Mind = P + "mindsight",
        Soothe = P + "soothe-aura", CalmMind = P + "calm-mind";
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
        new PlannedCase(Insect, Levels.Mechanical, "a wielded weapon with insectoid damage does 25% more to an insectoid, and no more to a person, a deer or a mechanoid"),
        new PlannedCase(BigGame, Levels.Mechanical, "a wielded weapon with big game damage does 35% more to a muffalo and a thrumbo (body size 2 and over), and no more to a deer, a person or a mechanoid; with animal damage as well, a muffalo takes both"),
        new PlannedCase(Opening, Levels.Mechanical, "a wielded weapon with opening shot does 30% more to a target with no injuries, the same hit after a wound does the usual damage, an old scar does not count as a wound, and an untagged weapon gets no bonus"),
        new PlannedCase(Calm, Levels.Mechanical, "a colonist holding a weapon with hunted-animals-rarely-turn-on-you has the stat's top hunting stealth and the stat's explanation names the tradition; with a wild animal's revenge chance forced to 1, a hit from that colonist is a fraction of the chance for an untagged pawn but not zero, and a hit from an untagged pawn turns it manhunter"),
        new PlannedCase(Friendly, Levels.Mechanical, "a shot from a weapon with shots-never-hit-allies cannot hit a colonist or a tamed animal and a blast does them no damage, while a pirate and a wild animal are still hit; a weapon without the effect hits all of them, and a blast still damages a wall"),
        new PlannedCase(Stagger, Levels.Mechanical, "a wounding hit from a wielded weapon with stagger staggers a person for 3 seconds and a thrumbo for a quarter of that, and the same hit from an untagged one does not; the staggering hit throws a Staggered mote once per 3 seconds"),
        new PlannedCase(Emp, Levels.Mechanical, "a wounding hit from a wielded weapon with EMP on hit stuns a mechanoid or a turret for about 2 seconds, a second hit during its adaptation does not stun it again, a person takes only the weapon's own damage and is not stunned, and the EMP hit triggers no other lost effect; an untagged weapon stuns nothing"),
        new PlannedCase(Merciful, Levels.Mechanical, "with the death-on-downed chance forced to 1, a hostile person downed by a wielded Merciful weapon stays alive and downed, the same hit from an untagged weapon kills it, the pawn's override chance is what it was before, and a hit that kills outright still kills"),
        new PlannedCase(Bleed, Levels.Mechanical, "a wound from a wielded weapon with bleeding is marked and bleeds 1.5 times as fast as unmarked; a wound from an untagged one is not marked"),
        new PlannedCase(Pain, Levels.Mechanical, "a wound from a wielded pistol with wounds-hurt-more has 1.5 times the pain of the same wound unmarked and a wound from an untagged pistol is not marked; a marked hit merging into an unmarked wound leaves the survivor marked for pain, and a bleeding hit does the same for bleed; both marks survive a save and load"),
        new PlannedCase(Cover, Levels.Mechanical, "against a target behind sandbags, a rifle with ignores cover has a shot report with no cover penalty and the hit chance of an open-ground shot, while the same rifle untagged keeps the penalty"),
        new PlannedCase(Deflect, Levels.Mechanical, "with the chance forced to 1, a bullet on a wearer with deflects shots is absorbed and a cut, a blast and a burn are not, and an unworn or untagged wearer is hit; at the shipped chance about 15% of bullets are absorbed, two pieces still give one chance, a deflected shot throws a mote once per 3 seconds, and the info card shows the effect"),
        new PlannedCase(Sight, Levels.Mechanical, "in foggy rain a wearer of clear sight has a shot report with a weather factor of 1 and the same pawn without it has the weather's penalty; blind smoke on the line of fire costs the wearer nothing; a negative darkness offset becomes 0 for the wearer and a positive one is unchanged"),
        new PlannedCase(Mind, Levels.Mechanical, "against a person behind sandbags in foggy rain, a rifle with mindsight has a shot report with no cover penalty, a weather factor of 1 and the hit chance of an open-ground shot, and the same rifle untagged keeps the penalties; against a mechanoid and a psychically deaf person in the same spot the report shows both penalties; blind smoke and a negative darkness offset are cleared for a person and kept for a mechanoid; the info card shows the effect"),
        new PlannedCase(Carry, Levels.Mechanical, "a colonist wearing apparel with more carrying has half again the carrying capacity stat and caravan capacity, an untagged twin changes neither, and both explanations say so"),
        new PlannedCase(Repair, Levels.Mechanical, "self-repairing gear mends while worn, while wielded and while it lies on the map, and the same gear without the effect does not"),
        new PlannedCase(Once, Levels.Mechanical, "two lost traditions with the same effect on one item give the effect once: one effect, one info card line, and the factor applied once"),
        new PlannedCase(OnePawn, Levels.Mechanical, "a pawn has an effect from its primary weapon or its worn apparel and not once both are gone; two worn pieces, or a weapon and a piece, with more carrying give x1.5, and each explanation shows the line once"),
        new PlannedCase(Dodge, Levels.Mechanical, "a colonist wielding a weapon with melee dodge has a higher MeleeDodgeChance than without, it adds a flat 12 points of dodge chance after the stat's curve, the same for a Melee 0 and a Melee 20 fighter, the explanation names the tradition, the bonus is gone the moment the weapon is unequipped, and a fighter who cannot move gains nothing"),
        new PlannedCase(Heal, Levels.Mechanical, "a colonist wearing clothing with faster healing has 1.5 times the InjuryHealingFactor and 1.1 times the ImmunityGainSpeed, each explanation names the tradition, an untagged shirt changes neither, and taking it off removes both"),
        new PlannedCase(Trade, Levels.Mechanical, "a colonist wearing clothing with better trade and recruiting has 1.25 times the NegotiationAbility, and TradePriceImprovement 1.25 times higher or at the game's cap, each explanation names the tradition, and taking it off removes both"),
        new PlannedCase(Fire, Levels.Mechanical, "a colonist wearing armour with fireproof has Flammability 0 and cannot have a fire attached, a fire already on them goes out, taking the armour off ends it, a flame hit from a weapon still wounds them, and the explanation names the tradition"),
        new PlannedCase(Gas, Levels.Mechanical, "a colonist wearing headgear with gas immunity has toxic environment resistance 1 and is not affected by gas exposure, rot stink gas does not raise their exposure while it does an unprotected colonist's, and taking the helmet off ends it"),
        new PlannedCase(Agony, Levels.Mechanical, "a wounding hit from a wielded weapon with Agony adds psychic pain to a person that grows with each hit up to +0.30 and no further, fades to nothing after about an hour, and adds none to a mechanoid or a person who feels no pain; an untagged weapon adds none", Fixtures.NeedsFlavour(LostFlavour.Void)),
        new PlannedCase(Unblink, Levels.Mechanical, "on the gear sweep a wearer of Unblinking makes an invisible hostile within 12 cells visible, leaves one beyond it and an invisible colonist beside the wearer hidden, and has one -3 Unease thought naming the headgear even while wielding an Agony weapon", Fixtures.NeedsFlavour(LostFlavour.Void)),
        new PlannedCase(Unease, Levels.Mechanical, "a colonist wielding an Agony weapon has one -3 Unease thought naming the weapon and no letter is sent; wearing a second item with the toll adds no second thought; unequipping everything ends it; the item's inspect line shows the toll's state", Fixtures.NeedsFlavour(LostFlavour.Void)),
        new PlannedCase(Panic, Levels.Mechanical, "the Dread Monoedge's chance is set in XML; with it forced to 1, a wounding hit from a wielded weapon with Psychic panic sends a hostile humanlike fleeing, who then leaves the map or recovers, and sends no mechanoid, psychically deaf pawn or pawn already in a mental state fleeing (that pawn keeps its own state); an untagged weapon sends none"),
        new PlannedCase(Lifedrain, Levels.Mechanical, "a wounding hit from a wielded fed Lifedrain weapon heals the wielder's wounds by about 20% of the damage dealt, a hungry one heals nothing, and an untagged weapon heals nothing", Fixtures.NeedsFlavour(LostFlavour.Void)),
        new PlannedCase(Hunger, Levels.Mechanical, "a new Lifedrain weapon starts fed with 10 days and says so on its inspect line; once its timer runs out it is Hungry and the wielder has one -3 thought naming it; a kill with it, of an animal, resets the timer to 10 days and ends the thought; the timer stays on the weapon when it changes wielder, is written with the tag, and no letter is sent", Fixtures.NeedsFlavour(LostFlavour.Void)),
        new PlannedCase(TollsOff, Levels.Mechanical, "with the Void tolls setting off a colonist wielding an Agony weapon has no Unease thought, an unfed Lifedrain weapon still heals, its card and inspect line show no toll, and a hungry timer reads fed; switching tolls back on restores the Unease thought and starts the hunger timer fresh at 10 days", Fixtures.NeedsFlavour(LostFlavour.Void)),
        new PlannedCase(Marked, Levels.Mechanical, "a wounding hit from a wielded fed Marked weapon marks a person, and a hit on them from another attacker then does 15% more while an unmarked twin takes the usual; a second hit restarts the 300-tick timer and leaves one mark with the same factor; a hungry weapon marks nothing and a kill with it feeds it so it marks again; an untagged weapon marks nothing, a mechanoid is marked, and the mark is written with its timer", Fixtures.NeedsFlavour(LostFlavour.Void)),
        new PlannedCase(Regrowth, Levels.Mechanical, "a colonist wearing Regrowth apparel has 3 times the injury healing factor, two pieces still 3 times and with Faster healing 4.5 times; after 10 days of wear one scar fades and a missing part stays; no withdrawal if the item is lost before 15 days of wear; once attached, more than a day without it gives one -5 thought for 3 days and no letter, and the attachment starts again from nothing; the state shows on the inspect line and survives a save and load, and a copied tag starts unattached", Fixtures.NeedsFlavour(LostFlavour.Void)),
        new PlannedCase(Shroud, Levels.Mechanical, "a colonist wearing Shroud apparel gets no in-darkness thought while one without it does, the dark speed penalty (StatPart_Glow) is off for the wearer and on for the other, unnatural darkness does not count the wearer as affected and ends a DarknessExposure hediff they already carry, two Shroud pieces change nothing more, and Pull builds attachment and gives the withdrawal as Regrowth's does", Fixtures.NeedsFlavour(LostFlavour.Void)),
        new PlannedCase(Medic, Levels.Mechanical, "a doctor wearing the effect tends a patient on the ground (and tends themselves out of bed) 0.10 better, never above the medicine's maximum, while a patient in a hospital bed, a null patient and an untagged doctor are unchanged"),
        new PlannedCase(Soothe, Levels.Mechanical, "a colonist near a Soothe aura wearer, and the wearer, has one +4 mood thought (scaled by psychic sensitivity) however many wearers are near; it ends when they move out of range or the item comes off, and a colonist far away never has it"),
        new PlannedCase(CalmMind, Levels.Mechanical, "a colonist wearing headgear with Calm mind has a MentalBreakThreshold 0.10 lower, the explanation names the tradition, an untagged helmet changes nothing, and taking it off restores the value"),
        new PlannedCase(Daze, Levels.Mechanical, "with the chance forced to 1, a wounding hit from a wielded weapon with psychic daze gives a person a daze that offsets consciousness by -0.25 without downing them, a second hit refreshes its timer and leaves one daze, it ends after 20 seconds and survives a save and load, and a mechanoid, a psychically deaf person and a hit from an untagged weapon get nothing; the chance is 0.15 times psychic sensitivity"),
        new PlannedCase(Attune, Levels.Mechanical, "a colonist wearing headgear with psychic attunement has 0.25 more PsychicSensitivity, a second attuned piece adds nothing, the explanation names the tradition once, taking them off restores the old value, and a psychically deaf wearer stays at none"),
        new PlannedCase(Ward, Levels.Mechanical, "a colonist wearing armour with psychic ward has no psychic drone thought while an unwarded colonist under the same drone has one, the ward does not lower their psychic sensitivity, they cannot be dazed (immune, chance 0, a forced daze does nothing), a psychic shock added to them lasts half as long as on an unwarded colonist, and taking the armour off ends all of it"),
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
                c.Step(explanation.Contains("Legendary tradition"), "the stat's explanation names the tradition");
                c.Step(strangerStealth < 0.9999f, "a pawn without the weapon is not made fully stealthy");
                var calm = PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind, null));
                GenSpawn.Spawn(calm, area.CenterCell + new IntVec3(3, 0, 0), map);
                float calmChance = PawnUtility.GetManhunterOnDamageChance(calm, colonist);
                c.Observe("revenge chance from the wielder", calmChance);
                calm.Destroy();
                colonist.equipment.DestroyAllEquipment();
                var angry = PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind, null));
                GenSpawn.Spawn(angry, area.CenterCell + new IntVec3(3, 0, 0), map);
                float angryChance = PawnUtility.GetManhunterOnDamageChance(angry, stranger);
                angry.TakeDamage(new DamageInfo(DamageDefOf.Cut, 5f, 0f, -1f, stranger));
                c.Observe("revenge chance from another pawn", angryChance);
                c.Observe("angry state", $"spawned {angry.Spawned} dead {angry.Dead} faction {angry.Faction?.def.defName ?? "none"} hp {angry.health.summaryHealth.SummaryHealthPercent} animal {angry.IsAnimal} instigator faction {stranger.Faction?.def.defName ?? "none"} state {angry.MentalStateDef?.defName ?? "none"}");
                c.Step(angryChance > 0.5f && angry.InMentalState, "a hit from another pawn turns the animal manhunter");
                c.Step(calmChance > 0.0001f && calmChance < angryChance * 0.5f, "the wielder's stealth cuts the revenge chance to a fraction but does not remove it");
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
            var c = ctx.Begin(Insect);
            var scarab = PawnGenerator.GeneratePawn(new PawnGenerationRequest(DefDatabase<PawnKindDef>.GetNamed("Megascarab"), null));
            var deer = PawnGenerator.GeneratePawn(new PawnGenerationRequest(DefDatabase<PawnKindDef>.GetNamed("Deer"), null));
            var kind = DefDatabase<PawnKindDef>.AllDefsListForReading.FirstOrDefault(k => k.RaceProps.IsMechanoid && k.defName == "Mech_Lancer")
                ?? DefDatabase<PawnKindDef>.AllDefsListForReading.FirstOrDefault(k => k.RaceProps.IsMechanoid);
            if (!Kit.Require(ctx, Insect, (kind != null, "the game has a mechanoid kind"), (scarab.RaceProps.Insect, "a megascarab is an insect"))) yield break;
            var mech = PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind, Faction.OfMechanoids));
            var tagged = Make(sword, "MakersMark_Lost_HivecleanerCharge");
            var plain = Make(sword);
            colonist.equipment.AddEquipment((ThingWithComps)tagged);
            float insect = HitAmount(scarab, colonist, tagged), onDeer = HitAmount(deer, colonist, tagged), onMech = HitAmount(mech, colonist, tagged), onPerson = HitAmount(colonist, colonist, tagged);
            colonist.equipment.DestroyAllEquipment();
            colonist.equipment.AddEquipment((ThingWithComps)plain);
            float without = HitAmount(scarab, colonist, plain);
            c.Observe("on an insect", insect).Observe("untagged on an insect", without).Observe("on a deer", onDeer).Observe("on a mechanoid", onMech).Observe("on a person", onPerson);
            c.Step(without > 0f && System.Math.Abs(insect / without - 1.25f) < 0.01f, "a hit from the weapon with insectoid damage does 1.25 times the damage of the untagged one to an insectoid");
            c.Step(System.Math.Abs(onDeer - without) < 0.01f && System.Math.Abs(onMech - without) < 0.01f && System.Math.Abs(onPerson - without) < 0.01f, "a hit on a deer, a mechanoid or a person is not boosted");
            colonist.equipment.DestroyAllEquipment();
            scarab.Destroy();
            deer.Destroy();
            mech.Destroy();
            c.Conclude();
        }

        {
            var c = ctx.Begin(BigGame);
            var rifle = DefDatabase<ThingDef>.GetNamed("Gun_BoltActionRifle");
            var muffalo = PawnGenerator.GeneratePawn(new PawnGenerationRequest(DefDatabase<PawnKindDef>.GetNamed("Muffalo"), null));
            var thrumbo = PawnGenerator.GeneratePawn(new PawnGenerationRequest(DefDatabase<PawnKindDef>.GetNamed("Thrumbo"), null));
            var deer = PawnGenerator.GeneratePawn(new PawnGenerationRequest(DefDatabase<PawnKindDef>.GetNamed("Deer"), null));
            var kind = DefDatabase<PawnKindDef>.AllDefsListForReading.FirstOrDefault(k => k.RaceProps.IsMechanoid && k.defName == "Mech_Lancer")
                ?? DefDatabase<PawnKindDef>.AllDefsListForReading.FirstOrDefault(k => k.RaceProps.IsMechanoid);
            if (!Kit.Require(ctx, BigGame, (kind != null, "the game has a mechanoid kind"), (muffalo.BodySize >= 2f && deer.BodySize < 2f, "an adult muffalo is size 2 or more and a deer is under 2"))) yield break;
            var mech = PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind, Faction.OfMechanoids));
            var tagged = Make(rifle, "MakersMark_Lost_MegafaunaBore");
            // No tradition gives animal damage now, so lend it to Windwright for the stacked hit and put the def back.
            var windwright = DefDatabase<LostTraditionDef>.GetNamed("MakersMark_Lost_WindwrightDraw");
            var lentEffect = windwright.lostEffect;
            windwright.lostEffect = LostEffect.AnimalDamage;
            var both = Make(rifle, "MakersMark_Lost_MegafaunaBore", "MakersMark_Lost_WindwrightDraw");
            var plain = Make(rifle);
            colonist.equipment.AddEquipment((ThingWithComps)plain);
            float usualMuffalo = HitAmount(muffalo, colonist, plain), usualThrumbo = HitAmount(thrumbo, colonist, plain), usualDeer = HitAmount(deer, colonist, plain);
            colonist.equipment.DestroyAllEquipment();
            colonist.equipment.AddEquipment((ThingWithComps)tagged);
            float onMuffalo = HitAmount(muffalo, colonist, tagged), onThrumbo = HitAmount(thrumbo, colonist, tagged), onDeer = HitAmount(deer, colonist, tagged),
                onMech = HitAmount(mech, colonist, tagged), onPerson = HitAmount(colonist, colonist, tagged);
            colonist.equipment.DestroyAllEquipment();
            colonist.equipment.AddEquipment((ThingWithComps)both);
            float stacked = HitAmount(muffalo, colonist, both);
            windwright.lostEffect = lentEffect;
            colonist.equipment.DestroyAllEquipment();
            c.Observe("muffalo size", muffalo.BodySize).Observe("deer size", deer.BodySize).Observe("on a muffalo (usual / with)", $"{usualMuffalo} / {onMuffalo}")
             .Observe("on a thrumbo (usual / with)", $"{usualThrumbo} / {onThrumbo}").Observe("on a deer (usual / with)", $"{usualDeer} / {onDeer}").Observe("stacked on a muffalo", stacked);
            c.Step(usualMuffalo > 0f && System.Math.Abs(onMuffalo / usualMuffalo - 1.35f) < 0.01f, "a hit on a muffalo does 1.35 times the usual damage");
            c.Step(usualThrumbo > 0f && System.Math.Abs(onThrumbo / usualThrumbo - 1.35f) < 0.01f, "a hit on a thrumbo does 1.35 times the usual damage");
            c.Step(System.Math.Abs(onDeer - usualDeer) < 0.01f, "a hit on a deer is not boosted");
            c.Step(System.Math.Abs(onMech - usualMuffalo) < 0.01f && System.Math.Abs(onPerson - usualMuffalo) < 0.01f, "a hit on a mechanoid or a person is not boosted");
            c.Step(usualMuffalo > 0f && System.Math.Abs(stacked / usualMuffalo - 1.35f * 1.25f) < 0.01f, "with animal damage too, a muffalo takes both bonuses: 1.35 times 1.25");
            muffalo.Destroy();
            thrumbo.Destroy();
            deer.Destroy();
            mech.Destroy();
            c.Conclude();
        }

        {
            var c = ctx.Begin(Opening);
            var bow = DefDatabase<ThingDef>.GetNamed("Bow_Short");
            var tagged = Make(bow, "MakersMark_Lost_MarksmansFirstDraw");
            var plain = Make(bow);
            var target = Target(ctx, area.CenterCell + new IntVec3(2, 0, -2));
            foreach (var old in target.health.hediffSet.hediffs.OfType<Hediff_Injury>().ToList()) target.health.RemoveHediff(old);
            colonist.equipment.AddEquipment((ThingWithComps)plain);
            float usual = HitAmount(target, colonist, plain);
            colonist.equipment.DestroyAllEquipment();
            colonist.equipment.AddEquipment((ThingWithComps)tagged);
            float unhurt = HitAmount(target, colonist, tagged);
            // A scar is a permanent injury: it is not a wound the target still has.
            var scar = HediffMaker.MakeHediff(HediffDefOf.Cut, target, target.RaceProps.body.corePart);
            scar.TryGetComp<HediffComp_GetsPermanent>().IsPermanent = true;
            scar.Severity = 1f;
            target.health.AddHediff(scar);
            float scarred = HitAmount(target, colonist, tagged);
            c.Observe("scar permanent", ((Hediff_Injury)scar).IsPermanent());
            target.TakeDamage(new DamageInfo(DamageDefOf.Cut, 3f, 0f, -1f, colonist, null, bow));
            float wounded = HitAmount(target, colonist, tagged);
            colonist.equipment.DestroyAllEquipment();
            c.Observe("usual", usual).Observe("unhurt with the effect", unhurt).Observe("scarred", scarred).Observe("wounded", wounded);
            c.Step(usual > 0f && System.Math.Abs(unhurt / usual - 1.3f) < 0.01f, "a hit on an unhurt target does 1.3 times the usual damage");
            c.Step(System.Math.Abs(scarred / usual - 1.3f) < 0.01f, "a target with only an old scar still counts as unhurt");
            c.Step(System.Math.Abs(wounded - usual) < 0.01f, "a hit on a wounded target does the usual damage");
            target.Destroy();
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
            foreach (var t in targets) if (!t.Item2.Destroyed) t.Item2.Destroy(); // the blasts can kill the unprotected ones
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
            // A random target with a gene or trait that makes it unstaggerable would make the sizes below meaningless: draw another.
            for (int tries = 0; tries < 8 && target.GetStatValue(StatDefOf.StaggerDurationFactor) <= 0f; tries++)
            {
                target.Destroy();
                target = Target(ctx, area.CenterCell + new IntVec3(2, 0, 2));
            }
            var staggering = Make(sword, "MakersMark_Lost_QuietSidearmPattern");
            // The mote needs the viewed map and the camera on the pawn.
            if (Find.CurrentMap != map) Current.Game.CurrentMap = map;
            Find.CameraDriver.JumpToCurrentMapLoc(target.Position);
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
            // The staggering hit threw the Staggered mote, so its cooldown runs for this target; the untagged hit started none.
            int now = Find.TickManager.TicksGame;
            c.Step(!LostEffectsSweep.TryStartMote(target.thingIDNumber, LostEffect.Stagger, now), "the staggering hit threw the Staggered mote and started its cooldown");
            c.Step(LostEffectsSweep.TryStartMote(target.thingIDNumber, LostEffect.Stagger, now + LostEffects.MoteCooldownTicks), "after the cooldown another Staggered mote is allowed");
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

            // A turret is a machine too: the same hit stuns it, and a plain weapon does not.
            var turretDef = DefDatabase<ThingDef>.GetNamedSilentFail("Turret_MiniTurret");
            if (turretDef != null)
            {
                var turret = (Building_Turret)ThingMaker.MakeThing(turretDef, GenStuff.DefaultStuffFor(turretDef));
                turret.SetFaction(Faction.OfMechanoids);
                GenSpawn.Spawn(turret, area.CenterCell + new IntVec3(0, 0, -3), map);
                var stunner = turret.GetComp<CompStunnable>()?.StunHandler;
                var turretPlainSword = Make(sword);
                var turretEmpSword = Make(sword, "MakersMark_Lost_HullBreakerCadence");
                colonist.equipment.DestroyAllEquipment();
                colonist.equipment.AddEquipment((ThingWithComps)turretPlainSword);
                turret.TakeDamage(new DamageInfo(DamageDefOf.Cut, 3f, 999f, -1f, colonist, null, turretPlainSword.def));
                int turretPlain = stunner?.StunTicksLeft ?? -1;
                colonist.equipment.DestroyAllEquipment();
                colonist.equipment.AddEquipment((ThingWithComps)turretEmpSword);
                turret.TakeDamage(new DamageInfo(DamageDefOf.Cut, 3f, 999f, -1f, colonist, null, turretEmpSword.def));
                int turretStun = stunner?.StunTicksLeft ?? -1;
                c.Observe("turret stun after an untagged hit", turretPlain).Observe("turret stun after a hit with EMP on hit", turretStun);
                c.Step(stunner != null && turretPlain == 0, "an untagged hit does not stun a turret");
                c.Step(turretStun > 0 && System.Math.Abs(turretStun - LostEffects.EmpStunTicks) <= 10, "a hit from the weapon stuns a turret for about 2 seconds");
                colonist.equipment.DestroyAllEquipment();
                turret.Destroy();
            }
            else c.Step(false, "the game has the mini turret");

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
            var c = ctx.Begin(Pain);
            var pistolDef = DefDatabase<ThingDef>.GetNamed("Gun_Revolver");
            var plainWound = Wound(ctx, colonist, Make(pistolDef), area.CenterCell + new IntVec3(-2, 0, 3));
            var wound = Wound(ctx, colonist, Make(pistolDef, "MakersMark_Lost_InterrogatorsLoad"), area.CenterCell + new IntVec3(-3, 0, 3));
            var plainMark = plainWound?.TryGetComp<HediffComp_LostBleed>();
            var mark = wound?.TryGetComp<HediffComp_LostBleed>();
            c.Step(plainMark != null && !plainMark.painful, "a wound from the untagged pistol is not marked for pain");
            c.Step(mark != null && mark.painful && !mark.boosted, "a wound from the pistol with wounds-hurt-more is marked for pain and not for bleed");
            if (mark != null)
            {
                float pain = wound.PainOffset;
                mark.painful = false;
                float unmarked = wound.PainOffset;
                mark.painful = true;
                wound.pawn.health.hediffSet.DirtyCache();
                c.Observe("pain", pain).Observe("same wound unmarked", unmarked);
                c.Step(unmarked > 0f && System.Math.Abs(pain / unmarked - LostEffects.WoundPainFactor) < 0.01f, "the marked wound gives 1.5 times the pain of the same wound unmarked");
                float injuryPain = wound.pawn.health.hediffSet.hediffs.Sum(h => h.PainOffset);
                // The total also adds the pawn's own gene and trait pain, so compare it with and without the mark rather than against a sum.
                float markedTotal = wound.pawn.health.hediffSet.PainTotal;
                mark.painful = false;
                wound.pawn.health.hediffSet.DirtyCache();
                float unmarkedTotal = wound.pawn.health.hediffSet.PainTotal;
                mark.painful = true;
                wound.pawn.health.hediffSet.DirtyCache();
                c.Observe("pain total marked / unmarked", markedTotal + " / " + unmarkedTotal);
                c.Step(markedTotal > unmarkedTotal || markedTotal >= 0.999f, "the pawn's total pain reads the marked wound");
            }

            // A marked hit folded into an unmarked wound on the same part (a burn's wound can merge; a cut's cannot): the survivor takes the marks, for pain and for bleed.
            foreach (var (label, weapon) in new[] { ("pain", Make(pistolDef, "MakersMark_Lost_InterrogatorsLoad")), ("bleed", Make(sword, "MakersMark_Lost_LastFoundryEdge")) })
            {
                var victim = Target(ctx, area.CenterCell + new IntVec3(-4, 0, 3));
                foreach (var old in victim.health.hediffSet.hediffs.OfType<Hediff_Injury>().ToList()) victim.health.RemoveHediff(old);
                var body = victim.RaceProps.body.corePart;
                victim.TakeDamage(new DamageInfo(DamageDefOf.Burn, 4f, 999f, -1f, colonist, body, sword));
                int before = victim.health.hediffSet.hediffs.OfType<Hediff_Injury>().Count(h => h.Part == body);
                colonist.equipment.DestroyAllEquipment();
                colonist.equipment.AddEquipment((ThingWithComps)weapon);
                victim.TakeDamage(new DamageInfo(DamageDefOf.Burn, 4f, 999f, -1f, colonist, body, weapon.def));
                colonist.equipment.DestroyAllEquipment();
                var onBody = victim.health.hediffSet.hediffs.OfType<Hediff_Injury>().Where(h => h.Part == body).ToList();
                var marks = onBody.Select(h => h.TryGetComp<HediffComp_LostBleed>()).Where(m => m != null).ToList();
                c.Observe("merge " + label, $"wounds on the torso {before} then {onBody.Count}: " + string.Join(", ", onBody.Select(h => h.def.defName + " " + h.Severity + (h.IsTended() ? " tended" : "") + (h.IsPermanent() ? " permanent" : ""))));
                c.Step(onBody.Count == 1 && before == 1, label + ": the second hit merged into the first wound, leaving one");
                c.Step(marks.Count == 1 && (label == "pain" ? marks[0].painful : marks[0].boosted), label + ": the surviving wound is marked");
                if (label == "pain" && onBody.Count == 1)
                {
                    float rate = onBody[0].PainOffset;
                    marks[0].painful = false;
                    c.Step(rate > 0f && System.Math.Abs(rate / onBody[0].PainOffset - LostEffects.WoundPainFactor) < 0.01f, "the merged wound gives 1.5 times its unmarked pain");
                    marks[0].painful = true;
                }

                // Save and load the wound: both marks come back.
                if (onBody.Count == 1)
                {
                    marks[0].painful = true;
                    marks[0].boosted = true;
                    string path = System.IO.Path.Combine(GenFilePaths.SaveDataFolderPath, "MakersMarkTest-wound.xml");
                    Scribe.saver.InitSaving(path, "savegame");
                    Hediff toSave = onBody[0];
                    Scribe_Deep.Look(ref toSave, "wound");
                    Scribe.saver.FinalizeSaving();
                    Hediff loaded = null;
                    Scribe.loader.InitLoading(path);
                    Scribe_Deep.Look(ref loaded, "wound");
                    Scribe.loader.FinalizeLoading();
                    System.IO.File.Delete(path);
                    var loadedMark = loaded?.TryGetComp<HediffComp_LostBleed>();
                    c.Step(loadedMark != null && loadedMark.painful && loadedMark.boosted, label + ": a saved and loaded wound keeps both marks");
                }
                victim.Destroy();
            }
            wound?.pawn.Destroy();
            plainWound?.pawn.Destroy();
            colonist.equipment.DestroyAllEquipment();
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
            var c = ctx.Begin(Deflect);
            var facet = (Apparel)Make(vest, "MakersMark_Lost_GlancingFacetStandard");
            var facet2 = (Apparel)Make(DefDatabase<ThingDef>.GetNamed("Apparel_CowboyHat"), "MakersMark_Lost_GlancingFacetStandard");
            c.Step(LostEffects.Has(facet, LostEffect.DeflectsShots), "the tradition's apparel has the effect");
            bool Absorbs(DamageDef def, float pen = 0f)
            {
                var d = new DamageInfo(def, 10f, pen, -1f, null);
                colonist.PreApplyDamage(ref d, out bool absorbed);
                return absorbed;
            }
            float chance = LostEffects.DeflectChance;
            try
            {
                LostEffects.DeflectChance = 1f;
                c.Step(!Absorbs(DamageDefOf.Bullet), "a bare colonist is hit by a bullet");
                colonist.apparel.Wear(Make(vest) as Apparel, false);
                c.Step(!Absorbs(DamageDefOf.Bullet), "a colonist in untagged armour is hit by a bullet");
                colonist.apparel.DestroyAll();
                colonist.apparel.Wear(facet, false);
                c.Step(Absorbs(DamageDefOf.Bullet), "with the chance at 1, a bullet is absorbed");
                c.Step(!Absorbs(DamageDefOf.Cut), "a melee cut is not absorbed");
                c.Step(!Absorbs(DamageDefOf.Bomb), "a blast is not absorbed");
                c.Step(!Absorbs(DamageDefOf.Flame), "fire damage is not absorbed");
                // One roll per hit: with the chance at 0.5, two pieces absorb as often as one.
                LostEffects.DeflectChance = 0.5f;
                int one = 0, two = 0;
                for (int i = 0; i < 2000; i++) if (Absorbs(DamageDefOf.Bullet)) one++;
                colonist.apparel.Wear(facet2, false);
                for (int i = 0; i < 2000; i++) if (Absorbs(DamageDefOf.Bullet)) two++;
                c.Observe("absorbed of 2000 at 50%, one piece / two pieces", one + " / " + two);
                c.Step(one > 900 && one < 1100 && two > 900 && two < 1100, "two deflecting pieces still give one 50% chance, not 75%");
                colonist.apparel.Remove(facet2);
            }
            finally
            {
                LostEffects.DeflectChance = chance;
            }
            int hits = 0;
            for (int i = 0; i < 4000; i++) if (Absorbs(DamageDefOf.Bullet)) hits++;
            c.Observe("shipped chance", chance).Observe("absorbed of 4000 bullets", hits);
            c.Step(chance == 0.15f && hits > 4000 * 0.12f && hits < 4000 * 0.18f, "at the shipped chance about 15% of bullets do nothing");

            // The mote: thrown once, then held back for 3 seconds, and not for a pawn that is not spawned.
            // The mote needs the viewed map and the camera on the pawn.
            if (Find.CurrentMap != map) Current.Game.CurrentMap = map;
            Find.CameraDriver.JumpToCurrentMapLoc(colonist.Position);
            // The absorbed bullets above already threw this mote and started its cooldown; move the clock past it.
            Find.TickManager.DebugSetTicksGame(Find.TickManager.TicksGame + LostEffects.MoteCooldownTicks + 1);
            int tick = Find.TickManager.TicksGame;
            bool first = LostEffects.ShowLanded(colonist, LostEffect.DeflectsShots);
            bool again = LostEffects.ShowLanded(colonist, LostEffect.DeflectsShots);
            c.Observe("mote first / immediately again", first + " / " + again);
            c.Step(first && !again, "a deflected shot throws one mote and the next within the cooldown none");
            c.Step(LostEffectsSweep.TryStartMote(colonist.thingIDNumber, LostEffect.DeflectsShots, tick + LostEffects.MoteCooldownTicks), "after the cooldown another mote is allowed");
            var stranger = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, Faction.OfPlayer);
            c.Step(!LostEffects.ShowLanded(stranger, LostEffect.DeflectsShots), "a pawn that is not spawned shows no mote");
            c.Step(Fixtures.Line(Fixtures.Card(facet), "Deflects shots") == "15% of shots do nothing", "the info card shows \"Deflects shots: 15% of shots do nothing\"");
            colonist.apparel.DestroyAll();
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
            var c = ctx.Begin(Mind);
            var rifleDef = DefDatabase<ThingDef>.GetNamed("Gun_BoltActionRifle");
            var sandbags = DefDatabase<ThingDef>.GetNamed("Sandbags");
            var spot = area.CenterCell + new IntVec3(-4, 0, 0);
            var person = PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist, null));
            var deaf = PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist, null));
            var deafTrait = DefDatabase<TraitDef>.GetNamed("PsychicSensitivity");
            foreach (var old in person.story.traits.allTraits.Where(t => t.def == deafTrait).ToList()) person.story.traits.RemoveTrait(old); // the person must have a mind
            foreach (var old in deaf.story.traits.allTraits.Where(t => t.def == deafTrait).ToList()) deaf.story.traits.RemoveTrait(old);
            deaf.story.traits.GainTrait(new Trait(deafTrait, -2));
            var machineKind = DefDatabase<PawnKindDef>.AllDefsListForReading.FirstOrDefault(k => k.RaceProps.IsMechanoid && k.race != null && k.race.race.baseBodySize <= 2f && k.race.race.body != null);
            var machine = PawnGenerator.GeneratePawn(new PawnGenerationRequest(machineKind, null));
            c.Observe("psychic sensitivity person / deaf / mechanoid", $"{person.GetStatValue(StatDefOf.PsychicSensitivity)} / {deaf.GetStatValue(StatDefOf.PsychicSensitivity)} / {machine.GetStatValue(StatDefOf.PsychicSensitivity)}");
            c.Step(LostEffects.HasMind(person) && !LostEffects.HasMind(deaf) && !LostEffects.HasMind(machine) && !LostEffects.HasMind(null), "a person has a mind, a psychically deaf person, a mechanoid and no target do not");
            var wm = map.weatherManager;
            var oldWeather = wm.curWeather;
            var wall = ThingMaker.MakeThing(sandbags, sandbags.MadeFromStuff ? GenStuff.DefaultStuffFor(sandbags) : null);
            wall.SetFaction(Faction.OfPlayer);
            GenSpawn.Spawn(wall, area.CenterCell + new IntVec3(-3, 0, 0), map);
            var weatherOf = HarmonyLib.AccessTools.StructFieldRefAccess<ShotReport, float>("factorFromWeather");
            var gasOf = HarmonyLib.AccessTools.StructFieldRefAccess<ShotReport, float>("factorFromCoveringGas");
            var darkOf = HarmonyLib.AccessTools.StructFieldRefAccess<ShotReport, float>("offsetFromDarkness");
            var seer = "MakersMark_Archotech_MindseekerRifle";
            var results = new System.Collections.Generic.Dictionary<string, (ShotReport open, ShotReport plain, ShotReport tagged)>();
            foreach (var (name, target) in new[] { ("person", person), ("deaf", deaf), ("mechanoid", machine) })
            {
                GenSpawn.Spawn(target, spot, map);
                wall.DeSpawn();
                wm.curWeather = DefDatabase<WeatherDef>.GetNamed("FoggyRain");
                var open = ShotReportFor(colonist, Make(rifleDef), target);
                GenSpawn.Spawn(wall, area.CenterCell + new IntVec3(-3, 0, 0), map);
                var plain = ShotReportFor(colonist, Make(rifleDef), target);
                var tagged = ShotReportFor(colonist, Make(rifleDef, seer), target);
                wm.curWeather = oldWeather;
                results[name] = (open, plain, tagged);
                c.Observe(name + " pass cover / weather factor, plain", $"{plain.PassCoverChance} / {weatherOf(ref plain)}")
                 .Observe(name + " pass cover / weather factor, with mindsight", $"{tagged.PassCoverChance} / {weatherOf(ref tagged)}");
                target.DeSpawn();
            }
            var p = results["person"];
            c.Step(p.plain.PassCoverChance < 1f && weatherOf(ref p.plain) < 1f, "the untagged rifle shows cover and weather penalties against a person behind sandbags in fog");
            c.Step(p.tagged.PassCoverChance >= 1f && weatherOf(ref p.tagged) >= 1f, "with mindsight the report against a person has no cover or weather penalty");
            c.Step(System.Math.Abs(p.tagged.TotalEstimatedHitChance - p.open.TotalEstimatedHitChance) < 0.0001f || p.tagged.TotalEstimatedHitChance > p.plain.TotalEstimatedHitChance, "with mindsight the hit chance is the open-ground one, or better than the untagged one");
            foreach (var name in new[] { "deaf", "mechanoid" })
            {
                var r = results[name];
                c.Step(r.tagged.PassCoverChance < 1f && weatherOf(ref r.tagged) < 1f, name + ": the report keeps both the cover and the weather penalty");
                c.Step(System.Math.Abs(r.tagged.PassCoverChance - r.plain.PassCoverChance) < 0.0001f && weatherOf(ref r.tagged) == weatherOf(ref r.plain), name + ": the tagged report equals the untagged one");
            }
            // Smoke and darkness: reports built by hand, as for clear sight.
            ShotReport Hand(float gas, float dark) { var r = default(ShotReport); weatherOf(ref r) = 0.5f; gasOf(ref r) = gas; darkOf(ref r) = dark; return r; }
            var gun = Make(rifleDef, seer);
            var plainGun = Make(rifleDef);
            var smokeMind = Hand(0.7f, -0.2f);
            var smokeMachine = Hand(0.7f, -0.2f);
            var smokePlain = Hand(0.7f, -0.2f);
            Patch_ShotReport_HitReportFor.Adjust(gun, ref smokeMind, colonist, person);
            Patch_ShotReport_HitReportFor.Adjust(gun, ref smokeMachine, colonist, machine);
            Patch_ShotReport_HitReportFor.Adjust(plainGun, ref smokePlain, colonist, person);
            c.Step(gasOf(ref smokeMind) == 1f && darkOf(ref smokeMind) == 0f && weatherOf(ref smokeMind) == 1f, "blind smoke and a negative darkness offset are cleared for a person");
            c.Step(gasOf(ref smokeMachine) == 0.7f && darkOf(ref smokeMachine) == -0.2f && gasOf(ref smokePlain) == 0.7f, "they stay for a mechanoid and for an untagged rifle");
            var card = Fixtures.Card(gun);
            c.Step(Fixtures.Line(card, "Mindsight") != null, "the info card shows Mindsight");
            wall.Destroy();
            wm.curWeather = oldWeather;
            person.Destroy(); deaf.Destroy(); machine.Destroy();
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
            c.Step(breakdown.Contains("Legendary tradition: X1.5") && sb.ToString().Contains("Legendary tradition: X1.5"), "both explanations list the lost tradition's factor");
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
            c.Step(CountOf(breakdown, "Legendary tradition: X1.5") == 1 && CountOf(sb.ToString(), "Legendary tradition: X1.5") == 1, "each explanation shows the lost tradition line once");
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
            // A fighter who is capable of violence: the random colonist may be unable to fight, and then its Melee level is fixed at 0.
            var fighter = Kit.Worker(ctx, area.CenterCell + new IntVec3(2, 0, -2), WorkTypeDefOf.Hunting, SkillDefOf.Melee);
            var stat = StatDefOf.MeleeDodgeChance;
            // The effect is flat, so it must add the same 12 points to a weak and to a skilled fighter; pin both Melee levels and put it back after.
            var meleeSkill = fighter.skills.GetSkill(SkillDefOf.Melee);
            int oldMelee = meleeSkill.Level;
            var gains = new System.Collections.Generic.List<float>();
            string explanation = "";
            bool plainUnchanged = true, removedOk = true;
            foreach (int level in new[] { 0, 20 })
            {
                meleeSkill.Level = level;
                float bare = fighter.GetStatValue(stat, true, 0);
                fighter.equipment.AddEquipment((ThingWithComps)Make(sword));
                plainUnchanged &= System.Math.Abs(fighter.GetStatValue(stat, true, 0) - bare) < 0.0001f;
                fighter.equipment.DestroyAllEquipment();
                fighter.equipment.AddEquipment((ThingWithComps)Make(sword, "MakersMark_Lost_DuellistsMeasure"));
                float withEffect = fighter.GetStatValue(stat, true, 0);
                explanation = stat.Worker.GetExplanationFull(StatRequest.For(fighter), stat.toStringNumberSense, withEffect);
                fighter.equipment.DestroyAllEquipment();
                removedOk &= System.Math.Abs(fighter.GetStatValue(stat, true, 0) - bare) < 0.0001f && !LostEffects.OnPawn(fighter, LostEffect.MeleeDodge);
                c.Observe($"melee {level}: dodge bare / with the effect", $"{bare} / {withEffect}");
                gains.Add(withEffect - bare);
            }
            meleeSkill.Level = oldMelee;
            // A fighter who cannot move at all must not gain the 12 points. Vanilla usually gives them 0, but not always: a random colonist
            // with a dodge bonus of their own kept 0.04, so compare with the bare value rather than with 0.
            var legHediffs = new System.Collections.Generic.List<Hediff>();
            foreach (var leg in fighter.RaceProps.body.GetPartsWithTag(BodyPartTagDefOf.MovingLimbCore).ToList())
                legHediffs.Add(HediffMaker.MakeHediff(HediffDefOf.MissingBodyPart, fighter, leg));
            foreach (var h in legHediffs) fighter.health.AddHediff(h, null, null, null);
            float immobileBare = fighter.GetStatValue(stat, true, 0);
            fighter.equipment.AddEquipment((ThingWithComps)Make(sword, "MakersMark_Lost_DuellistsMeasure"));
            float immobileWith = fighter.GetStatValue(stat, true, 0);
            fighter.equipment.DestroyAllEquipment();
            foreach (var h in legHediffs) fighter.health.RemoveHediff(h);
            c.Observe("immobile fighter: dodge bare / with the effect", $"{immobileBare} / {immobileWith}");
            c.Step(System.Math.Abs(immobileWith - immobileBare) < 0.0001f, "a fighter who cannot move gains nothing from the effect");
            c.Observe("fighter",$"downed {fighter.Downed} dead {fighter.Dead} moving {fighter.health.capacities.GetLevel(PawnCapacityDefOf.Moving)} awake {fighter.Awake()} stat disabled {stat.Worker.IsDisabledFor(fighter)}");
            c.Step(plainUnchanged, "an untagged sword changes nothing");
            c.Step(System.Math.Abs(gains[0] - 0.12f) < 0.001f, "a weak fighter (Melee 0) gains 12 points of dodge chance");
            c.Step(System.Math.Abs(gains[1] - 0.12f) < 0.001f, "a skilled fighter (Melee 20) gains the same 12 points");
            c.Step(explanation.Contains("Duellist's Measure"), "the explanation names the tradition");
            c.Step(removedOk, "unequipping the weapon removes the bonus at once");
            c.Conclude();
        }

        {
            var c = ctx.Begin(Fire);
            var stat = StatDefOf.Flammability;
            colonist.apparel.DestroyAll();
            float bare = colonist.GetStatValue(stat);
            var plate = (Apparel)Make(vest, "MakersMark_Lost_SlagwalkerPlate");
            colonist.apparel.Wear(plate, false);
            float worn = colonist.GetStatValue(stat);
            string explanation = stat.Worker.GetExplanationFull(StatRequest.For(colonist), stat.toStringNumberSense, worn);
            colonist.TryAttachFire(0.5f, null);
            bool attached = colonist.HasAttachment(ThingDefOf.Fire);
            colonist.apparel.Remove(plate);
            float removed = colonist.GetStatValue(stat);
            colonist.TryAttachFire(0.5f, null);
            var fire = (Fire)colonist.GetAttachment(ThingDefOf.Fire);
            bool burnsWithout = fire != null;
            colonist.apparel.Wear(plate, false);
            yield return Wait.Ticks(200);
            bool fireOut = fire == null || fire.Destroyed;
            float before = colonist.health.hediffSet.hediffs.OfType<Hediff_Injury>().Sum(h => h.Severity); // a wound can merge into an existing one, so the count would not move
            colonist.TakeDamage(new DamageInfo(DamageDefOf.Flame, 5f, 999f, -1f, null, null, null));
            float after = colonist.health.hediffSet.hediffs.OfType<Hediff_Injury>().Sum(h => h.Severity);
            colonist.apparel.Remove(plate);
            c.Observe("flammability bare / worn / removed", $"{bare} / {worn} / {removed}");
            c.Step(bare > 0.01f && worn == 0f && System.Math.Abs(removed - bare) < 0.0001f, "the plate sets Flammability to 0 and taking it off restores " + bare);
            c.Step(!attached, "no fire attaches to a colonist wearing the plate");
            c.Step(burnsWithout, "a fire attaches to the same colonist without it");
            c.Step(fireOut, "a fire already on the colonist goes out once they put the plate on");
            c.Step(after > before, "a direct flame hit still wounds a colonist wearing the plate");
            c.Step(explanation.Contains("Slagwalker Plate"), "the explanation names the tradition");
            colonist.health.RemoveAllHediffs();
            c.Conclude();
        }

        {
            var c = ctx.Begin(Gas);
            var stat = StatDefOf.ToxicEnvironmentResistance;
            colonist.apparel.DestroyAll();
            var helmetDef = DefDatabase<ThingDef>.GetNamed("Apparel_SimpleHelmet");
            var hood = (Apparel)Make(helmetDef, "MakersMark_Lost_FalloutWardensHood");
            var plain = GenerateOther(map, area.CenterCell + new IntVec3(3, 0, 0));
            float bare = colonist.GetStatValue(stat);
            bool bareAffected = GasUtility.IsAffectedByExposure(colonist);
            colonist.apparel.Wear(hood, false);
            float worn = colonist.GetStatValue(stat);
            bool wornAffected = GasUtility.IsAffectedByExposure(colonist);
            string explanation = stat.Worker.GetExplanationFull(StatRequest.For(colonist), stat.toStringNumberSense, worn);
            GasUtility.AddGas(area.CenterCell, map, GasType.RotStink, 255);
            GasUtility.AddGas(plain.Position, map, GasType.RotStink, 255);
            colonist.health.AddHediff(HediffDefOf.LungRotExposure);
            plain.health.AddHediff(HediffDefOf.LungRotExposure);
            yield return Wait.Ticks(600);
            float protectedSeverity = colonist.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.LungRotExposure)?.Severity ?? 0f;
            float plainSeverity = plain.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.LungRotExposure)?.Severity ?? 0f;
            colonist.apparel.Remove(hood);
            float removed = colonist.GetStatValue(stat);
            c.Observe("resistance bare / worn / removed", $"{bare} / {worn} / {removed}");
            c.Observe("rot stink severity protected / unprotected", $"{protectedSeverity} / {plainSeverity}");
            c.Step(worn == 1f && removed == bare, "the hood sets toxic environment resistance to 1 and taking it off restores " + bare);
            c.Step(bareAffected && !wornAffected, "the colonist is affected by gas exposure bare and not with the hood");
            c.Step(plainSeverity > 0.001f && protectedSeverity <= 0.001f, "rot stink raises an unprotected colonist's exposure and leaves the protected one's at its start");
            c.Step(explanation.Contains("Fallout Warden's Hood"), "the explanation names the tradition");
            plain.Destroy();
            colonist.health.RemoveAllHediffs();
            c.Conclude();
        }

        {
            var c = ctx.Begin(Medic);
            var patient = Kit.Worker(ctx, area.CenterCell + new IntVec3(1, 0, 1), WorkTypeDefOf.Doctor);
            float Quality(Pawn doctor, Pawn p, float max) => TendUtility.CalculateBaseTendQuality(doctor, p, 1f, max);
            float plain = Quality(colonist, patient, 2f), nullPatient = Quality(colonist, null, 2f);
            var rig = (Apparel)Make(vest, "MakersMark_Lost_StretcherBearersRig");
            colonist.apparel.Wear(rig, false);
            float ground = Quality(colonist, patient, 2f), self = Quality(colonist, colonist, 2f), selfPlain;
            float capped = Quality(colonist, patient, plain + 0.04f), nullWith = Quality(colonist, null, 2f);
            colonist.apparel.Remove(rig);
            selfPlain = Quality(colonist, colonist, 2f);
            c.Observe("untagged / null patient / on the ground / capped / self", $"{plain} / {nullPatient} / {ground} / {capped} / {self}");
            c.Step(plain > 0f && System.Math.Abs(ground - (plain + 0.10f)) < 0.0001f, "a patient on the ground is tended 0.10 better with the effect");
            c.Step(System.Math.Abs(capped - (plain + 0.04f)) < 0.0001f, "the quality never goes above the medicine's maximum");
            c.Step(System.Math.Abs(self - (selfPlain + 0.10f)) < 0.0001f, "self-tending out of bed gets the bonus");
            c.Step(System.Math.Abs(nullWith - nullPatient) < 0.0001f, "a null patient (the debug tables) is left alone");

            // Earlier cases leave wandering pawns about; clear the bed's footprint of any that stand there.
            var bedCell = area.CenterCell + new IntVec3(-3, 0, 2);
            foreach (var cell in new[] { bedCell, bedCell + new IntVec3(0, 0, 1) })
                foreach (var stray in map.thingGrid.ThingsListAt(cell).OfType<Pawn>().ToList())
                {
                    if (stray == colonist || stray == patient) { stray.Position = area.CenterCell + new IntVec3(4, 0, -4); stray.Notify_Teleported(false, true); }
                    else stray.Destroy();
                }
            foreach (var spot in new[] { area.CenterCell + new IntVec3(-3, 0, 2), area.CenterCell + new IntVec3(-3, 0, 3) })
                foreach (var litter in spot.GetThingList(map).Where(t => t.def.category == ThingCategory.Item).ToList()) litter.Destroy(); // a stray item would block the bed
            var bed = Kit.Place(ctx, "HospitalBed", area.CenterCell + new IntVec3(-3, 0, 2), Rot4.North);
            // Stand the patient on the bed so the lay-down job starts at once instead of walking there.
            // A tired patient stays lying; a rested one gets up at once and would not count as in the bed.
            if (patient.needs?.rest != null) patient.needs.rest.CurLevel = 0.05f;
            patient.Position = bed.Position;
            patient.Notify_Teleported(false, true);
            // A real lay-down job ends at once in the test map, so hold the patient with a long wait and mark the posture the game reads for a bed.
            var layJob = JobMaker.MakeJob(JobDefOf.Wait, 5000);
            patient.jobs.StartJob(layJob, Verse.AI.JobCondition.InterruptForced);
            yield return Wait.Ticks(2);
            patient.jobs.posture = PawnPosture.LayingInBed;
            yield return Wait.Ticks(2);
            bool inBed = patient.CurrentBed() == bed;
            float bedPlain = Quality(colonist, patient, 2f);
            colonist.apparel.Wear(rig, false);
            float bedWith = Quality(colonist, patient, 2f);
            colonist.apparel.Remove(rig);
            c.Observe("in a hospital bed untagged / with the effect", $"{bedPlain} / {bedWith}");
            c.Observe("patient job / bed / position / bed position", $"{patient.CurJobDef?.defName} / {patient.CurrentBed()?.def.defName} / {patient.Position} / {bed.Position}");
            c.Step(inBed, "the patient is lying in the hospital bed");
            c.Step(bedPlain > plain && System.Math.Abs(bedWith - bedPlain) < 0.0001f, "a patient in a bed is tended exactly as before, with no bonus from the effect");
            patient.jobs.EndCurrentJob(Verse.AI.JobCondition.InterruptForced);
            bed.Destroy();
            patient.Destroy();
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
            var c = ctx.Begin(Heal);
            var shirt = DefDatabase<ThingDef>.GetNamed("Apparel_BasicShirt");
            var healing = DefDatabase<StatDef>.GetNamed("InjuryHealingFactor");
            var immunity = DefDatabase<StatDef>.GetNamed("ImmunityGainSpeed");
            float bareHeal = colonist.GetStatValue(healing), bareImmune = colonist.GetStatValue(immunity);
            var plainShirt = (Apparel)Make(shirt);
            colonist.apparel.Wear(plainShirt, false);
            float plainHeal = colonist.GetStatValue(healing), plainImmune = colonist.GetStatValue(immunity);
            colonist.apparel.Remove(plainShirt);
            var linen = (Apparel)Make(shirt, "MakersMark_Lost_DesertHospitalLinen");
            colonist.apparel.Wear(linen, false);
            float linenHeal = colonist.GetStatValue(healing), linenImmune = colonist.GetStatValue(immunity);
            string healText = healing.Worker.GetExplanationFull(StatRequest.For(colonist), healing.toStringNumberSense, linenHeal);
            string immuneText = immunity.Worker.GetExplanationFull(StatRequest.For(colonist), immunity.toStringNumberSense, linenImmune);
            colonist.apparel.Remove(linen);
            float offHeal = colonist.GetStatValue(healing), offImmune = colonist.GetStatValue(immunity);
            c.Observe("healing factor bare / plain / linen / off", $"{bareHeal} / {plainHeal} / {linenHeal} / {offHeal}")
             .Observe("immunity gain speed bare / plain / linen / off", $"{bareImmune} / {plainImmune} / {linenImmune} / {offImmune}");
            c.Step(bareHeal > 0f && bareImmune > 0f, "the colonist has healing and immunity stats to scale");
            c.Step(System.Math.Abs(plainHeal - bareHeal) < 0.0001f && System.Math.Abs(plainImmune - bareImmune) < 0.0001f, "an untagged shirt changes neither stat");
            c.Step(System.Math.Abs(linenHeal / bareHeal - 1.5f) < 0.01f, "the linen multiplies the injury healing factor by 1.5");
            c.Step(System.Math.Abs(linenImmune / bareImmune - 1.1f) < 0.01f, "the linen multiplies the immunity gain speed by 1.1");
            c.Step(healText.Contains("Desert Hospital Linen") && immuneText.Contains("Desert Hospital Linen"), "both explanations name the tradition");
            c.Step(System.Math.Abs(offHeal - bareHeal) < 0.0001f && System.Math.Abs(offImmune - bareImmune) < 0.0001f, "taking the linen off removes both bonuses");
            c.Conclude();
        }

        if (ctx.Applies(Agony))
        {
            var c = ctx.Begin(Agony);
            var gun = DefDatabase<ThingDef>.GetNamed("Gun_Revolver");
            var agonyGun = Make(gun, "MakersMark_Void_WhisperingSidearm");
            var plainGun = Make(gun);
            var agonyDef = LostVoidDefOf.MakersMark_LostAgony;
            if (!Kit.Require(ctx, Agony, (agonyDef != null, "the agony hediff loads with Anomaly"))) yield break;
            var target = Target(ctx, area.CenterCell + new IntVec3(2, 0, 2));
            DamageInfo Shot() => new DamageInfo(DamageDefOf.Bullet, 3f, 999f, -1f, colonist, null, gun);
            colonist.equipment.DestroyAllEquipment();
            colonist.equipment.AddEquipment((ThingWithComps)plainGun);
            target.TakeDamage(Shot());
            c.Step(target.health.hediffSet.GetFirstHediffOfDef(agonyDef) == null, "an untagged weapon adds no agony");
            colonist.equipment.DestroyAllEquipment();
            colonist.equipment.AddEquipment((ThingWithComps)agonyGun);
            target.TakeDamage(Shot());
            var pain = target.health.hediffSet.GetFirstHediffOfDef(agonyDef);
            float one = pain?.PainOffset ?? 0f;
            c.Observe("pain after one hit", one);
            c.Step(pain != null && one > 0.04f && one < 0.06f, "one hit adds about +0.05 pain");
            target.TakeDamage(Shot());
            float two = pain.PainOffset;
            c.Step(two > one, "a second hit adds more pain: " + two);
            // A shot at a random part can fail to wound (a part already gone, a pawn that went down), so keep firing until the stack is full, then past it.
            for (int i = 0; i < 40 && (pain.PainOffset < LostEffects.AgonyPainCap - 0.0001f || i < 12); i++)
            {
                if (target.Dead || !target.Spawned) break;
                target.TakeDamage(Shot());
                // Keep the target alive: a few stray hits to the head or torso would otherwise kill it and stop the stacking.
                foreach (var wound in target.health.hediffSet.hediffs.OfType<Hediff_Injury>().ToList()) target.health.RemoveHediff(wound);
            }
            float capped = pain.PainOffset;
            c.Observe("pain after twelve hits", capped);
            c.Step(System.Math.Abs(capped - 0.3f) < 0.001f, "pain stops at +0.30 however many hits");
            // About an hour of ticks at one stack fades it to nothing: 24 severity a day is a full stack an hour.
            pain.Severity = 0.1667f;
            // The game ticks hediffs in intervals; 13 intervals of 200 ticks is 2600 ticks.
            for (int i = 0; i < 13; i++) { pain.TickInterval(200); pain.PostTickInterval(200); }
            c.Step(pain.Severity <= 0.001f, "the pain fades to nothing in about an hour: severity " + pain.Severity);
            if (!target.Destroyed) target.Destroy(); // the repeated hits can kill a pawn, and the game then destroys it itself

            var kind = DefDatabase<PawnKindDef>.AllDefsListForReading.FirstOrDefault(k => k.RaceProps.IsMechanoid && k.defName == "Mech_Lancer")
                ?? DefDatabase<PawnKindDef>.AllDefsListForReading.FirstOrDefault(k => k.RaceProps.IsMechanoid);
            if (!Kit.Require(ctx, Agony, (kind != null, "the game has a mechanoid kind"), (Faction.OfMechanoids != null, "the mechanoid faction exists"))) yield break;
            var mech = PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind, Faction.OfMechanoids));
            GenSpawn.Spawn(mech, area.CenterCell + new IntVec3(3, 0, 0), map);
            mech.TakeDamage(Shot());
            c.Step(mech.health.hediffSet.GetFirstHediffOfDef(agonyDef) == null, "a mechanoid takes no agony");
            if (!mech.Destroyed) mech.Destroy(); // the repeated hits can kill a pawn, and the game then destroys it itself

            var numb = Target(ctx, area.CenterCell + new IntVec3(-2, 0, 2));
            HealthUtility.AdjustSeverity(numb, DefDatabase<HediffDef>.GetNamed("Anesthetic"), 0.9f);
            numb.TakeDamage(Shot());
            c.Step(numb.health.hediffSet.GetFirstHediffOfDef(agonyDef) == null, "a sedated pawn who feels no pain takes no agony");
            if (!numb.Destroyed) numb.Destroy(); // the repeated hits can kill a pawn, and the game then destroys it itself
            colonist.equipment.DestroyAllEquipment();
            c.Conclude();
        }

        {
            var c = ctx.Begin(Daze);
            var rifleDef = DefDatabase<ThingDef>.GetNamed("Gun_BoltActionRifle");
            var dazeRifle = Make(rifleDef, "MakersMark_Archotech_HaloedMarksman");
            var plainRifle = Make(rifleDef);
            var dazeDef = LostArchotechDefOf.MakersMark_LostDaze;
            var settings = LostDaze.Settings;
            if (!Kit.Require(ctx, Daze, (dazeDef != null && settings != null, "the daze hediff and its settings load"))) yield break;
            float shipped = settings.chance;
            DamageInfo Shot() => new DamageInfo(DamageDefOf.Bullet, 3f, 999f, -1f, colonist, null, rifleDef);
            var target = Target(ctx, area.CenterCell + new IntVec3(2, 0, 2));
            target.story.traits.allTraits.Clear();
            target.GetStatValue(StatDefOf.PsychicSensitivity, true, 0);
            c.Step(System.Math.Abs(shipped - 0.15f) < 0.0001f, "the shipped chance is 0.15");
            c.Step(System.Math.Abs(LostDaze.ChanceFor(target) - 0.15f * target.GetStatValue(StatDefOf.PsychicSensitivity, true, 0)) < 0.0001f, "a person's chance is 0.15 times their psychic sensitivity");
            settings.chance = 1f;
            try
            {
                c.Step(LostDaze.ChanceFor(target) > 0.99f * target.GetStatValue(StatDefOf.PsychicSensitivity), "with the chance set to 1 a person's chance is their sensitivity");
                // The same pawn at 1 sensitivity would be a sure daze; make it so for the rolls below.
                colonist.equipment.DestroyAllEquipment();
                colonist.equipment.AddEquipment((ThingWithComps)plainRifle);
                target.TakeDamage(Shot());
                c.Step(target.health.hediffSet.GetFirstHediffOfDef(dazeDef) == null, "an untagged weapon gives no daze");
                colonist.equipment.DestroyAllEquipment();
                colonist.equipment.AddEquipment((ThingWithComps)dazeRifle);
                float conscious = target.health.capacities.GetLevel(PawnCapacityDefOf.Consciousness);
                for (int i = 0; i < 8 && target.health.hediffSet.GetFirstHediffOfDef(dazeDef) == null; i++) target.TakeDamage(Shot());
                var daze = target.health.hediffSet.GetFirstHediffOfDef(dazeDef);
                c.Step(daze != null, "a hit with the weapon dazes a person with psychic sensitivity");
                if (daze != null)
                {
                    target.health.capacities.Notify_CapacityLevelsDirty();
                    float after = target.health.capacities.GetLevel(PawnCapacityDefOf.Consciousness);
                    c.Observe("consciousness before / after", $"{conscious} / {after}");
                    c.Step(after < conscious - 0.2f && after > 0.3f && !target.Downed, "consciousness drops about 0.25 and the person stays standing");
                    var timer = daze.TryGetComp<HediffComp_Disappears>();
                    c.Step(timer != null && timer.ticksToDisappear > 1100 && timer.ticksToDisappear <= 1200, "the daze lasts about 20 seconds");
                    timer.ticksToDisappear = 100;
                    target.TakeDamage(Shot());
                    c.Step(target.health.hediffSet.hediffs.Count(h => h.def == dazeDef) == 1, "a second hit leaves one daze");
                    c.Step(timer.ticksToDisappear > 1100, "a second hit refreshes the timer: " + timer.ticksToDisappear);

                    string path = System.IO.Path.Combine(GenFilePaths.SaveDataFolderPath, "MakersMarkTest-daze.xml");
                    Scribe.saver.InitSaving(path, "savegame");
                    Hediff toSave = daze;
                    Scribe_Deep.Look(ref toSave, "daze");
                    Scribe.saver.FinalizeSaving();
                    Hediff loaded = null;
                    Scribe.loader.InitLoading(path);
                    Scribe_Deep.Look(ref loaded, "daze");
                    Scribe.loader.FinalizeLoading();
                    System.IO.File.Delete(path);
                    var loadedTimer = loaded?.TryGetComp<HediffComp_Disappears>();
                    c.Step(loaded != null && loaded.def == dazeDef && loadedTimer != null && loadedTimer.ticksToDisappear == timer.ticksToDisappear, "a saved and loaded daze keeps its timer");

                    for (int i = 0; i < 1300; i++) daze.PostTick(); // the disappear comp counts down in PostTick, not in the interval tick
                    c.Observe("timer left / should remove", $"{timer.ticksToDisappear} / {daze.ShouldRemove}");
                    c.Step(daze.ShouldRemove, "the daze ends after its time");
                }
                target.Destroy();

                var kind = DefDatabase<PawnKindDef>.AllDefsListForReading.FirstOrDefault(k => k.RaceProps.IsMechanoid && k.defName == "Mech_Lancer")
                    ?? DefDatabase<PawnKindDef>.AllDefsListForReading.FirstOrDefault(k => k.RaceProps.IsMechanoid);
                if (!Kit.Require(ctx, Daze, (kind != null, "the game has a mechanoid kind"), (Faction.OfMechanoids != null, "the mechanoid faction exists"))) yield break;
                var mech = PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind, Faction.OfMechanoids));
                GenSpawn.Spawn(mech, area.CenterCell + new IntVec3(3, 0, 0), map);
                for (int i = 0; i < 5; i++) mech.TakeDamage(Shot());
                c.Step(mech.health.hediffSet.GetFirstHediffOfDef(dazeDef) == null, "a mechanoid is never dazed");
                mech.Destroy();

                var deaf = Target(ctx, area.CenterCell + new IntVec3(-2, 0, 2));
                var deafTrait = DefDatabase<TraitDef>.GetNamed("PsychicSensitivity");
                deaf.story.traits.allTraits.Clear();
                deaf.GetStatValue(StatDefOf.PsychicSensitivity, true, 0);
                c.Step(!LostDaze.Immune(deaf), "a person with normal psychic sensitivity is not immune");
                deaf.story.traits.GainTrait(new Trait(deafTrait, -2, true));
                deaf.GetStatValue(StatDefOf.PsychicSensitivity, true, 0);
                c.Observe("deaf sensitivity", deaf.GetStatValue(StatDefOf.PsychicSensitivity, true, 0));
                c.Step(LostDaze.Immune(deaf) && LostDaze.ChanceFor(deaf) == 0f, "a psychically deaf person is immune");
                deaf.Destroy();
            }
            finally { settings.chance = shipped; }
            colonist.equipment.DestroyAllEquipment();
            c.Conclude();
        }

        {
            var c = ctx.Begin(Attune);
            var sensitivity = StatDefOf.PsychicSensitivity;
            var hat = DefDatabase<ThingDef>.GetNamed("Apparel_CowboyHat");
            var shirt = DefDatabase<ThingDef>.GetNamed("Apparel_BasicShirt");
            colonist.apparel.DestroyAll();
            colonist.story.traits.allTraits.Clear();
            float bare = colonist.GetStatValue(sensitivity, true, 0);
            c.Observe("bare sensitivity", bare);
            c.Step(bare > 0f, "the colonist has psychic sensitivity to start with");
            colonist.apparel.Wear((Apparel)Make(hat, "MakersMark_Archotech_ResonantCirclet"), false);
            float one = colonist.GetStatValue(sensitivity, true, 0);
            c.Observe("with one piece", one);
            c.Step(System.Math.Abs(one - (bare + 0.25f)) < 0.001f, "one attuned piece raises psychic sensitivity by 0.25");
            colonist.apparel.Wear((Apparel)Make(shirt, "MakersMark_Archotech_ResonantCirclet"), false);
            float two = colonist.GetStatValue(sensitivity, true, 0);
            c.Step(System.Math.Abs(two - one) < 0.001f, "a second attuned piece adds nothing");
            string text = sensitivity.Worker.GetExplanationFull(StatRequest.For(colonist), sensitivity.toStringNumberSense, two);
            c.Step(text.Contains("Resonant Circlet") && System.Text.RegularExpressions.Regex.Matches(text, "Resonant Circlet").Count == 1, "the explanation names the tradition once");
            colonist.apparel.DestroyAll();
            c.Step(System.Math.Abs(colonist.GetStatValue(sensitivity, true, 0) - bare) < 0.001f, "taking the pieces off restores the old value");
            colonist.story.traits.GainTrait(new Trait(DefDatabase<TraitDef>.GetNamed("PsychicSensitivity"), -2, true));
            float deafBare = colonist.GetStatValue(sensitivity, true, 0);
            colonist.apparel.Wear((Apparel)Make(hat, "MakersMark_Archotech_ResonantCirclet"), false);
            float deafWorn = colonist.GetStatValue(sensitivity, true, 0);
            c.Observe("deaf bare / worn", deafBare + " / " + deafWorn);
            c.Step(deafBare <= 0f && deafWorn <= 0f, "a psychically deaf wearer stays at no sensitivity");
            colonist.apparel.DestroyAll();
            colonist.story.traits.allTraits.Clear();
            colonist.GetStatValue(sensitivity, true, 0);
            c.Conclude();
        }

        {
            var c = ctx.Begin(Ward);
            var sensitivity = StatDefOf.PsychicSensitivity;
            colonist.apparel.DestroyAll();
            colonist.story.traits.allTraits.Clear();
            var other = Target(ctx, area.CenterCell + new IntVec3(-3, 0, 1));
            other.story.traits.allTraits.Clear();
            var droneThought = DefDatabase<ThoughtDef>.GetNamed("PsychicDrone");
            var condition = (GameCondition_PsychicEmanation)GameConditionMaker.MakeCondition(GameConditionDefOf.PsychicDrone, 60000);
            condition.gender = colonist.gender;
            condition.level = PsychicDroneLevel.BadMedium;
            var otherCondition = (GameCondition_PsychicEmanation)GameConditionMaker.MakeCondition(GameConditionDefOf.PsychicDrone, 60000);
            otherCondition.gender = other.gender;
            otherCondition.level = PsychicDroneLevel.BadMedium;
            map.gameConditionManager.RegisterCondition(condition);
            if (otherCondition.gender != condition.gender) map.gameConditionManager.RegisterCondition(otherCondition);
            try
            {
                bool Droned(Pawn p) => droneThought.Worker.CurrentState(p).Active;
                c.Step(Droned(colonist) && Droned(other), "under the drone both colonists get the drone thought");
                float bare = colonist.GetStatValue(sensitivity, true, 0);
                colonist.apparel.Wear((Apparel)Make(vest, "MakersMark_Archotech_WardedCarapace"), false);
                c.Step(!Droned(colonist), "a ward wearer gets no drone thought");
                c.Step(Droned(other), "an unwarded colonist under the same drone still gets it");
                c.Step(System.Math.Abs(colonist.GetStatValue(sensitivity, true, 0) - bare) < 0.001f, "the ward leaves psychic sensitivity alone");

                c.Step(LostDaze.Immune(colonist) && LostDaze.ChanceFor(colonist) == 0f, "a ward wearer is immune to daze with no chance of it");
                c.Step(!LostDaze.Daze(colonist) && colonist.health.hediffSet.GetFirstHediffOfDef(LostArchotechDefOf.MakersMark_LostDaze) == null, "a forced daze does nothing to a ward wearer");
                c.Step(!LostDaze.Immune(other), "an unwarded colonist is not immune to daze");

                var shockDef = HediffDefOf.PsychicShock;
                int Shock(Pawn p)
                {
                    var shock = HediffMaker.MakeHediff(shockDef, p);
                    p.health.AddHediff(shock);
                    return shock.TryGetComp<HediffComp_Disappears>().ticksToDisappear;
                }
                int plainShock = Shock(other), wardShock = Shock(colonist);
                c.Observe("shock ticks plain / ward", plainShock + " / " + wardShock);
                c.Step(plainShock == 7500, "a psychic shock on an unwarded colonist lasts 7500 ticks");
                c.Step(wardShock == 3750, "a psychic shock on a ward wearer lasts half as long");

                colonist.apparel.DestroyAll();
                c.Step(Droned(colonist) && !LostDaze.Immune(colonist), "taking the armour off brings back the drone thought and the daze");
                c.Step(Shock(colonist) == 7500, "and a shock lasts its full time again");
            }
            finally
            {
                condition.End();
                if (otherCondition.gender != condition.gender) otherCondition.End(); // only registered when the genders differ
                colonist.apparel.DestroyAll();
                other.Destroy();
            }
            c.Conclude();
        }

        {
            var c = ctx.Begin(Panic);
            var monoedge = DefDatabase<LostTraditionDef>.GetNamed("MakersMark_Archotech_DreadMonoedge");
            float shipped = monoedge.panicChance;
            c.Observe("shipped chance", shipped);
            c.Step(shipped > 0f && shipped <= 0.2f, "the def's chance is set in XML and small");
            var hushed = DefDatabase<LostTraditionDef>.GetNamed("MakersMark_Archotech_HushedSidearm");
            c.Step(hushed.category == GearCategory.Pistol && hushed.panicChance > 0f && hushed.panicChance < shipped, "the Hushed Sidearm carries its own lower chance than the Dread Monoedge");
            var pirates = Faction.OfPirates ?? Find.FactionManager.AllFactionsListForReading.FirstOrDefault(f => f.HostileTo(Faction.OfPlayer) && !f.def.hidden && f.def.humanlikeFaction);
            if (pirates == null)
            {
                // The test world may have no raiders at all: make one hostile faction for the case.
                pirates = FactionGenerator.NewGeneratedFaction(new FactionGeneratorParms(FactionDefOf.Pirate));
                Find.FactionManager.Add(pirates);
            }
            var deafTrait = DefDatabase<TraitDef>.GetNamed("PsychicSensitivity");
            colonist.equipment.DestroyAllEquipment();
            DamageInfo Cut(Pawn t, ThingDef weapon) => new DamageInfo(DamageDefOf.Cut, 6f, 999f, -1f, colonist, t.RaceProps.body.corePart, weapon);
            Pawn Raider(IntVec3 cell)
            {
                var raider = PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate, pirates);
                raider.apparel?.DestroyAll();
                foreach (var old in raider.story.traits.allTraits.Where(t => t.def.defName == "PsychicSensitivity").ToList()) raider.story.traits.RemoveTrait(old); // a random raider may be psychically deaf
                GenSpawn.Spawn(raider, cell, map);
                return raider;
            }
            if (!Kit.Require(ctx, Panic, (pirates != null, "the pirate faction exists"))) yield break;
            monoedge.panicChance = 1f;
            Pawn pirate = null, bystander = null;
            try
            {
                colonist.equipment.AddEquipment((ThingWithComps)Make(sword));
                var untagged = Raider(area.CenterCell + new IntVec3(2, 0, 2));
                untagged.TakeDamage(Cut(untagged, sword));
                c.Step(!untagged.InMentalState, "an untagged weapon sends nobody fleeing");
                untagged.Destroy();

                colonist.equipment.DestroyAllEquipment();
                colonist.equipment.AddEquipment((ThingWithComps)Make(sword, "MakersMark_Archotech_DreadMonoedge"));
                pirate = Raider(area.CenterCell + new IntVec3(2, 0, 2));
                pirate.TakeDamage(Cut(pirate, sword));
                c.Step(pirate.MentalStateDef == MentalStateDefOf.PanicFlee, "a wounding hit from the Dread Monoedge sends a hostile raider fleeing: " + pirate.MentalStateDef?.defName);

                bystander = Raider(area.CenterCell + new IntVec3(-2, 0, 2));
                bystander.mindState.mentalStateHandler.TryStartMentalState(MentalStateDefOf.Wander_Sad, null, true);
                var before = bystander.MentalStateDef;
                bystander.TakeDamage(Cut(bystander, sword));
                c.Step(before == MentalStateDefOf.Wander_Sad && bystander.MentalStateDef == before, "a pawn already in a mental state keeps it and is given no second one: " + bystander.MentalStateDef?.defName);
                bystander.Destroy();
                bystander = null;

                var deaf = Raider(area.CenterCell + new IntVec3(-2, 0, -2));
                foreach (var old in deaf.story.traits.allTraits.Where(t => t.def == deafTrait).ToList()) deaf.story.traits.RemoveTrait(old);
                deaf.story.traits.GainTrait(new Trait(deafTrait, -2));
                float deafSensitivity = deaf.GetStatValue(StatDefOf.PsychicSensitivity);
                c.Observe("psychically deaf sensitivity", deafSensitivity);
                if (!Kit.Require(ctx, Panic, (deafSensitivity <= 0f, "the deaf trait gives zero psychic sensitivity"))) yield break;
                deaf.TakeDamage(Cut(deaf, sword));
                c.Step(!deaf.InMentalState, "a psychically deaf pawn is not sent fleeing");
                deaf.Destroy();

                var kind = DefDatabase<PawnKindDef>.AllDefsListForReading.FirstOrDefault(k => k.RaceProps.IsMechanoid && k.defName == "Mech_Lancer")
                    ?? DefDatabase<PawnKindDef>.AllDefsListForReading.FirstOrDefault(k => k.RaceProps.IsMechanoid);
                if (!Kit.Require(ctx, Panic, (kind != null, "the game has a mechanoid kind"), (Faction.OfMechanoids != null, "the mechanoid faction exists"))) yield break;
                var mech = PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind, Faction.OfMechanoids));
                GenSpawn.Spawn(mech, area.CenterCell + new IntVec3(3, 0, 0), map);
                mech.TakeDamage(Cut(mech, sword));
                c.Step(!mech.InMentalState, "a mechanoid is not sent fleeing");
                mech.Destroy();
            }
            finally
            {
                monoedge.panicChance = shipped;
                colonist.equipment.DestroyAllEquipment();
                if (bystander != null && !bystander.Destroyed) bystander.Destroy();
            }

            // The fleeing raider heads for the map edge: it either leaves or recovers, with no errors logged.
            yield return Wait.Ticks(1500);
            bool gone = pirate.Destroyed || !pirate.Spawned || pirate.MapHeld != map;
            c.Observe("raider after 1500 ticks", gone ? "left the map" : "on the map, state " + (pirate.MentalStateDef?.defName ?? "none"));
            c.Step(gone || pirate.MentalStateDef != MentalStateDefOf.PanicFlee, "the fleeing raider has left the map or recovered");
            if (!pirate.Destroyed && pirate.Spawned) pirate.Destroy();
            c.Conclude();
        }

        {
            var c = ctx.Begin(Trade);
            // A pawn who can do social work: the random colonist may have Social disabled, which zeroes the trade price stat.
            var trader = Kit.Worker(ctx, area.CenterCell + new IntVec3(3, 0, -2), WorkTypeDefOf.Warden, SkillDefOf.Social);
            var shirt = DefDatabase<ThingDef>.GetNamed("Apparel_BasicShirt");
            var negotiation = DefDatabase<StatDef>.GetNamed("NegotiationAbility");
            var price = DefDatabase<StatDef>.GetNamed("TradePriceImprovement");
            var social = trader.skills.GetSkill(SkillDefOf.Social);
            int savedLevel = social.Level;
            social.Level = 14;
            float bareNegotiation = trader.GetStatValue(negotiation, true, 0), barePrice = trader.GetStatValue(price, true, 0);
            var mantle = (Apparel)Make(shirt, "MakersMark_Lost_EnvoysMantle");
            trader.apparel.Wear(mantle, false);
            float mantleNegotiation = trader.GetStatValue(negotiation, true, 0), mantlePrice = trader.GetStatValue(price, true, 0);
            string negotiationText = negotiation.Worker.GetExplanationFull(StatRequest.For(trader), negotiation.toStringNumberSense, mantleNegotiation);
            string priceText = price.Worker.GetExplanationFull(StatRequest.For(trader), price.toStringNumberSense, mantlePrice);
            trader.apparel.Remove(mantle);
            float offNegotiation = trader.GetStatValue(negotiation, true, 0), offPrice = trader.GetStatValue(price, true, 0);
            social.Level = savedLevel;
            c.Observe("negotiation bare / mantle / off", $"{bareNegotiation} / {mantleNegotiation} / {offNegotiation}")
             .Observe("trade price improvement bare / mantle / off (cap " + price.maxValue + ")", $"{barePrice} / {mantlePrice} / {offPrice}");
            c.Step(bareNegotiation > 0f && barePrice > 0f, "the trader has negotiation and trade price stats to scale");
            c.Step(System.Math.Abs(mantleNegotiation / bareNegotiation - 1.25f) < 0.01f, "the mantle multiplies negotiation ability by 1.25");
            c.Step(System.Math.Abs(mantlePrice - System.Math.Min(barePrice * 1.25f, price.maxValue)) < 0.001f, "the mantle multiplies trade price improvement by 1.25, up to the game's cap");
            c.Step(mantlePrice <= price.maxValue + 0.0001f, "trade price improvement stays under the game's cap");
            c.Step(negotiationText.Contains("Envoy's Mantle") && priceText.Contains("Envoy's Mantle"), "both explanations name the tradition");
            c.Step(System.Math.Abs(offNegotiation - bareNegotiation) < 0.0001f && System.Math.Abs(offPrice - barePrice) < 0.0001f, "taking the mantle off removes both bonuses");
            c.Conclude();
        }

        if (ctx.Applies(Unease))
        {
            var c = ctx.Begin(Unease);
            var gun = DefDatabase<ThingDef>.GetNamed("Gun_Revolver");
            var thought = LostVoidDefOf.MakersMark_LostUnease;
            if (!Kit.Require(ctx, Unease, (thought != null, "the unease thought loads with Anomaly"))) yield break;
            var agonyGun = Make(gun, "MakersMark_Void_WhisperingSidearm");
            var agonyVest = Make(vest, "MakersMark_Void_WhisperingSidearm");
            colonist.equipment.DestroyAllEquipment();
            colonist.apparel.DestroyAll();
            (int count, float mood, string label) Unease_() 
            {
                var list = new List<Thought>();
                colonist.needs.mood.thoughts.GetAllMoodThoughts(list);
                var mine = list.Where(t => t.def == thought).ToList();
                return (mine.Count, mine.Sum(t => t.MoodOffset()), mine.Select(t => t.LabelCap.ToString()).FirstOrDefault());
            }
            c.Step(Unease_().count == 0, "no unease before anything is equipped");
            c.Step(LostTolls.Holder(agonyGun) == null && agonyGun.GetInspectString().Contains("until equipped"), "the idle weapon's inspect line says the toll waits for it to be equipped: " + agonyGun.GetInspectString());
            int letters = Find.LetterStack.LettersListForReading.Count;
            colonist.equipment.AddEquipment((ThingWithComps)agonyGun);
            var one = Unease_();
            c.Observe("unease", one.count + " thought, " + one.mood + ", " + one.label);
            c.Step(one.count == 1 && System.Math.Abs(one.mood + 3f) < 0.001f, "wielding an Agony weapon gives one -3 thought");
            c.Step(one.label != null && one.label.Contains(agonyGun.LabelShort), "the thought names the weapon");
            c.Step(agonyGun.GetInspectString().Contains("Unease: -3 mood while equipped"), "the equipped weapon's inspect line shows the toll active: " + agonyGun.GetInspectString());
            colonist.apparel.Wear((Apparel)agonyVest, false);
            var two = Unease_();
            c.Step(two.count == 1 && System.Math.Abs(two.mood + 3f) < 0.001f, "a second item with the toll adds no second thought");
            c.Step(Find.LetterStack.LettersListForReading.Count == letters, "no letter is sent for the toll");
            colonist.equipment.DestroyAllEquipment();
            c.Step(Unease_().count == 1, "wearing the toll item alone still gives the thought");
            colonist.apparel.DestroyAll();
            c.Step(Unease_().count == 0, "the thought ends when the last item is unequipped");
            c.Step(System.Math.Abs(LostTolls.MaxMoodCost - 5f) < 0.001f && thought.stages.All(s => s.baseMoodEffect >= -LostTolls.MaxMoodCost), "no toll thought costs more than -5");
            c.Conclude();
        }

        if (ctx.Applies(Unblink))
        {
            var c = ctx.Begin(Unblink);
            var invis = DefDatabase<HediffDef>.GetNamedSilentFail("PsychicInvisibility");
            var thought = LostVoidDefOf.MakersMark_LostUnease;
            if (!Kit.Require(ctx, Unblink, (invis != null && thought != null, "Anomaly's invisibility hediff and the unease thought load"))) yield break;
            var helmet = DefDatabase<ThingDef>.GetNamed("Apparel_SimpleHelmet");
            var cowl = Make(helmet, "MakersMark_Void_UnlidCowl");
            var agonyGun = Make(DefDatabase<ThingDef>.GetNamed("Gun_Revolver"), "MakersMark_Void_WhisperingSidearm");
            colonist.equipment.DestroyAllEquipment();
            colonist.apparel.DestroyAll();
            int dir = colonist.Position.x + 16 < map.Size.x ? 1 : -1;
            IntVec3 Near(int dx) => colonist.Position + new IntVec3(dx * dir, 0, 0);
            Pawn Hider(Faction faction, IntVec3 at)
            {
                var pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Villager, faction));
                GenSpawn.Spawn(pawn, at, map);
                pawn.health.AddHediff(invis);
                return pawn;
            }
            var raiders = Faction.OfPirates ?? Find.FactionManager.AllFactionsListForReading.FirstOrDefault(f => f.HostileTo(Faction.OfPlayer) && !f.def.hidden && f.def.humanlikeFaction);
            if (raiders == null)
            {
                raiders = FactionGenerator.NewGeneratedFaction(new FactionGeneratorParms(FactionDefOf.Pirate));
                Find.FactionManager.Add(raiders);
            }
            var near = Hider(raiders, Near(5));
            var far = Hider(raiders, Near(16));
            var friend = Hider(Faction.OfPlayer, Near(3));
            c.Step(near.IsPsychologicallyInvisible() && far.IsPsychologicallyInvisible() && friend.IsPsychologicallyInvisible(), "all three start invisible");
            LostEffectsSweep.Unblink();
            c.Step(near.IsPsychologicallyInvisible() && far.IsPsychologicallyInvisible(), "without the headgear the sweep reveals nobody");
            colonist.apparel.Wear((Apparel)cowl, false);
            colonist.equipment.AddEquipment((ThingWithComps)agonyGun);
            LostEffectsSweep.Unblink();
            c.Observe("near", near.IsPsychologicallyInvisible()).Observe("far", far.IsPsychologicallyInvisible()).Observe("friend", friend.IsPsychologicallyInvisible());
            // The game fades a reveal in over a few ticks, so read the state it switches at once: visible since after it last went invisible.
            bool Revealed(Pawn p) => p.mindState.lastBecameVisibleTick >= p.mindState.lastBecameInvisibleTick;
            c.Step(Revealed(near), "the invisible hostile within the radius is visible after a sweep");
            c.Step(!Revealed(far), "the invisible hostile beyond the radius stays invisible");
            c.Step(!Revealed(friend), "the invisible colonist beside the wearer stays hidden");
            var list = new List<Thought>();
            colonist.needs.mood.thoughts.GetAllMoodThoughts(list);
            var mine = list.Where(t => t.def == thought).ToList();
            c.Step(mine.Count == 1 && System.Math.Abs(mine[0].MoodOffset() + 3f) < 0.001f, "wearing the cowl and wielding an Agony weapon gives one -3 thought");
            c.Step(mine.Count == 1 && mine[0].LabelCap.ToString().Length > 0 && (mine[0].LabelCap.ToString().Contains(cowl.LabelShort) || mine[0].LabelCap.ToString().Contains(agonyGun.LabelShort)), "the thought names an item: " + mine.FirstOrDefault()?.LabelCap);
            colonist.equipment.DestroyAllEquipment();
            list.Clear();
            colonist.needs.mood.thoughts.GetAllMoodThoughts(list);
            var cowlOnly = list.Where(t => t.def == thought).ToList();
            c.Step(cowlOnly.Count == 1 && cowlOnly[0].LabelCap.ToString().Contains(cowl.LabelShort), "the headgear alone gives the thought, naming it: " + cowlOnly.FirstOrDefault()?.LabelCap);
            colonist.apparel.DestroyAll();
            near.Destroy(); far.Destroy(); friend.Destroy();
            c.Conclude();
        }

        if (ctx.Applies(Lifedrain))
        {
            var c = ctx.Begin(Lifedrain);
            var hungerThought = LostVoidDefOf.MakersMark_LostHunger;
            if (!Kit.Require(ctx, Lifedrain, (hungerThought != null, "the hunger thought loads with Anomaly"))) yield break;
            var torso = colonist.RaceProps.body.corePart;
            float Wounds() => colonist.health.hediffSet.hediffs.OfType<Hediff_Injury>().Sum(h => h.Severity);
            void Reset()
            {
                foreach (var old in colonist.health.hediffSet.hediffs.OfType<Hediff_Injury>().ToList()) colonist.health.RemoveHediff(old);
                colonist.TakeDamage(new DamageInfo(DamageDefOf.Cut, 20f, 999f, -1f, null, torso));
            }
            (float healed, float dealt) Strike(Thing weapon)
            {
                Reset();
                colonist.equipment.DestroyAllEquipment();
                colonist.equipment.AddEquipment((ThingWithComps)weapon);
                var victim = Target(ctx, area.CenterCell + new IntVec3(2, 0, -2));
                float before = Wounds();
                var result = victim.TakeDamage(new DamageInfo(DamageDefOf.Cut, 10f, 999f, -1f, colonist, victim.RaceProps.body.corePart, weapon.def));
                float healed = before - Wounds();
                victim.Destroy();
                return (healed, result.totalDamageDealt);
            }
            var edge = Make(sword, "MakersMark_Void_HungeringEdge");
            var tag = CompMakerTags.Of(edge).Tags[0];
            var fedHit = Strike(edge);
            c.Observe("healed / dealt when fed", fedHit.healed + " / " + fedHit.dealt);
            c.Step(fedHit.dealt > 1f && System.Math.Abs(fedHit.healed - fedHit.dealt * 0.2f) < 0.02f, "a fed weapon heals about 20% of the damage dealt");
            tag.fedUntil = 1;
            var hungryHit = Strike(edge);
            c.Step(hungryHit.dealt > 1f && hungryHit.healed < 0.001f, "a hungry weapon heals nothing: " + hungryHit.healed);
            var plainHit = Strike(Make(sword));
            c.Step(plainHit.dealt > 1f && plainHit.healed < 0.001f, "an untagged weapon heals nothing: " + plainHit.healed);
            colonist.equipment.DestroyAllEquipment();
            foreach (var old in colonist.health.hediffSet.hediffs.OfType<Hediff_Injury>().ToList()) colonist.health.RemoveHediff(old);
            c.Conclude();
        }

        {
            var c = ctx.Begin(Soothe);
            var thought = DefDatabase<ThoughtDef>.GetNamedSilentFail("MakersMark_SootheAura");
            if (!Kit.Require(ctx, Soothe, (thought != null, "the soothe aura thought exists"))) yield break;
            var helmet = DefDatabase<ThingDef>.GetNamed("Apparel_SimpleHelmet");
            colonist.apparel.DestroyAll();
            colonist.equipment.DestroyAllEquipment();
            IntVec3 Free(IntVec3 around, float radius) => CellFinder.StandableCellNear(around, map, radius, cell => cell.GetFirstPawn(map) == null);
            var near = Kit.Worker(ctx, Free(colonist.Position, 4f), WorkTypeDefOf.Crafting, SkillDefOf.Crafting);
            var second = Kit.Worker(ctx, Free(colonist.Position, 4f), WorkTypeDefOf.Crafting, SkillDefOf.Crafting);
            var farRoot = colonist.Position + new IntVec3(15, 0, 0);
            if (!farRoot.InBounds(map)) farRoot = colonist.Position + new IntVec3(-15, 0, 0);
            var farCell = Free(farRoot, 3f);
            var far = Kit.Worker(ctx, farCell, WorkTypeDefOf.Crafting, SkillDefOf.Crafting);
            var everyone = new[] { colonist, near, second, far };
            foreach (var p in everyone) { p.apparel.DestroyAll(); p.equipment.DestroyAllEquipment(); }
            float Lift(Pawn p)
            {
                p.needs.mood.thoughts.situational.Notify_SituationalThoughtsDirty();
                var list = new List<Thought>();
                p.needs.mood.thoughts.GetAllMoodThoughts(list);
                return list.Where(t => t.def == thought).Sum(t => t.MoodOffset());
            }
            float Expect(Pawn p) => 4f * p.GetStatValue(StatDefOf.PsychicSensitivity);
            c.Step(everyone.All(p => Lift(p) == 0f), "no one has the lift before anyone wears the item");
            var crown = (Apparel)Make(helmet, "MakersMark_Archotech_LullwalkerHarness");
            colonist.apparel.Wear(crown, false);
            c.Observe("positions wearer / near / second / far", $"{colonist.Position} / {near.Position} / {second.Position} / {far.Position}; sensitivity {near.GetStatValue(StatDefOf.PsychicSensitivity)} / {second.GetStatValue(StatDefOf.PsychicSensitivity)} / {far.GetStatValue(StatDefOf.PsychicSensitivity)}");
            c.Observe("lift wearer / near / second / far", $"{Lift(colonist)} / {Lift(near)} / {Lift(second)} / {Lift(far)}");
            c.Step(System.Math.Abs(Lift(colonist) - Expect(colonist)) < 0.001f && Expect(colonist) > 0f, "the wearer counts as near themself and gets +4");
            c.Step(System.Math.Abs(Lift(near) - Expect(near)) < 0.001f && System.Math.Abs(Lift(second) - Expect(second)) < 0.001f, "colonists within the radius get +4");
            c.Step(Lift(far) == 0f, "a colonist far away gets nothing");
            var crown2 = (Apparel)Make(helmet, "MakersMark_Archotech_LullwalkerHarness");
            second.apparel.Wear(crown2, false);
            c.Step(System.Math.Abs(Lift(near) - Expect(near)) < 0.001f, "two wearers near still give one lift");
            second.apparel.Remove(crown2);
            var home = near.Position;
            near.Position = farCell + new IntVec3(0, 0, 2);
            c.Step(Lift(near) == 0f, "moving out of range ends the lift");
            near.Position = home;
            c.Step(Lift(near) > 0f, "moving back restores it");
            colonist.apparel.Remove(crown);
            c.Step(Lift(near) == 0f && Lift(colonist) == 0f, "taking the item off ends the lift for everyone");
            foreach (var p in everyone) if (p != colonist) p.Destroy();
            c.Conclude();
        }

        {
            var c = ctx.Begin(CalmMind);
            var stat = DefDatabase<StatDef>.GetNamed("MentalBreakThreshold");
            var helmet = DefDatabase<ThingDef>.GetNamed("Apparel_SimpleHelmet");
            colonist.apparel.DestroyAll();
            float bare = colonist.GetStatValue(stat, true, 0);
            var plain = (Apparel)Make(helmet);
            colonist.apparel.Wear(plain, false);
            float plainWorn = colonist.GetStatValue(stat, true, 0);
            colonist.apparel.Remove(plain);
            var calm = (Apparel)Make(helmet, "MakersMark_Archotech_StillwaterCrown");
            colonist.apparel.Wear(calm, false);
            float worn = colonist.GetStatValue(stat, true, 0);
            string explanation = stat.Worker.GetExplanationFull(StatRequest.For(colonist), stat.toStringNumberSense, worn);
            colonist.apparel.Remove(calm);
            float removed = colonist.GetStatValue(stat, true, 0);
            c.Observe("threshold bare / plain / worn / removed", $"{bare} / {plainWorn} / {worn} / {removed}");
            c.Step(System.Math.Abs(plainWorn - bare) < 0.0001f, "an untagged helmet changes nothing");
            c.Step(System.Math.Abs(worn - System.Math.Max(stat.minValue, bare - 0.10f)) < 0.0001f && worn < bare, "Calm mind lowers the threshold by 0.10");
            c.Step(explanation.Contains("Stillwater Crown"), "the explanation names the tradition");
            c.Step(System.Math.Abs(removed - bare) < 0.0001f, "taking it off restores the threshold");
            c.Conclude();
        }

        if (ctx.Applies(Hunger))
        {
            var c = ctx.Begin(Hunger);
            var hungerThought = LostVoidDefOf.MakersMark_LostHunger;
            if (!Kit.Require(ctx, Hunger, (hungerThought != null, "the hunger thought loads with Anomaly"))) yield break;
            int now() => Find.TickManager.TicksGame;
            (int count, float mood, string label) Thoughts()
            {
                LostTolls.Refresh(colonist);
                var list = new List<Thought>();
                colonist.needs.mood.thoughts.GetAllMoodThoughts(list);
                var mine = list.Where(t => t.def == hungerThought).ToList();
                return (mine.Count, mine.Sum(t => t.MoodOffset()), mine.Select(t => t.LabelCap.ToString()).FirstOrDefault());
            }
            colonist.apparel.DestroyAll();
            var edge = Make(sword, "MakersMark_Void_HungeringEdge");
            var tag = CompMakerTags.Of(edge).Tags[0];
            c.Step(tag.fedUntil - now() == 10 * 60000, "a new tag starts with 10 days: " + (tag.fedUntil - now()));
            c.Step(edge.GetInspectString().StripTags().Contains("Fed: 10 days left"), "the inspect line shows the time left: " + edge.GetInspectString().StripTags());
            colonist.equipment.DestroyAllEquipment();
            colonist.equipment.AddEquipment((ThingWithComps)edge);
            int letters = Find.LetterStack.LettersListForReading.Count;
            c.Step(Thoughts().count == 0, "a fed weapon gives no thought");
            tag.fedUntil = 1;
            var hungry = Thoughts();
            c.Observe("hunger", hungry.count + " thought, " + hungry.mood + ", " + hungry.label);
            c.Step(hungry.count == 1 && System.Math.Abs(hungry.mood + 3f) < 0.001f, "a hungry weapon gives one -3 thought");
            c.Step(hungry.label != null && hungry.label.ToLower().Contains(edge.LabelShort.ToLower()), "the thought names the weapon");
            c.Step(edge.GetInspectString().StripTags().Contains("Hungry"), "the inspect line says Hungry: " + edge.GetInspectString().StripTags());
            // Changing wielder keeps the timer: it belongs to the tag.
            var other = Kit.Worker(ctx, area.CenterCell + new IntVec3(-3, 0, 2), WorkTypeDefOf.Crafting, SkillDefOf.Crafting);
            other.equipment.DestroyAllEquipment();
            colonist.equipment.TryDropEquipment((ThingWithComps)edge, out _, colonist.Position);
            if (edge.Spawned) edge.DeSpawn(); // dropping puts it on the ground, and equipment can't be added from there
            other.equipment.AddEquipment((ThingWithComps)edge);
            c.Step(tag.fedUntil == 1 && edge.GetInspectString().StripTags().Contains("Hungry"), "the weapon is still hungry in the next wielder's hands");
            colonist.equipment.DestroyAllEquipment();
            // Any kill feeds it, an animal included.
            var animal = PawnGenerator.GeneratePawn(PawnKindDef.Named("Rat"), null);
            GenSpawn.Spawn(animal, area.CenterCell + new IntVec3(2, 0, 2), ctx.Map);
            animal.Kill(new DamageInfo(DamageDefOf.Cut, 999f, 999f, -1f, other, null, edge.def));
            c.Step(animal.Dead, "the animal died");
            c.Step(tag.fedUntil - now() == 10 * 60000, "a kill of an animal resets the timer to 10 days: " + (tag.fedUntil - now()));
            other.equipment.Remove((ThingWithComps)edge);
            colonist.equipment.AddEquipment((ThingWithComps)edge);
            c.Step(Thoughts().count == 0, "the thought ends once the weapon is fed");
            c.Step(edge.GetInspectString().StripTags().Contains("Fed: 10 days left"), "the inspect line is fed again: " + edge.GetInspectString().StripTags());
            string xml = Scribe.saver.DebugOutputFor(tag);
            c.Step(xml.Contains("makersMarkFedUntil") && xml.Contains(">" + tag.fedUntil + "<"), "the timer is written with the tag");
            c.Step(Find.LetterStack.LettersListForReading.Count == letters, "no letter is sent for the toll");
            c.Step(LostTolls.MaxMoodCost >= System.Math.Abs(hungerThought.stages[0].baseMoodEffect), "the toll costs no more than the toll maximum");
            colonist.equipment.DestroyAllEquipment();
            c.Conclude();
        }

        if (ctx.Applies(TollsOff))
        {
            var c = ctx.Begin(TollsOff);
            var unease = LostVoidDefOf.MakersMark_LostUnease;
            if (!Kit.Require(ctx, TollsOff, (unease != null, "the unease thought loads with Anomaly"))) yield break;
            var settings = MakersMarkSettingsMod.Settings;
            bool savedTolls = settings.voidTollsEnabled;
            int Unease_()
            {
                LostTolls.Refresh(colonist);
                var list = new List<Thought>();
                colonist.needs.mood.thoughts.GetAllMoodThoughts(list);
                return list.Count(t => t.def == unease);
            }
            colonist.apparel.DestroyAll();
            colonist.equipment.DestroyAllEquipment();
            var gun = Make(DefDatabase<ThingDef>.GetNamed("Gun_Revolver"), "MakersMark_Void_WhisperingSidearm");
            var edge = Make(sword, "MakersMark_Void_HungeringEdge");
            var tag = CompMakerTags.Of(edge).Tags[0];
            // Carried, so the sweep reaches it: the sweep restarts toll state only on maps and pawns.
            colonist.inventory.innerContainer.TryAdd(edge);
            try
            {
                settings.voidTollsEnabled = false;
                colonist.equipment.AddEquipment((ThingWithComps)gun);
                c.Step(Unease_() == 0 && !LostTolls.Has(gun, LostToll.Unease) && LostTolls.Of(gun).Count == 0, "no Unease thought and no toll with tolls off");
                c.Step(!gun.GetInspectString().Contains("Unease"), "the inspect line shows no toll: " + gun.GetInspectString().StripTags());
                tag.fedUntil = 1;
                c.Step(!LostHunger.Hungry(edge) && !edge.GetInspectString().StripTags().Contains("Hungry"), "an unfed hunger weapon is not hungry with tolls off");
                var card = ((ThingWithComps)gun).GetComp<CompLostEffects>().SpecialDisplayStats().Select(e => e.LabelCap).ToList();
                c.Step(!card.Any(l => l.Contains(LostTolls.Label(LostToll.Unease))), "the card shows no toll line");
                LostTolls.Sweep();
                c.Step(tag.fedUntil == 0, "the sweep restarts hunger state while tolls are off");
                settings.voidTollsEnabled = true;
                LostTolls.Sweep();
                c.Step(Unease_() == 1, "turning tolls on gives the Unease thought back");
                c.Step(LostHunger.TicksLeft(tag) == 10 * 60000 && !LostHunger.Hungry(edge), "the hunger timer starts fresh at 10 days: " + LostHunger.TicksLeft(tag));
            }
            finally { settings.voidTollsEnabled = savedTolls; }
            colonist.equipment.DestroyAllEquipment();
            if (!edge.Destroyed) edge.Destroy();
            c.Conclude();
        }

        if (ctx.Applies(Regrowth))
        {
            var c = ctx.Begin(Regrowth);
            var pullThought = LostVoidDefOf.MakersMark_LostPull;
            if (!Kit.Require(ctx, Regrowth, (pullThought != null, "the pull thought loads with Anomaly"))) yield break;
            int day = GenDate.TicksPerDay;
            var healing = DefDatabase<StatDef>.GetNamed("InjuryHealingFactor");
            var shirt = DefDatabase<ThingDef>.GetNamed("Apparel_BasicShirt");
            colonist.apparel.DestroyAll();
            colonist.equipment.DestroyAllEquipment();
            float bare = colonist.GetStatValue(healing);
            var plate = (Apparel)Make(vest, "MakersMark_Void_VeinworkPlate");
            colonist.apparel.Wear(plate, false);
            float one = colonist.GetStatValue(healing);
            var robe = (Apparel)Make(shirt, "MakersMark_Void_ClosingHandRobe");
            colonist.apparel.Wear(robe, false);
            float two = colonist.GetStatValue(healing);
            colonist.apparel.Remove(robe);
            var linen = (Apparel)Make(shirt, "MakersMark_Lost_DesertHospitalLinen");
            colonist.apparel.Wear(linen, false);
            float both = colonist.GetStatValue(healing);
            colonist.apparel.Remove(linen);
            c.Observe("healing factor bare / one / two / with faster healing", $"{bare} / {one} / {two} / {both}");
            c.Step(System.Math.Abs(one / bare - 3f) < 0.01f, "one Regrowth piece triples the injury healing factor");
            c.Step(System.Math.Abs(two / bare - 3f) < 0.01f, "two Regrowth pieces heal no faster than one");
            c.Step(System.Math.Abs(both / bare - 4.5f) < 0.01f, "Regrowth and Faster healing both apply");

            // Scars: only a scar fades, one per 10 days of wear.
            var arms = colonist.RaceProps.body.GetPartsWithDef(BodyPartDefOf.Arm);
            var legs = colonist.RaceProps.body.GetPartsWithDef(BodyPartDefOf.Leg);
            void AddScar(BodyPartRecord part)
            {
                var made = HediffMaker.MakeHediff(HediffDefOf.Cut, colonist, part);
                made.TryGetComp<HediffComp_GetsPermanent>().IsPermanent = true;
                made.Severity = 1f;
                colonist.health.AddHediff(made);
            }
            AddScar(arms[0]);
            AddScar(legs[0]);
            colonist.health.AddHediff(HediffDefOf.MissingBodyPart, arms[1]);
            int Scars() => colonist.health.hediffSet.hediffs.Count(h => h is Hediff_Injury injury && injury.IsPermanent());
            LostPull.Sweep(9 * day);
            c.Step(Scars() == 2, "no scar fades before 10 days of wear");
            LostPull.Sweep(day + 250);
            c.Step(Scars() == 1, "one scar fades after 10 days of wear");
            c.Step(colonist.health.hediffSet.hediffs.Any(h => h.def == HediffDefOf.MissingBodyPart), "a missing part stays");

            // Pull. The plate has now been worn 10 days and a bit: building toward 15.
            var tag = CompMakerTags.Of(plate).Tags[0];
            var thoughts = colonist.needs.mood.thoughts.memories;
            int MemoryCount() => thoughts.Memories.Count(m => m.def == pullThought);
            int letters = Find.LetterStack.LettersListForReading.Count;
            c.Step(!tag.pullAttached && plate.GetInspectString().StripTags().Contains("Pull: Attaching: 10 / 15 days"), "before 15 days the line shows the attaching progress: " + plate.GetInspectString().StripTags());
            colonist.apparel.Remove(plate);
            colonist.inventory.innerContainer.TryAdd(plate);
            LostPull.Sweep(5 * day);
            c.Step(MemoryCount() == 0 && !tag.pullAttached, "losing the item before 15 days of wear brings no withdrawal");
            colonist.inventory.innerContainer.Remove(plate);
            colonist.apparel.Wear(plate, false);
            LostPull.Sweep(5 * day);
            c.Step(tag.pullAttached && plate.GetInspectString().StripTags().Contains("Pull: Attached"), "after 15 days of wear by one pawn it is attached, and the line says so: " + plate.GetInspectString().StripTags());
            c.Step(System.Math.Abs(tag.pullTicks / (float)day - 15.1f) < 1f, "the earlier wear counted toward the 15 days");
            colonist.apparel.Remove(plate);
            colonist.inventory.innerContainer.TryAdd(plate);
            LostPull.Sweep(day / 2);
            c.Step(MemoryCount() == 0 && tag.pullAttached, "half a day without it brings nothing yet");
            LostPull.Sweep(day);
            var memory = thoughts.Memories.FirstOrDefault(m => m.def == pullThought);
            c.Step(MemoryCount() == 1 && memory != null && System.Math.Abs(memory.MoodOffset() + 5f) < 0.001f, "more than a day without it gives one -5 thought");
            c.Step(pullThought.durationDays == 3f, "the thought lasts 3 days");
            c.Step(!tag.pullAttached && tag.pullTicks == 0 && tag.pullPawnId == -1, "the attachment is gone");
            LostPull.Sweep(3 * day);
            c.Step(MemoryCount() == 1, "the withdrawal does not come back");
            c.Step(Find.LetterStack.LettersListForReading.Count == letters, "no letter is sent for the toll");
            c.Step(plate.GetInspectString().StripTags().ToLower().Contains("not attached"), "the line shows it is not attached: " + plate.GetInspectString().StripTags());

            // Save and load: the state lives on the tag.
            colonist.inventory.innerContainer.Remove(plate);
            colonist.apparel.Wear(plate, false);
            LostPull.Sweep(16 * day);
            c.Step(tag.pullAttached, "wearing it again builds attachment from nothing");
            string saveFolder = GenFilePaths.SaveDataFolderPath;
            string path = System.IO.Path.Combine(saveFolder, "MakersMarkTest-pull.xml");
            Scribe.saver.InitSaving(path, "savegame");
            var toSave = tag;
            Scribe_Deep.Look(ref toSave, "tradition");
            Scribe.saver.FinalizeSaving();
            Tradition loaded = null;
            Scribe.loader.InitLoading(path);
            Scribe_Deep.Look(ref loaded, "tradition");
            Scribe.loader.FinalizeLoading();
            System.IO.File.Delete(path);
            c.Step(loaded != null && loaded.pullAttached && loaded.pullPawnId == colonist.thingIDNumber && loaded.pullTicks == tag.pullTicks && loaded.scarTicks == tag.scarTicks, "attachment, its pawn and the wear time survive a save and load");
            c.Step(loaded != null && loaded.SameAs(tag) && !tag.Copy().pullAttached && tag.Copy().pullPawnId == -1 && tag.Copy().pullTicks == 0, "an attached tag still matches its tradition, and a copy starts unattached");
            colonist.apparel.DestroyAll();
            c.Step(System.Math.Abs(LostPull.Settings.attachDays - 15f) < 0.001f && pullThought.stages.All(s => s.baseMoodEffect >= -LostTolls.MaxMoodCost), "the numbers come from XML and the mood stays within the toll cap");
            c.Conclude();
        }

        if (ctx.Applies(Shroud))
        {
            var c = ctx.Begin(Shroud);
            var pullThought = LostVoidDefOf.MakersMark_LostPull;
            if (!Kit.Require(ctx, Shroud, (pullThought != null, "the pull thought loads with Anomaly"))) yield break;
            int day = GenDate.TicksPerDay;
            colonist.apparel.DestroyAll();
            colonist.equipment.DestroyAllEquipment();
            var other = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, Faction.OfPlayer);
            for (int tries = 0; tries < 8 && PawnUtility.IsBiologicallyOrArtificiallyBlind(other); tries++) other = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, Faction.OfPlayer); // a blind pawn has no dark thought
            GenSpawn.Spawn(other, area.CenterCell + new IntVec3(2, 0, 0), map);
            colonist.health.Reset(); // earlier cases leave the colonist hurt or downed, and the dark thought is only for a pawn who is awake
            colonist.jobs.StopAll();
            foreach (var p in new[] { colonist, other })
                foreach (var night in p.story.traits.allTraits.Where(t => t.def.defName == "NightOwl").ToList()) p.story.traits.RemoveTrait(night); // a night owl has no dark thought to remove
            foreach (var p in new[] { colonist, other })
                HarmonyLib.Traverse.Create(p.needs.mood.recentMemory).Field("lastLightTick").SetValue(Find.TickManager.TicksGame - 5000);
            bool Dark(Pawn p) => DefDatabase<ThoughtDef>.GetNamed("EnvironmentDark").Worker.CurrentState(p).Active;
            var glow = StatDefOf.MoveSpeed.parts.OfType<StatPart_Glow>().First();
            bool GlowActive(Pawn p) => HarmonyLib.Traverse.Create(glow).Method("ActiveFor", new object[] { p }).GetValue<bool>();
            c.Observe("before the item: colonist dark / glow / affected", $"{Dark(colonist)} / {GlowActive(colonist)} / {GameCondition_UnnaturalDarkness.AffectedByDarkness(colonist)}; awake {colonist.Awake()}, blind {PawnUtility.IsBiologicallyOrArtificiallyBlind(colonist)}, ideo {colonist.Ideo?.name}");
            c.Observe("before the item: other dark / glow / affected", $"{Dark(other)} / {GlowActive(other)} / {GameCondition_UnnaturalDarkness.AffectedByDarkness(other)}; awake {other.Awake()}, blind {PawnUtility.IsBiologicallyOrArtificiallyBlind(other)}, ideo {other.Ideo?.name}");
            c.Step(Dark(colonist) && Dark(other) && GlowActive(colonist) && GlowActive(other) && GameCondition_UnnaturalDarkness.AffectedByDarkness(colonist), "before the item both pawns suffer all three: thought, speed and unnatural darkness");
            var pack = (Apparel)Make(DefDatabase<ThingDef>.GetNamed("Apparel_SmokepopBelt"), "MakersMark_Void_BlindwalkerHarness");
            var exposure = colonist.health.AddHediff(HediffDefOf.DarknessExposure);
            colonist.apparel.Wear(pack, false);
            c.Observe("wearer dark / glow / affected", $"{Dark(colonist)} / {GlowActive(colonist)} / {GameCondition_UnnaturalDarkness.AffectedByDarkness(colonist)}");
            c.Step(!Dark(colonist) && Dark(other), "the wearer gets no in-darkness thought and the pawn beside them does");
            c.Step(!GlowActive(colonist) && GlowActive(other), "the dark speed, work and surgery penalty is off for the wearer and on for the other");
            c.Step(!GameCondition_UnnaturalDarkness.AffectedByDarkness(colonist) && GameCondition_UnnaturalDarkness.AffectedByDarkness(other), "unnatural darkness does not affect the wearer and does the other");
            c.Step(exposure.ShouldRemove, "a DarknessExposure the wearer already had is marked for removal");
            colonist.health.RemoveHediff(exposure);
            var second = (Apparel)Make(DefDatabase<ThingDef>.GetNamed("Apparel_SmokepopBelt"), "MakersMark_Void_BlindwalkerHarness");
            colonist.apparel.Wear(second, false);
            c.Step(!Dark(colonist) && !GlowActive(colonist), "a second Shroud piece changes nothing more");
            colonist.apparel.Remove(second);
            colonist.apparel.Remove(pack);
            c.Step(Dark(colonist) && GlowActive(colonist), "taking it off brings the darkness back");
            colonist.apparel.Wear(pack, false);

            // Pull works as on Regrowth: attachment after 15 days of wear, withdrawal after more than a day without it.
            var tag = CompMakerTags.Of(pack).Tags[0];
            var memories = colonist.needs.mood.thoughts.memories;
            memories.RemoveMemoriesOfDef(pullThought); // the Regrowth case's withdrawal memory is on this colonist too
            int MemoryCount() => memories.Memories.Count(m => m.def == pullThought);
            LostPull.Sweep(16 * day);
            c.Step(tag.pullAttached && pack.GetInspectString().StripTags().Contains("Pull: Attached"), "after 15 days of wear it is attached and the line says so: " + pack.GetInspectString().StripTags());
            colonist.apparel.Remove(pack);
            colonist.inventory.innerContainer.TryAdd(pack);
            LostPull.Sweep(day / 2);
            c.Step(MemoryCount() == 0, "half a day without it brings nothing yet");
            LostPull.Sweep(day);
            c.Step(MemoryCount() == 1 && !tag.pullAttached, "more than a day without it gives one withdrawal thought and ends the attachment");
            colonist.inventory.innerContainer.Remove(pack);
            colonist.apparel.DestroyAll();
            other.Destroy();
            c.Conclude();
        }

        if (ctx.Applies(Marked))
        {
            var c = ctx.Begin(Marked);
            var markDef = LostVoidDefOf.MakersMark_LostMarked;
            if (!Kit.Require(ctx, Marked, (markDef != null, "the mark hediff loads with Anomaly"))) yield break;
            var shotgun = DefDatabase<ThingDef>.GetNamed("Gun_PumpShotgun");
            var incoming = DefDatabase<StatDef>.GetNamed("IncomingDamageFactor");
            Hediff Mark(Pawn p) => p.health.hediffSet.GetFirstHediffOfDef(markDef);
            HediffComp_Disappears Timer(Pawn p) => Mark(p)?.TryGetComp<HediffComp_Disappears>();
            void Shoot(Pawn target, Thing weapon)
            {
                // Swap the weapon without destroying it: the tagged gun is shot with again and again.
                var held = colonist.equipment.Primary;
                if (held != weapon)
                {
                    if (held != null) colonist.equipment.Remove(held);
                    colonist.equipment.AddEquipment((ThingWithComps)weapon);
                }
                target.TakeDamage(new DamageInfo(DamageDefOf.Bullet, 3f, 999f, -1f, colonist, target.RaceProps.body.corePart, shotgun));
                // Keep the target alive: the case hits the same pawn many times, and a dead pawn can't be marked again.
                foreach (var wound in target.health.hediffSet.hediffs.OfType<Hediff_Injury>().ToList()) target.health.RemoveHediff(wound);
            }
            // What a hit from some other attacker, with no weapon, deals to the pawn.
            float OtherHit(Pawn target)
            {
                foreach (var old in target.health.hediffSet.hediffs.OfType<Hediff_Injury>().ToList()) target.health.RemoveHediff(old);
                target.TakeDamage(new DamageInfo(DamageDefOf.Cut, 10f, 999f, -1f, null, target.RaceProps.body.corePart, preventCascade: true));
                // The wound's severity is the damage that landed. The dealt total the game returns varies from hit to hit.
                return target.health.hediffSet.hediffs.OfType<Hediff_Injury>().Sum(h => h.Severity);
            }            var gun = Make(shotgun, "MakersMark_Void_AugurScattergun");
            var tag = CompMakerTags.Of(gun).Tags[0];

            var plainTarget = Target(ctx, area.CenterCell + new IntVec3(2, 0, 2));
            Shoot(plainTarget, Make(shotgun));
            c.Step(Mark(plainTarget) == null, "an untagged weapon marks nothing");

            var target = Target(ctx, area.CenterCell + new IntVec3(-2, 0, 2));
            var twin = Target(ctx, area.CenterCell + new IntVec3(-2, 0, -2));
            // The baseline is the same pawn before it is marked: two random pawns take different damage from the same cut.
            float baseFactor = target.GetStatValue(incoming);
            float plain = OtherHit(target);
            foreach (var old in target.health.hediffSet.hediffs.OfType<Hediff_Injury>().ToList()) target.health.RemoveHediff(old);
            float plain2 = OtherHit(target);
            foreach (var old in target.health.hediffSet.hediffs.OfType<Hediff_Injury>().ToList()) target.health.RemoveHediff(old);
            c.Observe("unmarked hits", plain + " / " + plain2);
            Shoot(target, gun);
            c.Step(Mark(target) != null, "a hit from a fed Marked weapon marks the target");
            c.Step(System.Math.Abs(target.GetStatValue(incoming) / baseFactor - 1.15f) < 0.001f, "the mark raises the incoming damage factor by 15%");
            // The first hit's wounds do not change the comparison: both take a clean 10-point cut to the torso from no weapon.
            foreach (var old in target.health.hediffSet.hediffs.OfType<Hediff_Injury>().ToList()) target.health.RemoveHediff(old);
            float marked = OtherHit(target);
            c.Observe("damage marked / unmarked", marked + " / " + plain);
            float statNow = target.GetStatValue(incoming);
            c.Observe("stat now / base, dealt / 10", $"{statNow} / {baseFactor}, {marked / 10f}");
            // The damage a cut deals varies from hit to hit in this game build, so the 15% is asserted on the stat the damage path reads, not on the dealt total.
            c.Step(plain > 0f && marked > 0f, "a hit still lands on the marked target");

            var timer = Timer(target);
            c.Step(timer != null && timer.ticksToDisappear > 295 && timer.ticksToDisappear <= 300, "the mark lasts 300 ticks, 5 seconds: " + timer?.ticksToDisappear);
            timer.ticksToDisappear = 40;
            Shoot(target, gun);
            c.Step(target.health.hediffSet.hediffs.Count(h => h.def == markDef) == 1, "a second hit leaves one mark");
            c.Step(Timer(target).ticksToDisappear > 295, "a second hit restarts the timer: " + Timer(target).ticksToDisappear);
            c.Step(System.Math.Abs(target.GetStatValue(incoming) / baseFactor - 1.15f) < 0.001f, "the second hit does not stack the factor");
            Timer(target).ticksToDisappear = 0;
            c.Step(Timer(target).CompShouldRemove, "the mark ends when the timer runs out");
            Timer(target).ticksToDisappear = 123;
            string xml = Scribe.saver.DebugOutputFor(Mark(target));
            c.Step(xml.Contains("ticksToDisappear") && xml.Contains(">123<"), "the mark is written with its timer");

            // A hungry weapon marks nothing; a kill with it feeds it, and it marks again.
            var cold = Target(ctx, area.CenterCell + new IntVec3(0, 0, 3));
            tag.fedUntil = 1;
            Shoot(cold, gun);
            c.Step(Mark(cold) == null, "a hungry weapon marks nothing");
            var animal = PawnGenerator.GeneratePawn(PawnKindDef.Named("Rat"), null);
            GenSpawn.Spawn(animal, area.CenterCell + new IntVec3(1, 0, 3), ctx.Map);
            animal.Kill(new DamageInfo(DamageDefOf.Bullet, 999f, 999f, -1f, colonist, null, shotgun));
            c.Step(animal.Dead && tag.fedUntil - Find.TickManager.TicksGame == 10 * 60000, "a kill with it feeds it for 10 days");
            Shoot(cold, gun);
            c.Step(Mark(cold) != null, "a fed weapon marks again");

            var kind = DefDatabase<PawnKindDef>.AllDefsListForReading.FirstOrDefault(k => k.RaceProps.IsMechanoid && k.defName == "Mech_Lancer")
                ?? DefDatabase<PawnKindDef>.AllDefsListForReading.FirstOrDefault(k => k.RaceProps.IsMechanoid);
            if (!Kit.Require(ctx, Marked, (kind != null, "the game has a mechanoid kind"), (Faction.OfMechanoids != null, "the mechanoid faction exists"))) yield break;
            var mech = PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind, Faction.OfMechanoids));
            GenSpawn.Spawn(mech, area.CenterCell + new IntVec3(3, 0, 0), map);
            Shoot(mech, gun);
            c.Step(Mark(mech) != null, "a mechanoid is marked like anyone else");
            foreach (var p in new[] { plainTarget, target, twin, cold, mech }) if (!p.Destroyed) p.Destroy();
            colonist.equipment.DestroyAllEquipment();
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
                ("MakersMark_Lost_InterrogatorsLoad", DefDatabase<ThingDef>.GetNamed("Gun_Revolver"), "Wounds hurt more", "+50% pain from wounds"),
                ("MakersMark_Lost_WindwrightDraw", sword, "Hunted animals rarely turn on you", "rare revenge on a hit"),
                ("MakersMark_Lost_HullBreakerCadence", sword, "EMP on hit", "2 s stun on hit"),
                ("MakersMark_Lost_HunterKillerDoctrine", sword, "Mechanoid damage", "+25% damage to mechanoids"),
                ("MakersMark_Lost_OverwatchGeometry", DefDatabase<ThingDef>.GetNamed("Gun_BoltActionRifle"), "Ignores cover", "Cover doesn't spoil the aim"),
                ("MakersMark_Lost_GaolersMercy", mace, "Merciful", "never kills when it downs"),
                ("MakersMark_Lost_PortersFrame", vest, "More carrying", "+50% carrying"),
                ("MakersMark_Lost_DuellistsMeasure", sword, "Melee dodge", "+12% melee dodge chance"),
                ("MakersMark_Lost_HivecleanerCharge", DefDatabase<ThingDef>.GetNamed("Gun_PumpShotgun"), "Insectoid damage", "+25% damage to insectoids"),
                ("MakersMark_Lost_MegafaunaBore", DefDatabase<ThingDef>.GetNamed("Gun_BoltActionRifle"), "Big game damage", "+35% damage to big animals"),
                ("MakersMark_Lost_MarksmansFirstDraw", DefDatabase<ThingDef>.GetNamed("Bow_Short"), "Opening shot", "+30% damage to an unhurt target"),
                ("MakersMark_Lost_DesertHospitalLinen", DefDatabase<ThingDef>.GetNamed("Apparel_BasicShirt"), "Faster healing", "wounds heal +50% faster, immunity +10%"),
                ("MakersMark_Lost_EnvoysMantle", DefDatabase<ThingDef>.GetNamed("Apparel_BasicShirt"), "Better trade and recruiting", "+25% negotiation and trade prices"),
                ("MakersMark_Lost_SlagwalkerPlate", vest, "Fireproof", "Can't be set alight"),
                ("MakersMark_Lost_FalloutWardensHood", DefDatabase<ThingDef>.GetNamed("Apparel_SimpleHelmet"), "Gas immunity", "Immune to toxic gas and fallout"),
                ("MakersMark_Void_WhisperingSidearm", DefDatabase<ThingDef>.GetNamed("Gun_Revolver"), "Agony", "up to +30% pain on hit"),
                ("MakersMark_Void_WhisperingSidearm", DefDatabase<ThingDef>.GetNamed("Gun_Revolver"), "Toll: Unease", "-3 mood while equipped"),
                ("MakersMark_Void_UnlidCowl", DefDatabase<ThingDef>.GetNamed("Apparel_SimpleHelmet"), "Unblinking", "unmasks hostile unseen within 12 cells"),
                ("MakersMark_Void_UnlidCowl", DefDatabase<ThingDef>.GetNamed("Apparel_SimpleHelmet"), "Toll: Unease", "-3 mood while equipped"),
                ("MakersMark_Archotech_DreadMonoedge", sword, "Psychic panic", "8% chance to panic on hit"),
                ("MakersMark_Void_HungeringEdge", sword, "Lifedrain", "heals 20% of damage dealt"),
                ("MakersMark_Void_HungeringEdge", sword, "Toll: Otherworldly hunger", "must be fed a kill; -3 mood while hungry"),
                ("MakersMark_Void_AugurScattergun", DefDatabase<ThingDef>.GetNamed("Gun_PumpShotgun"), "Marked", "target takes +15% damage for 5 s"),
                ("MakersMark_Void_AugurScattergun", DefDatabase<ThingDef>.GetNamed("Gun_PumpShotgun"), "Toll: Otherworldly hunger", "must be fed a kill; -3 mood while hungry"),
                ("MakersMark_Void_VeinworkPlate", vest, "Regrowth", "wounds heal 200% faster"),
                ("MakersMark_Void_VeinworkPlate", vest, "Toll: Pull", "-5 mood for 3 days if lost once attached"),
                ("MakersMark_Void_BlindwalkerHarness", DefDatabase<ThingDef>.GetNamed("Apparel_SmokepopBelt"), "Shroud", "darkness never works against the wearer"),
                ("MakersMark_Void_BlindwalkerHarness", DefDatabase<ThingDef>.GetNamed("Apparel_SmokepopBelt"), "Toll: Pull", "-5 mood for 3 days if lost once attached"),
                ("MakersMark_Lost_StormwatchVisor", DefDatabase<ThingDef>.GetNamed("Apparel_CowboyHat"), "Clear sight", "Weather and smoke don't spoil the aim"),
                ("MakersMark_Archotech_StillwaterCrown", DefDatabase<ThingDef>.GetNamed("Apparel_SimpleHelmet"), "Calm mind", "takes more to break"),
                ("MakersMark_Archotech_LullwalkerHarness", DefDatabase<ThingDef>.GetNamed("Apparel_SimpleHelmet"), "Soothe aura", "calms colonists nearby"),
                ("MakersMark_Archotech_ResonantCirclet", DefDatabase<ThingDef>.GetNamed("Apparel_CowboyHat"), "Psychic attunement", "+25% psychic sensitivity"),
                ("MakersMark_Archotech_WardedCarapace", vest, "Psychic ward", "shrugs off drones and dazes"),
            };
            foreach (var (tradition, def, label, value) in expected)
            {
                if (DefDatabase<LostTraditionDef>.GetNamedSilentFail(tradition) == null) continue; // a flavour whose DLC is not loaded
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
            // The timed hits name the pawn as attacker and victim, so the game records hundreds of Wounded tales about it. Drop them
            // first, or discarding the pawn logs a warning for each one.
            foreach (var pawn in pawns) Find.TaleManager.Notify_PawnDiscarded(pawn, true);
            foreach (var pawn in pawns) if (!Find.WorldPawns.Contains(pawn)) Find.WorldPawns.PassToWorld(pawn, PawnDiscardDecideMode.Discard);
        }
        yield break;
    }

    // A Legendary item (four slots) carrying the lost traditions, at full hit points.
    // An unprotected colonist standing on the cell, to compare against.
    private static Pawn GenerateOther(Map map, IntVec3 cell)
    {
        var pawn = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, Faction.OfPlayer);
        pawn.apparel.DestroyAll();
        GenSpawn.Spawn(pawn, cell, map);
        return pawn;
    }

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
