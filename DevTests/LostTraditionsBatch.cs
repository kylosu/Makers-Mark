using System.Collections.Generic;
using System.Linq;
using MakerRecord;
using RimWorld;
using RimWorldDevTests;
using Verse;

namespace MakersMark.DevTests;

// Lost traditions: the world draws a few at generation, a save from before them draws them on its first load, and the colony
// learns one (here as the dev action does). It goes on gear of any tech level in its category in a normal slot, by reforging
// only: no craft carries it. Drawn and known lost traditions survive a save, and existing tags, learned traditions and reforge
// orders keep matching.
public sealed class LostTraditionsBatch : Batch
{
    private const string P = "makersmark.losttraditions.", Ghost = "MakersMark_Runic_GoneWithIdeology", GhostVoid = "MakersMark_Void_GoneWithAnomaly";
    private const string Canary = P + "canary", Draw = P + "world-draws-two-to-four-without-repeats", NoCraft = P + "known-lost-tradition-is-never-crafted-on",
        AnyEra = P + "goes-on-any-tech-level-in-a-normal-slot", OneOff = P + "never-on-unique-or-persona-weapons", Card = P + "info-card-shows-name-and-bonus",
        Before = P + "before-save", Reload = P + "reload-keeps-drawn-and-known", OldSave = P + "save-from-before-draws-on-first-load",
        RunicDefs = P + "runic-defs-load-with-ideology", ConfigRules = P + "config-checks-follow-the-flavour", RunicChain = P + "runic-chain-reaches-a-reforged-item",
        RunicLate = P + "ancient-save-draws-runic-once-on-first-load-with-ideology", RunicGone = P + "runic-tags-and-draws-go-quiet-without-their-def",
        RunicOnce = P + "runic-draw-happens-once", Deeds = P + "runic-deed-defaults-by-category", Kills = P + "runic-weapon-grows-with-qualifying-kills",
        Transfer = P + "runic-growth-follows-the-item-and-resets-on-reforge", GrowthCard = P + "runic-card-shows-bonus-cap-and-progress",
        Cap = P + "runic-weapon-stops-at-cap-and-awakens-once", Others = P + "faction-colony-and-ancient-tags-keep-their-bonus",
        GrowthReload = P + "runic-growth-survives-reload",
        Named = P + "awakened-item-earns-a-name", NameReforged = P + "awakened-name-is-lost-on-reforge", NameRelic = P + "awakened-relic-keeps-its-label", GrowthLabel = "Vow-Steel growth",
        WornDays = P + "runic-apparel-grows-with-days-worn", WornCap = P + "runic-apparel-awakens-at-its-cap", WornReload = P + "runic-apparel-growth-survives-reload",
        LongRange = P + "runic-bow-grows-only-with-long-range-kills",
        HitsReduced = P + "runic-war-coat-counts-hits-it-turns-aside", HitsNotCounted = P + "runic-war-coat-ignores-animals-friends-fire-and-scratches",
        HitsOuter = P + "runic-war-coat-ignores-hits-an-outer-layer-turned", HitsNoDays = P + "runic-war-coat-does-not-grow-with-days-worn",
        HitsCard = P + "runic-war-coat-card-wearers-and-cap", HitsReload = P + "runic-war-coat-growth-survives-reload",
        VoidDefs = P + "void-defs-load-with-anomaly", VoidDraw = P + "void-draws-only-with-anomaly-content", VoidLoot = P + "void-never-drops-from-loot-or-terminals",
        VoidChain = P + "void-chain-reaches-a-reforged-item", VoidLate = P + "save-without-void-draws-it-once-on-first-load-with-anomaly-content",
        VoidGone = P + "void-tags-and-draws-go-quiet-without-anomaly", VoidShard = P + "void-reforge-spends-a-shard",
        ArchDefs = P + "archotech-defs-load-without-a-dlc", ArchDraw = P + "world-draws-exactly-one-archotech", ArchLoot = P + "archotech-never-drops-from-loot-or-terminals",
        ArchChain = P + "archotech-chain-reaches-a-reforged-item", ArchCore = P + "archotech-reforge-spends-a-persona-core",ArchLate = P + "save-without-archotech-draws-one-once-and-keeps-the-rest",
        ArchReload = P + "archotech-draw-survives-a-reload";

    public override string Id => "makersmark-losttraditions";
    public override int SegmentCount => 5;
    public override int MapSize => 50;

    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(Canary, Levels.Mechanical, "the lost tradition defs and the world component are loaded, and the Weave of the Long Night rolls 25-35%"),
        new PlannedCase(Draw, Levels.Mechanical, "the new world drew two to four lost traditions (at most as many as there are defs), no def twice, each bonus inside its def's range, none known to the colony"),
        new PlannedCase(NoCraft, Levels.Mechanical, "after the colony learns a drawn lost tradition, neither a colony master's craft nor a non-master's in its category carries it"),
        new PlannedCase(AnyEra, Levels.Mechanical, "the tagging dev action puts the known lost tradition on the lowest and highest tech gear of its category in a normal slot, refuses another category or an unknown lost tradition, and the tag shrinks a faction tag on the same stat"),
        new PlannedCase(OneOff, Levels.Mechanical, "unique and persona weapons take no tag, and the tagging dev action refuses a known lost tradition of their category"),
        new PlannedCase(Card, Levels.Mechanical, "the info card shows the lost tradition's name and its bonus"),
        new PlannedCase(Before, Levels.Mechanical, "the drawn and known traditions are fingerprinted, with a faction tag, a learned faction tradition and a reforge order made as before"),
        new PlannedCase(Reload, Levels.Mechanical, "after save and load the world has the same lost traditions, the colony still knows its lost tradition, and the tagged item still carries it"),
        new PlannedCase(OldSave, Levels.Mechanical, "a save with no lost traditions draws them on load, and the faction tag, learned faction tradition and reforge order still match"),
        new PlannedCase(RunicDefs, Levels.Mechanical, "with Ideology the six Runic defs (two Blade, Blunt, Bow, Headgear, Armour) load without config errors, with no effect and a fixed 10% start and 30% cap", Fixtures.Ideology),
        new PlannedCase(ConfigRules, Levels.Mechanical, "a Runic def with an effect or a start at or above its cap is a config error, an Ancient def with no effect is still one, and a Runic def needs no percent range"),
        new PlannedCase(RunicChain, Levels.Mechanical, "a Runic tradition's fragments exist, its study teaches it, a dev-action tag reforges it onto an item of its category with a relic part, and the info card shows its 10% start", Fixtures.NeedsFlavour(LostFlavour.Runic)),
        new PlannedCase(RunicLate, Levels.Mechanical, "a save that drew its Ancient traditions but no Runic ones draws 1-2 Runic on its first load with Ideology, and leaves the Ancient ones as they were", Fixtures.Ideology),
        new PlannedCase(RunicOnce, Levels.Mechanical, "the load after that draws nothing again"),
        new PlannedCase(RunicGone, Levels.Mechanical, "a Runic tag and a drawn Runic tradition whose def is gone survive a reload, and the effects, info card, chain and study code read them without error"),
        new PlannedCase(Deeds, Levels.Mechanical, "a Runic def with no deed counts 50 kills on a weapon and 60 days worn on apparel, and a deed that does not fit its category is a config error", Fixtures.NeedsFlavour(LostFlavour.Runic)),
        new PlannedCase(Kills, Levels.Mechanical, "killing a hostile person or mechanoid with a wielded Runic weapon counts a kill and the bonus climbs from 10% with the stat; an animal, a prisoner, an execution and a death with no damage don't count", Fixtures.NeedsFlavour(LostFlavour.Runic)),
        new PlannedCase(Transfer, Levels.Mechanical, "growth stays with the weapon when a raider wields it and keeps counting; a copy starts fresh; reforging the tag off and on again starts it at 10%", Fixtures.NeedsFlavour(LostFlavour.Runic)),
        new PlannedCase(GrowthCard, Levels.PlayerWorkflow, "the info card shows the current bonus, the cap and the kill progress, \"18% of 30% (22 / 50 kills)\"", Fixtures.NeedsFlavour(LostFlavour.Runic)),
        new PlannedCase(Cap, Levels.Mechanical, "the 50th kill takes the bonus to its 30% cap, one awakening letter names the weapon, a further kill changes nothing and the card says fully awakened", Fixtures.NeedsFlavour(LostFlavour.Runic)),
        new PlannedCase(Named, Levels.Mechanical, "an item that reaches its cap earns a name shown in its label, the awakening letter and the info card, with its bonus unchanged, and an awakened tag with no name is named on load", Fixtures.NeedsFlavour(LostFlavour.Runic)),
        new PlannedCase(NameReforged, Levels.Mechanical, "reforging the Runic tag off removes the name, and awakening it again gives it one", Fixtures.NeedsFlavour(LostFlavour.Runic)),
        new PlannedCase(NameRelic, Levels.Mechanical, "a relic that awakens keeps its relic label and shows the Runic name on its info card and in the letter", Fixtures.NeedsFlavour(LostFlavour.Runic)),
        new PlannedCase(Others, Levels.Mechanical, "Ancient, faction and colony tags keep their stored bonus and never grow", Fixtures.NeedsFlavour(LostFlavour.Runic)),
        new PlannedCase(GrowthReload, Levels.Mechanical, "after save and load a grown weapon keeps its kills and bonus, an awakened one stays awakened, and a kill after sends no second letter", Fixtures.NeedsFlavour(LostFlavour.Runic)),
        new PlannedCase(WornDays, Levels.Mechanical, "worn Runic apparel gains a day per 60000 ticks worn, by anyone and across a change of wearer, none while lying on the map; the card shows \"11% of 30% (3 / 60 days worn)\"", Fixtures.NeedsFlavour(LostFlavour.Runic)),
        new PlannedCase(WornCap, Levels.Mechanical, "the 60th day worn takes the bonus to its 30% cap, one awakening letter names the item, a further day changes nothing and the card says fully awakened", Fixtures.NeedsFlavour(LostFlavour.Runic)),
        new PlannedCase(WornReload, Levels.Mechanical, "after save and load worn apparel keeps its days, its part-day and its bonus", Fixtures.NeedsFlavour(LostFlavour.Runic)),
        new PlannedCase(LongRange, Levels.Mechanical, "a Runic Bow counts a kill from at least three quarters of its range and not a closer one, an animal, prisoner or execution at range doesn't, the card shows long-range kill progress and the 30th awakens it", Fixtures.NeedsFlavour(LostFlavour.Runic)),
        new PlannedCase(HitsReduced, Levels.Mechanical, "a hostile raider's hit that the war-coat deflects or halves counts one hit (once per hit, through the real damage path too), a hit that passes through counts none", Fixtures.NeedsFlavour(LostFlavour.Runic)),
        new PlannedCase(HitsNotCounted, Levels.Mechanical, "hits from a hostile animal, a colonist, fire with no attacker and a hit under 5 damage never count", Fixtures.NeedsFlavour(LostFlavour.Runic)),
        new PlannedCase(HitsOuter, Levels.Mechanical, "a hit that armour worn over the war-coat deflects, so never reaches it, does not count for it", Fixtures.NeedsFlavour(LostFlavour.Runic)),
        new PlannedCase(HitsNoDays, Levels.Mechanical, "worn days add nothing to the war-coat, while the Runic helmet still grows with days worn", Fixtures.NeedsFlavour(LostFlavour.Runic)),
        new PlannedCase(HitsCard, Levels.Mechanical, "the card shows \"18% of 30% (40 / 100 hits absorbed)\", a second wearer keeps the hits and adds more, and the 100th hit awakens it with one letter", Fixtures.NeedsFlavour(LostFlavour.Runic)),
        new PlannedCase(HitsReload, Levels.Mechanical, "after save and load the war-coat keeps its hits and bonus", Fixtures.NeedsFlavour(LostFlavour.Runic)),
        new PlannedCase(VoidDefs,Levels.Mechanical, "with Anomaly at least nine Void defs (Blade and Blunt Lifedrain, Pistol and Rifle Agony, Armour and Clothing Regrowth, Headgear Unblinking, Shotgun Marked, Utility Shroud) load without config errors, each with 3 fragments and a 20-25% rolled size, and each effect fits only its categories", Fixtures.Anomaly),
        new PlannedCase(VoidDraw, Levels.Mechanical, "the world drew 1-2 Void traditions without repeats with Anomaly content enabled; under the disabled playstyle none are drawn and the flavour is not marked drawn, and switching back draws them on the next load, once", Fixtures.Anomaly),
        new PlannedCase(VoidLoot, Levels.Mechanical, "with only Void traditions unstarted nothing drops from loot or a terminal, and an ancient danger's drops never start a Void chain", Fixtures.NeedsFlavour(LostFlavour.Void)),
        new PlannedCase(VoidChain, Levels.Mechanical, "a Void tradition's fragments exist, its study teaches it, a dev-action tag reforges it onto an item of its category, and the info card shows its bonus and effect name", Fixtures.NeedsFlavour(LostFlavour.Void)),
        new PlannedCase(VoidShard, Levels.Mechanical, "a Void reforge is refused with no shard in reach (a relic part and seals do not help) and the reason names the shard; two Void picks share the shard count, an Ancient pick does not; completing it uses up one shard and leaves the relic part", Fixtures.NeedsFlavour(LostFlavour.Void)),
        new PlannedCase(VoidLate, Levels.Mechanical, "a save that drew its other flavours but no Void ones draws 1-2 Void on its first load with Anomaly content, and leaves the rest as they were", Fixtures.Anomaly),
        new PlannedCase(VoidGone, Levels.Mechanical, "a Void tag and a drawn Void tradition whose def is gone survive a reload, and the effects, info card, chain and study code read them without error"),
        new PlannedCase(ArchDefs, Levels.Mechanical, "at least eight Archotech defs (two Rifle: Psychic daze and Mindsight, Blade and Pistol Psychic panic, two Headgear with Psychic attunement and Calm mind, Armour Psychic ward, Utility Soothe aura) load without a DLC and without config errors, each with 4 fragments and a 25-30% rolled size, a def with 2 fragments is a config error, and each effect fits only its categories"),
        new PlannedCase(ArchDraw, Levels.Mechanical, "the new world drew exactly one Archotech tradition besides its other flavours, no def twice, with its bonus inside 25-30%, and the draw is marked done"),
        new PlannedCase(ArchLoot, Levels.Mechanical, "with only the Archotech tradition unstarted nothing drops from loot or a terminal, and a long run of drops never starts an Archotech chain"),
        new PlannedCase(ArchChain, Levels.Mechanical, "the Archotech tradition's four fragments exist, its study teaches it, a dev-action tag reforges it onto an item of its category, it spends a persona core, and the info card shows its bonus and effect name"),
        new PlannedCase(ArchCore, Levels.Mechanical, "an Archotech reforge is refused with no persona core in reach (a relic part, a shard and seals do not help) and the reason and hint name the persona core; it shares no count with an Ancient pick; completing it uses up one persona core and leaves the relic part"),
        new PlannedCase(ArchLate, Levels.Mechanical, "a save with an Ancient chain in progress and no Archotech tradition draws exactly one on its first load, and its Ancient traditions and chain are as they were"),
        new PlannedCase(ArchReload, Levels.Mechanical, "after save and load the world still has the same single Archotech tradition, marked drawn"),
    };

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        yield return Wait.Ticks(2);
        var colony = ColonyTraditions.Current;
        var lost = LostTraditions.Current;
        var defs = DefDatabase<LostTraditionDef>.AllDefsListForReading;

        if (index == 1)
        {
            var c = ctx.Begin(Reload);
            if (!Kit.Require(ctx, Reload, (lost != null && colony != null, "the components are on the loaded world"))) yield break;
            c.Observe("before", ctx.Recall("drawn")).Observe("after", Fingerprint(lost.Drawn));
            c.Step(Fingerprint(lost.Drawn) == ctx.Recall("drawn"), "the world has the same lost traditions as before the save");
            var taught = lost.Drawn.FirstOrDefault(t => t.lostDefName == ctx.Recall("taught"));
            c.Step(taught != null && colony.Knows(taught), "the colony still knows the lost tradition it was taught");
            c.Step(colony.Known.Any(k => k.IsLost && k.Lost != null && k.SameAs(taught)), "the known copy is still a lost tradition that resolves to its def");
            var item = ById(ctx.Recall("lostItem"));
            var tag = item == null ? null : CompMakerTags.Of(item)?.Tags.FirstOrDefault(t => t.IsLost);
            c.Step(tag != null && tag.SameAs(taught) && tag.Bonus != null && tag.percent == taught.percent, "the tagged item still carries the lost tradition at its size");
            if (ModsConfig.IdeologyActive) c.Step(lost.Drawn.Any(t => t.Lost?.flavour == LostFlavour.Runic) && lost.HasDrawnFlavour(LostFlavour.Runic), "the drawn Runic traditions are still there after the reload");
            c.Step(tag != null && tag.CurrentPercent == taught.percent, "the Ancient tag's bonus is still its rolled size");
            c.Conclude();

            if (ctx.Applies(GrowthReload))
            {
                var g = ctx.Begin(GrowthReload);
                var grown = ById(ctx.Recall("grownItem"));
                var grownTag = grown == null ? null : CompMakerTags.Of(grown)?.Tags.FirstOrDefault(t => t.Grows);
                g.Observe("grown", grownTag == null ? "none" : grownTag.deeds + " deeds, " + grownTag.CurrentPercent + "%");
                g.Step(grownTag != null && grownTag.deeds == 22 && !grownTag.awakened && grownTag.CurrentPercent == 18, "the weapon on the ground still has 22 kills and an 18% bonus");
                g.Step(grown != null && Fixtures.Line(Fixtures.Card(grown), GrowthLabel) == "18% of 30% (22 / 50 kills)", "its info card still shows the progress");
                var wielder = Find.CurrentMap.mapPawns.AllPawnsSpawned.FirstOrDefault(p => p.thingIDNumber.ToString() == ctx.Recall("wielder"));
                var held = wielder?.equipment?.Primary;
                var heldTag = held == null ? null : CompMakerTags.Of(held)?.Tags.FirstOrDefault(t => t.Grows);
                g.Step(heldTag != null && heldTag.deeds == 50 && heldTag.awakened && heldTag.CurrentPercent == 30, "the wielded weapon is still fully awakened at 30%");
                g.Step(held != null && Fixtures.Line(Fixtures.Card(held), GrowthLabel) == "30%, fully awakened", "its info card still says fully awakened");
                g.Step(heldTag != null && heldTag.runicName == ctx.Recall("awakeName") && held.LabelCap.ToString().Contains(heldTag.runicName), "it keeps its name through the save, in its label");
                int letters = AwakeningLetters();
                if (wielder != null && held != null) Slay(SpawnHostile(wielder.Position + new IntVec3(1, 0, 0)), wielder);
                g.Step(heldTag != null && heldTag.deeds == 50 && AwakeningLetters() == letters, "a kill after the reload sends no second letter");
                g.Conclude();
            }

            if (ctx.Applies(WornReload))
            {
                var g = ctx.Begin(WornReload);
                var worn = ById(ctx.Recall("wornItem"));
                var wornTag = worn == null ? null : CompMakerTags.Of(worn)?.Tags.FirstOrDefault(t => t.Grows);
                g.Observe("worn", wornTag == null ? "none" : wornTag.deeds + " days, " + wornTag.wornTicks + " ticks, " + wornTag.CurrentPercent + "%");
                g.Step(wornTag != null && wornTag.deeds == 22 && wornTag.wornTicks == 12345 && !wornTag.awakened && wornTag.CurrentPercent == 17, "the helmet still has 22 days, its part-day and a 17% bonus");
                g.Step(worn != null && Fixtures.Line(Fixtures.Card(worn), HelmLabel) == "17% of 30% (22 / 60 days worn)", "its info card still shows the progress");
                g.Conclude();
            }

            if (ctx.Applies(HitsReload))
            {
                var g = ctx.Begin(HitsReload);
                var coat = ById(ctx.Recall("coatItem"));
                var coatTag = coat == null ? null : CompMakerTags.Of(coat)?.Tags.FirstOrDefault(t => t.Grows);
                g.Observe("coat", coatTag == null ? "none" : coatTag.deeds + " hits, " + coatTag.CurrentPercent + "%");
                g.Step(coatTag != null && coatTag.deeds == 40 && !coatTag.awakened && coatTag.CurrentPercent == 18, "the war-coat still has 40 hits and an 18% bonus");
                g.Step(coat != null && Fixtures.Line(Fixtures.Card(coat), CoatLabel) == "18% of 30% (40 / 100 hits absorbed)", "its info card still shows the progress");
                g.Conclude();
            }

            {
                var g = ctx.Begin(RunicGone);
                var ghost = lost.Drawn.FirstOrDefault(t => t.lostDefName == Ghost);
                g.Step(ghost != null && ghost.IsLost && ghost.Lost == null, "the drawn Runic tradition with no def loaded and kept its name");
                var ghostItem = ById(ctx.Recall("ghostItem"));
                var ghostTag = ghostItem == null ? null : CompMakerTags.Of(ghostItem)?.Tags.FirstOrDefault(t => t.lostDefName == Ghost);
                g.Step(ghostTag != null && ghostTag.Lost == null, "the item still carries the tag whose def is gone");
                if (ghostItem != null)
                {
                    g.Step(LostEffects.Of(ghostItem).Count == 0 && !LostEffects.Has(ghostItem, LostEffect.Bleed), "the tag gives no effect");
                    var ghostBonus = ghostTag?.Bonus;
                    g.Step(ghostBonus != null && ghostBonus.kind == BonusKind.Stat && CompMakerTags.Of(ghostItem).FactorFor(ghostBonus.stat, ghostBonus.wearer) == 1f
                        || ghostBonus != null && ghostBonus.kind != BonusKind.Stat && CompMakerTags.Of(ghostItem).MeleePenetrationFactor() == 1f, "the tag gives no stat either");
                    var stats = ghostItem.SpecialDisplayStats().ToList();
                    foreach (var entry in stats) { var _ = entry.ValueString + entry.GetExplanationText(StatRequest.ForEmpty()); }
                    g.Step(stats.Count > 0, "the info card reads without error");
                }
                g.Step(LostChains.Current.Unstarted().All(d => d != null), "the chain code skips the drawn tradition without a def");
                LostStudies.NextToStudy(Find.CurrentMap);
                g.Step(!LostStudies.CanStudy(Find.CurrentMap, ghost), "the colony cannot study it");
                g.Conclude();
            }

            {
                var g = ctx.Begin(VoidGone);
                var ghost = lost.Drawn.FirstOrDefault(t => t.lostDefName == GhostVoid);
                if (ModsConfig.AnomalyActive) g.Step(lost.Drawn.Any(t => t.Lost?.flavour == LostFlavour.Void) && lost.HasDrawnFlavour(LostFlavour.Void), "the drawn Void traditions are still there after the reload");
                g.Step(ghost != null && ghost.IsLost && ghost.Lost == null, "the drawn Void tradition with no def loaded and kept its name");
                var ghostItem = ById(ctx.Recall("voidGhostItem"));
                var ghostTag = ghostItem == null ? null : CompMakerTags.Of(ghostItem)?.Tags.FirstOrDefault(t => t.lostDefName == GhostVoid);
                g.Step(ghostTag != null && ghostTag.Lost == null, "the item still carries the Void tag whose def is gone");
                if (ghostItem != null)
                {
                    g.Step(LostEffects.Of(ghostItem).Count == 0 && !LostEffects.Has(ghostItem, LostEffect.Lifedrain), "the tag gives no effect");
                    var stats = ghostItem.SpecialDisplayStats().ToList();
                    foreach (var entry in stats) { var _ = entry.ValueString + entry.GetExplanationText(StatRequest.ForEmpty()); }
                    g.Step(stats.Count > 0, "the info card reads without error");
                }
                g.Step(LostChains.Current.Unstarted().All(d => d != null) && LostChains.Current.UnstartedFromLoot().All(d => d != null), "the chain code skips the drawn tradition without a def");
                g.Conclude();
            }

            {
                var r = ctx.Begin(ArchReload);
                var arch = lost.Drawn.Where(t => t.Lost?.flavour == LostFlavour.Archotech).ToList();
                r.Step(arch.Count == 1 && lost.HasDrawnFlavour(LostFlavour.Archotech), "exactly one Archotech tradition is still drawn, and the flavour is marked drawn");
                r.Step(Fingerprint(lost.Drawn.Where(t => t.Lost != null)) == ctx.Recall("drawnWithDefs"), "the whole draw, Archotech included, is as it was before the save");
                r.Conclude();
            }

            // A save from before lost traditions has no such component; the next load must add it and draw.
            Find.World.components.Remove(lost);
            yield return Wait.Reload();
            yield break;
        }

        if (index == 2)
        {
            var c = ctx.Begin(OldSave);
            c.Step(lost != null && lost.HasDrawn, "the world without lost traditions drew them on load");
            if (lost != null) CheckDraw(c, lost.Drawn, defs);
            c.Observe("first draw", ctx.Recall("drawn")).Observe("this draw", lost == null ? "" : Fingerprint(lost.Drawn));
            var faction = Find.FactionManager.AllFactionsListForReading.FirstOrDefault(f => f.loadID.ToString() == ctx.Recall("faction"));
            var specialty = faction == null ? null : MakersMarkWorld.Current.SpecialtyOf(faction);
            if (!Kit.Require(ctx, OldSave, (specialty != null, "the faction and its specialty are still there"))) yield break;
            var factionMade = ById(ctx.Recall("factionItem"));
            var tags = factionMade == null ? null : CompMakerTags.Of(factionMade);
            c.Step(tags != null && tags.Has(specialty) && tags.Tags.All(t => !t.IsLost), "the faction-made item still carries its faction's tag, not a lost one");
            c.Step(colony.Knows(specialty) && colony.Known.Any(k => k.SameAs(specialty) && !k.IsLost), "the colony still knows the learned faction tradition");
            var ordered = ById(ctx.Recall("orderItem"));
            var order = ordered == null ? null : ReforgeOrders.Current.OrderFor(ordered);
            c.Step(order != null && order.picks.Count == 1 && order.picks[0].tradition.SameAs(specialty), "the reforge order is still there and still names the faction tradition");
            c.Conclude();

            // A save that drew its Ancient traditions before Runic ones existed: forget the Runic draw and reload.
            lost.Forget(LostFlavour.Runic);
            lost.Forget(LostFlavour.Void);
            lost.Forget(LostFlavour.Archotech);
            // An Ancient chain in progress: the late draw must leave it alone.
            var chains = LostChains.Current;
            chains.Clear();
            chains.LastDropTick = -1;
            var started = chains.DropFirst();
            if (!Kit.Require(ctx, ArchLate, (started != null, "an Ancient first fragment dropped to start a chain"))) yield break;
            GenPlace.TryPlaceThing(started, Find.CurrentMap.Center, Find.CurrentMap, ThingPlaceMode.Near);
            ctx.Remember("chainsBefore", ChainFingerprint(chains));
            c.Observe("ancient kept", Fingerprint(lost.Drawn));
            ctx.Remember("ancientOnly", Fingerprint(lost.Drawn));
            yield return Wait.Reload();
            yield break;
        }

        if (index == 3)
        {
            if (lost == null) { ctx.Begin(RunicLate).Step(false, "the lost traditions component exists"); yield break; }
            var ancient = lost.Drawn.Where(t => t.Lost?.flavour == LostFlavour.Ancient).ToList();
            if (ctx.Applies(RunicLate))
            {
                var c = ctx.Begin(RunicLate);
                c.Step(lost.HasDrawnFlavour(LostFlavour.Runic) && lost.HasDrawnFlavour(LostFlavour.Ancient), "the world has drawn both flavours");
                var runic = lost.Drawn.Where(t => t.Lost?.flavour == LostFlavour.Runic).ToList();
                c.Observe("drawn", Fingerprint(lost.Drawn));
                c.Step(Fingerprint(ancient) == ctx.Recall("ancientOnly"), "the Ancient traditions are the ones drawn before");
                c.Step(runic.Count >= 1 && runic.Count <= 2 && runic.Count == runic.Select(t => t.lostDefName).Distinct().Count(), "1-2 Runic traditions were drawn, no def twice");
                c.Step(runic.All(t => t.percent == 10), "each starts at 10%");
                c.Conclude();
            }
            ctx.Remember("lateDrawn", Fingerprint(lost.Drawn));

            if (ctx.Applies(VoidLate))
            {
                var v = ctx.Begin(VoidLate);
                var voids = lost.Drawn.Where(t => t.Lost?.flavour == LostFlavour.Void).ToList();
                v.Step(lost.HasDrawnFlavour(LostFlavour.Void), "the world has drawn the Void flavour");
                v.Step(voids.Count >= 1 && voids.Count <= 2 && voids.Count == voids.Select(t => t.lostDefName).Distinct().Count(), "1-2 Void traditions were drawn, no def twice");
                v.Step(voids.All(t => t.percent >= t.Lost.minPercent && t.percent <= t.Lost.maxPercent), "each rolled a size inside its def's range");
                v.Step(Fingerprint(ancient) == ctx.Recall("ancientOnly"), "the Ancient traditions are still the ones drawn before");
                v.Conclude();
            }

            var a = ctx.Begin(ArchLate);
            var arch = lost.Drawn.Where(t => t.Lost?.flavour == LostFlavour.Archotech).ToList();
            a.Step(lost.HasDrawnFlavour(LostFlavour.Archotech), "the world has drawn the Archotech flavour");
            a.Step(arch.Count == 1, "exactly one Archotech tradition was drawn");
            a.Step(arch.All(t => t.percent >= 25 && t.percent <= 30), "it rolled a size inside 25-30%");
            a.Step(Fingerprint(ancient) == ctx.Recall("ancientOnly"), "the Ancient traditions are still the ones drawn before");
            a.Step(ChainFingerprint(LostChains.Current) == ctx.Recall("chainsBefore") && LostChains.Current.Chains.Count == 1, "the Ancient chain in progress is as it was, and no chain was started");
            a.Conclude();
            yield return Wait.Reload();
            yield break;
        }

        if (index == 4)
        {
            var c = ctx.Begin(RunicOnce);
            c.Step(lost != null && Fingerprint(lost.Drawn) == ctx.Recall("lateDrawn"), "the next load draws nothing again");
            c.Conclude();
            yield break;
        }

        {
            var c = ctx.Begin(Canary);
            c.Step(defs.Count >= 2, "the lost tradition defs are loaded");
            c.Step(defs.All(d => !d.ConfigErrors().Any()), "no lost tradition def has a config error");
            var weave = defs.FirstOrDefault(d => d.defName == "MakersMark_Lost_LongNightWeave");
            c.Step(weave != null && weave.minPercent == 25 && weave.maxPercent == 35 && Enumerable.Range(0, 50).All(_ => { int p = weave.Roll().percent; return p >= 25 && p <= 35; }), "the Weave of the Long Night rolls 25-35%");
            c.Step(lost != null && colony != null, "the lost traditions and colony traditions components exist");
            if (lost == null || colony == null) yield break;
            c.Conclude();
        }

        {
            var c = ctx.Begin(Draw);
            c.Step(lost.HasDrawn, "the new world has drawn");
            CheckDraw(c, lost.Drawn, defs);
            c.Step(lost.Drawn.All(t => !colony.Knows(t)), "the colony knows none of them yet");
            c.Conclude();
        }

        var taughtLost = lost.Drawn[0];
        var category = taughtLost.category;
        var map = ctx.Map;
        var area = Kit.Area(ctx, 9, 7);
        {
            var c = ctx.Begin(NoCraft);
            c.Observe("lost tradition", taughtLost.lostDefName + " " + category + " " + taughtLost.Describe());
            // What the dev action does.
            c.Step(colony.Learn(taughtLost) && colony.Knows(taughtLost), "the colony learned the lost tradition");
            var master = Kit.Worker(ctx, area.CenterCell, WorkTypeDefOf.Crafting, SkillDefOf.Crafting);
            master.story.traits.GainTrait(new Trait(MakersMarkTraitDefOf.MakersMark_MasterCraftsman, 0, true));
            var plain = Kit.Worker(ctx, area.CenterCell + new IntVec3(2, 0, 0), WorkTypeDefOf.Crafting, SkillDefOf.Crafting);
            c.Step(ColonyTraditions.IsColonyMaster(master) && !ColonyTraditions.IsColonyMaster(plain), "one crafter is a colony master and one is not");
            var def = Gear(category).FirstOrDefault();
            if (!Kit.Require(ctx, NoCraft, (def != null, "the category has gear that takes tags"))) yield break;
            var byMaster = Make(def);
            MakerRecords.Stamp(byMaster, Faction.OfPlayer, master, Faction.OfPlayer.Name, null, master.Name.ToStringFull);
            c.Step(CompMakerTags.Of(byMaster)?.Tags.Any(t => t.IsLost) == false, "the master's craft carries no lost tradition: it goes on by reforging only");
            var byPlain = Make(def);
            MakerRecords.Stamp(byPlain, Faction.OfPlayer, plain, Faction.OfPlayer.Name, null, plain.Name.ToStringFull);
            c.Step(CompMakerTags.Of(byPlain)?.Tags.Count == 0, "the non-master's craft carries no tag");
            c.Conclude();
        }

        Thing tagged = null;
        {
            var c = ctx.Begin(AnyEra);
            var gear = Gear(category).OrderBy(d => d.techLevel).ToList();
            var lowest = gear.FirstOrDefault();
            var highest = gear.LastOrDefault();
            if (!Kit.Require(ctx, AnyEra, (lowest != null, "the category has gear that takes tags"))) yield break;
            c.Observe("lowest", lowest.defName + " " + lowest.techLevel).Observe("highest", highest.defName + " " + highest.techLevel);
            foreach (var def in new[] { lowest, highest })
            {
                c.Step(taughtLost.AppliesTo(def) && taughtLost.AppliesForColony(def), def.defName + " (" + def.techLevel + ") is within the lost tradition's reach");
                var item = Make(def);
                var tags = CompMakerTags.Of(item);
                var report = LostTraditionsDebug.Tag(item, taughtLost);
                c.Step(report.Accepted && tags.Tags.Count == 1 && tags.Tags[0].IsLost, def.defName + " takes the lost tradition from the tagging dev action (" + report.Reason + ")");
            }
            var otherCategory = DefDatabase<ThingDef>.AllDefsListForReading.First(d => GearClassifier.TakesTags(d) && GearClassifier.Classify(d) != category
                && typeof(ThingWithComps).IsAssignableFrom(d.thingClass));
            c.Step(!LostTraditionsDebug.Tag(Make(otherCategory), taughtLost).Accepted, "the dev action refuses " + otherCategory.defName + ", outside the lost tradition's category");
            var unknown = lost.Drawn.FirstOrDefault(t => !colony.Knows(t));
            if (unknown != null)
            {
                var fits = Gear(unknown.category).First();
                c.Step(!LostTraditionsDebug.Tag(Make(fits), unknown).Accepted, "the dev action refuses a lost tradition the colony does not know");
            }

            // A normal item has one slot, and the lost tag fills it.
            var normal = Make(lowest);
            normal.TryGetComp<CompQuality>()?.SetQuality(QualityCategory.Normal, ArtGenerationContext.Colony);
            var normalTags = CompMakerTags.Of(normal);
            var rival = Find.FactionManager.AllFactionsListForReading.First(f => !f.IsPlayer && MakersMarkWorld.CanSpecialise(f));
            var sameStat = new Tradition(rival, category, taughtLost.Bonus, 12) { techLevel = TechLevel.Archotech };
            c.Step(LostTraditionsDebug.Tag(normal, taughtLost).Accepted && !LostTraditionsDebug.Tag(normal, taughtLost).Accepted, "a Normal item takes the lost tag once");
            c.Step(!normalTags.Add(sameStat) && normalTags.Tags.Count == 1, "a Normal item holding the lost tag has no slot left for a faction tag");

            // An Excellent item has two; a faction tag on the same stat counts at half beside the stronger lost one.
            tagged = Make(lowest);
            tagged.TryGetComp<CompQuality>()?.SetQuality(QualityCategory.Excellent, ArtGenerationContext.Colony);
            var tags2 = CompMakerTags.Of(tagged);
            c.Step(tags2.Add(sameStat) && LostTraditionsDebug.Tag(tagged, taughtLost).Accepted, "an Excellent item takes a faction tag and then the lost tag from the dev action");
            c.Observe("shares", tags2.ShareOf(0) + " / " + tags2.ShareOf(1));
            c.Step(tags2.ShareOf(1) == 1f && tags2.ShareOf(0) == 0.5f, "the lost tag counts in full and the weaker faction tag on the same stat at half");
            c.Conclude();
        }

        {
            var c = ctx.Begin(OneOff);
            var oneOffs = DefDatabase<ThingDef>.AllDefsListForReading.Where(d => GearClassifier.Classify(d) != GearCategory.None && GearClassifier.IsOneOff(d)
                && typeof(ThingWithComps).IsAssignableFrom(d.thingClass)).ToList();
            c.Observe("oneOffDefs", string.Join(", ", oneOffs.Select(d => d.defName)));
            // Unique and persona weapons come with DLC (Royalty, Ideology relics); a mod set with none has nothing to check.
            if (oneOffs.Count == 0) c.NotApplicable("this mod set has no unique or persona weapons");
            else
            {
                c.Step(oneOffs.Count > 0, "the game has unique or persona weapons to check");
                foreach (var def in oneOffs)
                {
                    var weapon = ThingMaker.MakeThing(def, GenStuff.DefaultStuffFor(def));
                    c.Step(CompMakerTags.Of(weapon) == null, def.defName + " has no tag comp");
                    // A known lost tradition of the weapon's own category, so only the exclusion can keep it off.
                    var known = lost.Drawn.FirstOrDefault(t => t.category == GearClassifier.Classify(def));
                    if (known == null) continue;
                    colony.Learn(known);
                    c.Step(!LostTraditionsDebug.Tag(weapon, known).Accepted, def.defName + " is refused by the tagging dev action for the known " + known.lostDefName);
                }
                c.Conclude();
            }
        }

        {
            var c = ctx.Begin(Card);
            var entry = tagged.SpecialDisplayStats().FirstOrDefault(e => e.LabelCap.ToString() == "Traits");
            string value = entry?.ValueString ?? "";
            string explanation = entry?.GetExplanationText(StatRequest.ForEmpty()) ?? "";
            string name = DefDatabase<LostTraditionDef>.GetNamed(taughtLost.lostDefName).LabelCap;
            c.Observe("value", value).Observe("explanation", explanation);
            c.Step(value.Contains("+" + taughtLost.percent + "%"), "the Traits line shows the lost tradition's bonus");
            c.Step(explanation.Contains(name + " (") && explanation.Contains(taughtLost.Describe()), "the Traits explanation names the lost tradition with its bonus");
            c.Conclude();
        }

        if (ctx.Applies(RunicDefs))
        {
            var c = ctx.Begin(RunicDefs);
            var runicDefs = defs.Where(d => d.flavour == LostFlavour.Runic).ToList();
            c.Observe("ideology", ModsConfig.IdeologyActive).Observe("runic", string.Join(", ", runicDefs.Select(d => d.defName)));
            c.Step(ModsConfig.IdeologyActive, "Ideology is active in this mod set");
            c.Step(runicDefs.Count == 6, "six Runic defs loaded");
            c.Step(runicDefs.All(d => !d.ConfigErrors().Any()), "no Runic def has a config error");
            c.Step(runicDefs.Count(d => d.category == GearCategory.Blade) == 2 && new[] { GearCategory.Blunt, GearCategory.Bow, GearCategory.Headgear, GearCategory.Armour }.All(g => runicDefs.Count(d => d.category == g) == 1),
                "two Blade and one each of Blunt, Bow, Headgear and Armour");
            c.Step(runicDefs.All(d => d.lostEffect == LostEffect.None && d.startPercent == 10 && d.capPercent == 30 && d.fragments >= 2), "none has an effect, each starts at 10% and caps at 30%, with 2 or more fragments");
            c.Step(runicDefs.All(d => d.Roll().percent == 10), "a Runic tradition always rolls its 10% start");
            c.Step(runicDefs.All(d => !string.IsNullOrWhiteSpace(d.label) && !string.IsNullOrWhiteSpace(d.description)), "each has a name and lore");
            c.Conclude();
        }

        {
            var c = ctx.Begin(ConfigRules);
            var bonus = DefDatabase<CraftBonusDef>.GetNamed("MakersMark_Blade_Damage");
            LostTraditionDef Probe(LostFlavour flavour, LostEffect effect, int start = 10, int cap = 30, int min = 0, int max = 0) =>
                new LostTraditionDef { defName = "Probe", label = "probe", description = "probe", flavour = flavour, category = GearCategory.Blade, bonus = bonus, lostEffect = effect, startPercent = start, capPercent = cap, minPercent = min, maxPercent = max };
            c.Step(!Probe(LostFlavour.Runic, LostEffect.None).ConfigErrors().Any(), "a Runic def with no effect and no percent range passes");
            c.Step(Probe(LostFlavour.Runic, LostEffect.Bleed).ConfigErrors().Any(), "a Runic def with an effect fails");
            c.Step(Probe(LostFlavour.Runic, LostEffect.None, 30, 30).ConfigErrors().Any(), "a Runic def whose start is not below its cap fails");
            c.Step(Probe(LostFlavour.Ancient, LostEffect.None, 10, 30, 20, 25).ConfigErrors().Any(), "an Ancient def with no effect still fails");
            c.Step(Probe(LostFlavour.Ancient, LostEffect.Bleed, 10, 30, 0, 0).ConfigErrors().Any(), "an Ancient def with no percent range still fails");
            c.Step(!Probe(LostFlavour.Ancient, LostEffect.Bleed, 10, 30, 20, 25).ConfigErrors().Any(), "an Ancient def with an effect and a range passes");
            c.Conclude();
        }

        if (ctx.Applies(RunicChain))
        {
            var c = ctx.Begin(RunicChain);
            var runic = lost.Drawn.FirstOrDefault(t => t.Lost?.flavour == LostFlavour.Runic);
            if (!Kit.Require(ctx, RunicChain, (runic != null, "the world drew a Runic tradition"))) yield break;
            var def = runic.Lost;
            c.Observe("runic", def.defName + " " + def.category);
            var fragments = Enumerable.Range(1, def.fragments).Select(n => LostFragments.Make(def, n)).ToList();
            c.Step(fragments.Select(f => f.Number).Distinct().Count() == def.fragments && fragments.All(f => f.TraditionDef == def), "a fragment exists for each of its " + def.fragments + " numbers");
            // The one-off case above may already have taught it; finishing the study must leave it known either way.
            c.Step(LostStudies.Current.Advance(runic, 1f) && colony.Knows(runic),"finishing its study teaches the colony the Runic tradition");
            c.Step(runic.NeedsRelicPart, "reforging with it spends an ancient relic part");
            var gear = Gear(runic.category).FirstOrDefault(d => runic.AppliesForColony(d));
            if (!Kit.Require(ctx, RunicChain, (gear != null, "the category has gear that takes tags"))) yield break;
            var item = Make(gear);
            c.Step(LostTraditionsDebug.Tag(item, runic).Accepted && CompMakerTags.Of(item).Tags.Any(t => t.SameAs(runic)), "a dev-action reforge puts the Runic tag on " + gear.defName);
            var entry = item.SpecialDisplayStats().FirstOrDefault(e => e.LabelCap.ToString() == "Traits");
            c.Observe("value", entry?.ValueString ?? "");
            c.Step((entry?.ValueString ?? "").Contains("+10%"), "the info card shows the 10% start");
            c.Step(LostEffects.Of(item).Count == 0, "the tag carries no bespoke effect");
            c.Conclude();
        }

        // The growth cases share one setup, so they run together or skip together.
        if (LostFlavours.Active(LostFlavour.Runic))
        {
            RunicGrowthCases(ctx, area, defs);
            WornGrowthCases(ctx, area);
            LongRangeCases(ctx);
            WarCoatCases(ctx, area);
        }
        else
        {
            foreach (var id in new[] { Deeds, Kills, Transfer, GrowthCard, Cap, Named, NameReforged, NameRelic, Others, WornDays, WornCap, LongRange, HitsReduced, HitsNotCounted, HitsOuter, HitsNoDays, HitsCard })
                ctx.Applies(id);
        }

        if (ctx.Applies(VoidDefs))
        {
            var c = ctx.Begin(VoidDefs);
            var voidDefs = defs.Where(d => d.flavour == LostFlavour.Void).ToList();
            c.Observe("anomaly", ModsConfig.AnomalyActive).Observe("void", string.Join(", ", voidDefs.Select(d => d.defName)));
            c.Step(ModsConfig.AnomalyActive, "Anomaly is active in this mod set");
            c.Step(voidDefs.Count >= 9, "at least nine Void defs loaded");
            c.Step(voidDefs.All(d => !d.ConfigErrors().Any()), "no Void def has a config error");
            var expected = new[] { (GearCategory.Blade, LostEffect.Lifedrain), (GearCategory.Blunt, LostEffect.Lifedrain), (GearCategory.Pistol, LostEffect.Agony),
                (GearCategory.Rifle, LostEffect.Agony), (GearCategory.Armour, LostEffect.Regrowth), (GearCategory.Clothing, LostEffect.Regrowth), (GearCategory.Headgear, LostEffect.Unblinking), (GearCategory.Shotgun, LostEffect.Marked), (GearCategory.Utility, LostEffect.Shroud) };
            c.Step(expected.All(e => voidDefs.Count(d => d.category == e.Item1 && d.lostEffect == e.Item2) == 1), "one def each for Blade and Blunt (Lifedrain), Pistol and Rifle (Agony), Armour and Clothing (Regrowth), Headgear (Unblinking), Shotgun (Marked), Utility (Shroud)");
            c.Step(voidDefs.All(d => d.fragments == 3 && d.minPercent == 20 && d.maxPercent == 25), "each has 3 fragments and a 20-25% rolled size");
            c.Step(voidDefs.All(d => { int p = d.Roll().percent; return p >= 20 && p <= 25; }), "a rolled Void tradition lands inside its range");
            c.Step(voidDefs.All(d => !string.IsNullOrWhiteSpace(d.label) && !string.IsNullOrWhiteSpace(d.description)), "each has a name and lore");
            var cats = System.Enum.GetValues(typeof(GearCategory)).Cast<GearCategory>().Where(g => g != GearCategory.None).ToList();
            c.Step(cats.All(g => LostEffectsTable.Of(LostEffect.Lifedrain).Fits(g) == (g == GearCategory.Blade || g == GearCategory.Blunt)
                && LostEffectsTable.Of(LostEffect.Agony).Fits(g) == (g == GearCategory.Pistol || g == GearCategory.Rifle)
                && LostEffectsTable.Of(LostEffect.Regrowth).Fits(g) == (g == GearCategory.Armour || g == GearCategory.Clothing)
                && LostEffectsTable.Of(LostEffect.Unblinking).Fits(g) == (g == GearCategory.Headgear)
                && LostEffectsTable.Of(LostEffect.Marked).Fits(g) == (g == GearCategory.Shotgun || g == GearCategory.Bow)
                && LostEffectsTable.Of(LostEffect.Shroud).Fits(g) == (g == GearCategory.Utility)), "each Void effect fits only its own categories");
            var probe = new LostTraditionDef { defName = "Probe", label = "probe", description = "probe", flavour = LostFlavour.Void, category = GearCategory.Rifle,
                bonus = voidDefs.First(d => d.category == GearCategory.Rifle).bonus, lostEffect = LostEffect.Lifedrain, minPercent = 20, maxPercent = 25 };
            c.Step(probe.ConfigErrors().Any(), "a Void def with an effect that does not fit its category is a config error");
            c.Step(new LostTraditionDef { defName = "Probe2", label = "probe", description = "probe", flavour = LostFlavour.Void, category = GearCategory.Rifle, bonus = probe.bonus, minPercent = 20, maxPercent = 25 }.ConfigErrors().Any(), "a Void def with no effect is a config error, as an Ancient one");
            c.Conclude();
        }

        if (ctx.Applies(VoidDraw))
        {
            // The draw above has already run at world creation under the standard playstyle. Switch to the playstyle with no Anomaly
            // content and load as a save would: nothing is drawn and the flavour is not marked, then switching back draws it, once.
            var c = ctx.Begin(VoidDraw);
            var voids = lost.Drawn.Where(t => t.Lost?.flavour == LostFlavour.Void).ToList();
            c.Step(LostFlavours.AnomalyContentEnabled && LostFlavours.Active(LostFlavour.Void), "Void is active under the current playstyle");
            c.Step(voids.Count >= 1 && voids.Count <= 2 && voids.Count == voids.Select(t => t.lostDefName).Distinct().Count(), "the world drew 1-2 Void traditions, no def twice");
            string before = Fingerprint(lost.Drawn);
            var difficulty = Find.Storyteller.difficulty;
            var standard = difficulty.AnomalyPlaystyleDef;
            var off = DefDatabase<AnomalyPlaystyleDef>.AllDefsListForReading.FirstOrDefault(d => !d.enableAnomalyContent);
            if (!Kit.Require(ctx, VoidDraw, (off != null, "a playstyle without Anomaly content exists"))) yield break;
            try
            {
                lost.Forget(LostFlavour.Void);
                difficulty.AnomalyPlaystyleDef = off;
                c.Step(!LostFlavours.Active(LostFlavour.Void), "Void is inactive when the playstyle disables Anomaly content");
                lost.FinalizeInit(true);
                c.Step(!lost.HasDrawnFlavour(LostFlavour.Void) && lost.Drawn.All(t => t.Lost?.flavour != LostFlavour.Void), "a load under that playstyle draws no Void tradition and does not mark the flavour drawn");
            }
            finally
            {
                difficulty.AnomalyPlaystyleDef = standard;
            }
            lost.FinalizeInit(true);
            c.Step(lost.HasDrawnFlavour(LostFlavour.Void) && Fingerprint(lost.Drawn) == before, "the next load under the standard playstyle draws them again, the same ones");
            lost.FinalizeInit(true);
            c.Step(Fingerprint(lost.Drawn) == before, "and a load after that draws nothing more");
            c.Conclude();
        }

        if (ctx.Applies(VoidLoot))
        {
            var c = ctx.Begin(VoidLoot);
            var chains = LostChains.Current;
            var fragments = new List<LostFragment>();
            chains.Clear();
            // Start every non-Void tradition by hand, so only Void ones are left unstarted.
            var all = lost.Drawn.Select(t => t.Lost).Where(d => d != null).ToList();
            foreach (var d in all.Where(d => d.flavour != LostFlavour.Void))
            {
                var f = LostFragments.Make(d, 1);
                fragments.Add(f);
                ((List<LostChain>)HarmonyLib.AccessTools.Field(typeof(LostChains), "chains").GetValue(chains)).Add(new LostChain { traditionDefName = d.defName, step = ChainStep.Placed, firstFragment = f });
            }
            chains.LastDropTick = -1;
            c.Observe("unstarted", string.Join(", ", chains.Unstarted().Select(d => d.defName)));
            c.Step(chains.Unstarted().Count > 0 && chains.Unstarted().All(d => d.flavour == LostFlavour.Void), "only Void traditions are left unstarted");
            c.Step(chains.CooldownElapsed && !chains.CanDropFirst, "loot may not drop a first fragment, though the cooldown is over and a tradition is unstarted");
            c.Step(chains.DropFirst() == null && chains.Unstarted().Count > 0, "dropping one makes nothing and starts no Void chain");
            c.Step(!chains.TryDropAtTerminal(null, null) && chains.Chains.All(ch => ch.TraditionDef?.flavour != LostFlavour.Void), "a hacked terminal starts none either");
            foreach (var f in fragments) f.Destroy();
            chains.Clear();
            // With everything unstarted, a long run of drops never starts a Void chain.
            int voidDrops = 0, drops = 0;
            for (int i = 0; i < 40; i++)
            {
                chains.Clear();
                var f = chains.DropFirst();
                if (f == null) continue;
                drops++;
                if (f.TraditionDef.flavour == LostFlavour.Void) voidDrops++;
                f.Destroy();
            }
            c.Observe("drops", drops).Observe("voidDrops", voidDrops);
            c.Step(drops > 0 && voidDrops == 0, "forty drops with every tradition unstarted never started a Void one");
            chains.Clear();
            c.Conclude();
        }

        if (ctx.Applies(VoidChain))
        {
            var c = ctx.Begin(VoidChain);
            var voidTradition = lost.Drawn.FirstOrDefault(t => t.Lost?.flavour == LostFlavour.Void);
            if (!Kit.Require(ctx, VoidChain, (voidTradition != null, "the world drew a Void tradition"))) yield break;
            var def = voidTradition.Lost;
            c.Observe("void", def.defName + " " + def.category + " " + def.lostEffect);
            var fragments = Enumerable.Range(1, def.fragments).Select(n => LostFragments.Make(def, n)).ToList();
            c.Step(fragments.Select(f => f.Number).Distinct().Count() == def.fragments && fragments.All(f => f.TraditionDef == def), "a fragment exists for each of its " + def.fragments + " numbers");
            c.Step(LostStudies.Current.Advance(voidTradition, 1f) && colony.Knows(voidTradition), "finishing its study teaches the colony the Void tradition");
            c.Step(voidTradition.SupplyDef?.defName == "Shard" && !voidTradition.NeedsRelicPart, "reforging with it spends a shard, not a relic part");
            var gear = Gear(voidTradition.category).FirstOrDefault(d => voidTradition.AppliesForColony(d));
            if (!Kit.Require(ctx, VoidChain, (gear != null, "the category has gear that takes tags"))) yield break;
            var item = Make(gear);
            c.Step(LostTraditionsDebug.Tag(item, voidTradition).Accepted && CompMakerTags.Of(item).Tags.Any(t => t.SameAs(voidTradition)), "a dev-action reforge puts the Void tag on " + gear.defName);
            var stats = item.SpecialDisplayStats().ToList();
            var traits = stats.FirstOrDefault(e => e.LabelCap.ToString() == "Traits");
            var effect = stats.FirstOrDefault(e => e.LabelCap.ToString() == LostEffects.Label(def.lostEffect).CapitalizeFirst());
            c.Observe("value", traits?.ValueString ?? "").Observe("effect", effect?.LabelCap.ToString() ?? "");
            c.Step((traits?.ValueString ?? "").Contains("+" + voidTradition.percent + "%"), "the info card shows its rolled bonus");
            c.Step(effect != null && LostEffects.Of(item).Contains(def.lostEffect), "the info card shows its effect name, " + LostEffects.Label(def.lostEffect));
            c.Conclude();
        }

        if (ctx.Applies(VoidShard))
        {
            var c = ctx.Begin(VoidShard);
            var voidTradition = lost.Drawn.FirstOrDefault(t => t.Lost?.flavour == LostFlavour.Void);
            var ancient = lost.Drawn.FirstOrDefault(t => t.Lost?.flavour == LostFlavour.Ancient);
            if (!Kit.Require(ctx, VoidShard, (voidTradition != null && ancient != null, "the world drew a Void and an Ancient tradition"))) yield break;
            colony.Learn(voidTradition);
            var shardDef = DefDatabase<ThingDef>.GetNamedSilentFail("Shard");
            var partDef = DefDatabase<ThingDef>.GetNamedSilentFail("MakersMark_RelicPart");
            var smith = Kit.Worker(ctx, area.CenterCell + new IntVec3(3, 0, 2), WorkTypeDefOf.Crafting, SkillDefOf.Crafting);
            var gearDef = Gear(voidTradition.category).FirstOrDefault(d => voidTradition.AppliesForColony(d) && typeof(ThingWithComps).IsAssignableFrom(d.thingClass));
            if (!Kit.Require(ctx, VoidShard, (shardDef != null && partDef != null && gearDef != null, "Anomaly's shard and gear of the tradition's category exist"))) yield break;
            var item = ThingMaker.MakeThing(gearDef, gearDef.MadeFromStuff ? GenStuff.DefaultStuffFor(gearDef) : null);
            MakerRecords.Stamp(item, Faction.OfPlayer, smith, Faction.OfPlayer.Name, null, smith.Name.ToStringFull);
            GenSpawn.Spawn(item, area.CenterCell + new IntVec3(-3, 0, 2), map);
            var cost = Reforging.Cost(item);
            var materials = ThingMaker.MakeThing(cost.thingDef);
            materials.stackCount = System.Math.Min(cost.count * 3, cost.thingDef.stackLimit);
            GenSpawn.Spawn(materials, area.CenterCell + new IntVec3(-3, 0, 3), map);
            // A relic part, and a seal of every faction, stand on the map: neither may stand in for the shard.
            var part = ThingMaker.MakeThing(partDef);
            GenSpawn.Spawn(part, area.CenterCell + new IntVec3(-2, 0, 3), map);
            foreach (var f in Find.FactionManager.AllFactionsListForReading.Where(f => !f.IsPlayer))
                GenSpawn.Spawn(FactionSeals.Make(f, 1), area.CenterCell + new IntVec3(-1, 0, 3), map);

            var report = Reforging.CheckSupplies(item, voidTradition, map);
            c.Observe("report", report.Accepted ? "accepted" : report.Reason);
            c.Step(!report.Accepted && report.Reason == "MakersMark_ReforgeNoShard".Translate().Resolve(), "with no shard in reach the reforge is refused and the reason says a shard is missing");
            c.Step(Reforging.CheckAll(item, voidTradition, -1, map).Accepted == false, "the window's check refuses it as well");
            c.Step(report.Reason != Reforging.NoSupplyReason(ancient).Resolve() && "MakersMark_ShardHint".Translate().Resolve().Contains("Shard"), "the reason and hint name the shard, not the relic part");

            // A second Void tradition shares the shard count; an Ancient one does not.
            var otherVoid = Tradition.ForLost(defs.First(d => d.flavour == LostFlavour.Void && d.defName != voidTradition.lostDefName), 20);
            c.Step(voidTradition.SharesSupplyWith(otherVoid) && !voidTradition.SharesSupplyWith(ancient), "two Void traditions share the shard supply and an Ancient one does not");

            var shard = ThingMaker.MakeThing(shardDef);
            GenSpawn.Spawn(shard, area.CenterCell + new IntVec3(-2, 0, 2), map);
            c.Step(voidTradition.SupplyCount(map) == shard.stackCount && ancient.SupplyCount(map) == 1, "the Void supply counts shards and the Ancient one still counts relic parts");
            c.Step(Reforging.HasSupply(map, voidTradition, shard.stackCount) && !Reforging.HasSupply(map, otherVoid, shard.stackCount + 1), "two Void picks need two shards between them");
            c.Step(Reforging.CheckSupplies(item, voidTradition, map).Accepted, "with a shard in reach the supplies are enough");

            // The hauled supplies in a pawn's pack, as the reforge job leaves them: the shard goes, the relic part stays.
            var order = ReforgeOrders.Current;
            order.Place(item, voidTradition, -1);
            var pack = smith.inventory.innerContainer;
            pack.TryAdd(shard.SplitOff(1), 1);
            pack.TryAdd(part.SplitOff(1), 1);
            pack.TryAdd(materials.SplitOff(cost.count), cost.count);
            bool done = Reforging.Complete(smith, item, null);
            c.Step(done && CompMakerTags.Of(item).Has(voidTradition), "completing the reforge writes the Void tag");
            c.Step(!pack.Any(t => t.def == shardDef) && pack.Any(t => t.def == partDef), "it used up the shard and left the relic part");
            c.Conclude();
        }

        {
            var c = ctx.Begin(ArchDefs);
            var archDefs = defs.Where(d => d.flavour == LostFlavour.Archotech).ToList();
            c.Observe("archotech", string.Join(", ", archDefs.Select(d => d.defName)));
            c.Step(archDefs.Count >= 8, "at least eight Archotech defs loaded");
            c.Step(archDefs.All(d => !d.ConfigErrors().Any()), "no Archotech def has a config error");
            var expected = new[] { (GearCategory.Rifle, LostEffect.PsychicDaze), (GearCategory.Rifle, LostEffect.Mindsight), (GearCategory.Blade, LostEffect.PsychicPanic), (GearCategory.Headgear, LostEffect.PsychicAttunement),
                (GearCategory.Headgear, LostEffect.CalmMind), (GearCategory.Armour, LostEffect.PsychicWard), (GearCategory.Utility, LostEffect.SootheAura), (GearCategory.Pistol, LostEffect.PsychicPanic) };
            c.Step(expected.All(e => archDefs.Count(d => d.category == e.Item1 && d.lostEffect == e.Item2) == 1), "one def each for Rifle (daze and mindsight), Blade and Pistol (panic), Headgear (attunement and calm mind), Armour (ward) and Utility (soothe aura)");
            c.Step(archDefs.All(d => d.fragments == 4 && d.minPercent == 25 && d.maxPercent == 30), "each has 4 fragments and a 25-30% rolled size");
            c.Step(archDefs.All(d => { int p = d.Roll().percent; return p >= 25 && p <= 30; }), "a rolled Archotech tradition lands inside its range");
            c.Step(archDefs.All(d => !string.IsNullOrWhiteSpace(d.label) && !string.IsNullOrWhiteSpace(d.description)), "each has a name and lore");
            c.Step(archDefs.Select(d => d.category + "/" + d.bonus.defName + "/" + d.lostEffect).Distinct().Count() == archDefs.Count, "no category repeats a trait and effect pair");
            var cats = System.Enum.GetValues(typeof(GearCategory)).Cast<GearCategory>().Where(g => g != GearCategory.None).ToList();
            c.Step(cats.All(g => LostEffectsTable.Of(LostEffect.PsychicDaze).Fits(g) == g.IsWeapon()
                && LostEffectsTable.Of(LostEffect.PsychicPanic).Fits(g) == (g == GearCategory.Rifle || g == GearCategory.Blade || g == GearCategory.Pistol)
                && LostEffectsTable.Of(LostEffect.PsychicAttunement).Fits(g) == g.IsApparel() && LostEffectsTable.Of(LostEffect.PsychicWard).Fits(g) == g.IsApparel()
                && LostEffectsTable.Of(LostEffect.SootheAura).Fits(g) == (g == GearCategory.Headgear || g == GearCategory.Armour || g == GearCategory.Utility)
                && LostEffectsTable.Of(LostEffect.Mindsight).Fits(g) == (g == GearCategory.Rifle)
                && LostEffectsTable.Of(LostEffect.CalmMind).Fits(g) == (g == GearCategory.Headgear)), "each Archotech effect fits only its own categories");
            var first = archDefs[0];
            LostTraditionDef ArchProbe(int fragments) => new LostTraditionDef { defName = "Probe", label = "probe", description = "probe", flavour = LostFlavour.Archotech, category = first.category,
                bonus = first.bonus, lostEffect = first.lostEffect, minPercent = 25, maxPercent = 30, fragments = fragments };
            c.Step(ArchProbe(2).ConfigErrors().Any(), "an Archotech def with 2 fragments is a config error");
            c.Step(!ArchProbe(3).ConfigErrors().Any() && !ArchProbe(4).ConfigErrors().Any(), "an Archotech def with 3 or 4 fragments passes");
            c.Step(!new LostTraditionDef { defName = "Probe2", label = "probe", description = "probe", flavour = LostFlavour.Ancient, category = first.category, bonus = first.bonus, lostEffect = first.lostEffect, fragments = 2 }.ConfigErrors().Any(),
                "an Ancient def with 2 fragments still passes");
            c.Conclude();
        }

        {
            var c = ctx.Begin(ArchDraw);
            var arch = lost.Drawn.Where(t => t.Lost?.flavour == LostFlavour.Archotech).ToList();
            c.Observe("archotech", string.Join(", ", arch.Select(t => t.lostDefName + " " + t.percent + "%")));
            c.Step(arch.Count == 1, "the world drew exactly one Archotech tradition");
            c.Step(lost.HasDrawnFlavour(LostFlavour.Archotech) && LostFlavours.Active(LostFlavour.Archotech), "the flavour is active with no DLC condition (it has defs) and is marked drawn");
            c.Step(arch.All(t => t.percent >= 25 && t.percent <= 30), "its bonus is inside 25-30%");
            c.Step(lost.Drawn.Count(t => t.Lost?.flavour == LostFlavour.Ancient) >= 2, "the Ancient traditions are drawn alongside it");
            c.Step(lost.Drawn.Select(t => t.lostDefName).Distinct().Count() == lost.Drawn.Count, "no def is drawn twice");
            c.Conclude();
        }

        {
            var c = ctx.Begin(ArchLoot);
            var chains = LostChains.Current;
            var fragments = new List<LostFragment>();
            chains.Clear();
            // Start every other tradition by hand, so only the Archotech one is left unstarted.
            foreach (var d in lost.Drawn.Select(t => t.Lost).Where(d => d != null && d.flavour != LostFlavour.Archotech))
            {
                var f = LostFragments.Make(d, 1);
                fragments.Add(f);
                ((List<LostChain>)HarmonyLib.AccessTools.Field(typeof(LostChains), "chains").GetValue(chains)).Add(new LostChain { traditionDefName = d.defName, step = ChainStep.Placed, firstFragment = f });
            }
            chains.LastDropTick = -1;
            c.Observe("unstarted", string.Join(", ", chains.Unstarted().Select(d => d.defName)));
            c.Step(chains.Unstarted().Count == 1 && chains.Unstarted().All(d => d.flavour == LostFlavour.Archotech), "only the Archotech tradition is left unstarted");
            c.Step(chains.CooldownElapsed && !chains.CanDropFirst, "loot may not drop a first fragment, though the cooldown is over and a tradition is unstarted");
            c.Step(chains.DropFirst() == null && chains.Unstarted().Count == 1, "dropping one makes nothing and starts no Archotech chain");
            c.Step(!chains.TryDropAtTerminal(null, null) && chains.Chains.All(ch => ch.TraditionDef?.flavour != LostFlavour.Archotech), "a hacked terminal starts none either");
            foreach (var f in fragments) f.Destroy();
            chains.Clear();
            // With everything unstarted, a long run of drops never starts the Archotech chain.
            int archDrops = 0, drops = 0;
            for (int i = 0; i < 40; i++)
            {
                chains.Clear();
                var f = chains.DropFirst();
                if (f == null) continue;
                drops++;
                if (f.TraditionDef.flavour == LostFlavour.Archotech) archDrops++;
                f.Destroy();
            }
            c.Observe("drops", drops).Observe("archotechDrops", archDrops);
            c.Step(drops > 0 && archDrops == 0, "forty drops with every tradition unstarted never started an Archotech one");
            chains.Clear();
            c.Conclude();
        }

        {
            var c = ctx.Begin(ArchChain);
            var archTradition = lost.Drawn.FirstOrDefault(t => t.Lost?.flavour == LostFlavour.Archotech);
            if (!Kit.Require(ctx, ArchChain, (archTradition != null, "the world drew an Archotech tradition"))) yield break;
            var def = archTradition.Lost;
            c.Observe("archotech", def.defName + " " + def.category + " " + def.lostEffect);
            var fragments = Enumerable.Range(1, def.fragments).Select(n => LostFragments.Make(def, n)).ToList();
            c.Step(def.fragments == 4 && fragments.Select(f => f.Number).Distinct().Count() == 4 && fragments.All(f => f.TraditionDef == def), "a fragment exists for each of its 4 numbers");
            c.Step(LostStudies.Current.Advance(archTradition, 1f) && colony.Knows(archTradition), "finishing its study teaches the colony the Archotech tradition");
            c.Step(archTradition.SupplyDef?.defName == "AIPersonaCore" && !archTradition.NeedsRelicPart, "reforging with it spends a persona core, not a relic part");
            var gear = Gear(archTradition.category).FirstOrDefault(d => archTradition.AppliesForColony(d));
            if (!Kit.Require(ctx, ArchChain, (gear != null, "the category has gear that takes tags"))) yield break;
            var item = Make(gear);
            c.Step(LostTraditionsDebug.Tag(item, archTradition).Accepted && CompMakerTags.Of(item).Tags.Any(t => t.SameAs(archTradition)), "a dev-action reforge puts the Archotech tag on " + gear.defName);
            var stats = item.SpecialDisplayStats().ToList();
            var traits = stats.FirstOrDefault(e => e.LabelCap.ToString() == "Traits");
            var effect = stats.FirstOrDefault(e => e.LabelCap.ToString() == LostEffects.Label(def.lostEffect).CapitalizeFirst());
            c.Observe("value", traits?.ValueString ?? "").Observe("effect", effect?.LabelCap.ToString() ?? "");
            c.Step((traits?.ValueString ?? "").Contains("+" + archTradition.percent + "%") && archTradition.percent >= 25 && archTradition.percent <= 30, "the info card shows its bonus, between 25 and 30%");
            c.Step(effect != null && LostEffects.Of(item).Contains(def.lostEffect), "the info card shows its effect name, " + LostEffects.Label(def.lostEffect));
            foreach (var entry in stats) { var _ = entry.ValueString + entry.GetExplanationText(StatRequest.ForEmpty()); }
            c.Step(stats.Count > 0, "the info card reads without error");
            c.Conclude();
        }

        {
            var c = ctx.Begin(ArchCore);
            var archTradition = lost.Drawn.FirstOrDefault(t => t.Lost?.flavour == LostFlavour.Archotech);
            var ancient = lost.Drawn.FirstOrDefault(t => t.Lost?.flavour == LostFlavour.Ancient);
            if (!Kit.Require(ctx, ArchCore, (archTradition != null && ancient != null, "the world drew an Archotech and an Ancient tradition"))) yield break;
            colony.Learn(archTradition);
            var coreDef = DefDatabase<ThingDef>.GetNamedSilentFail("AIPersonaCore");
            var partDef = DefDatabase<ThingDef>.GetNamedSilentFail("MakersMark_RelicPart");
            var smith = Kit.Worker(ctx, area.CenterCell + new IntVec3(3, 0, -2), WorkTypeDefOf.Crafting, SkillDefOf.Crafting);
            var gearDef = Gear(archTradition.category).FirstOrDefault(d => archTradition.AppliesForColony(d) && typeof(ThingWithComps).IsAssignableFrom(d.thingClass));
            if (!Kit.Require(ctx, ArchCore, (coreDef != null && partDef != null && gearDef != null, "the persona core and gear of the tradition's category exist"))) yield break;
            var item = ThingMaker.MakeThing(gearDef, gearDef.MadeFromStuff ? GenStuff.DefaultStuffFor(gearDef) : null);
            MakerRecords.Stamp(item, Faction.OfPlayer, smith, Faction.OfPlayer.Name, null, smith.Name.ToStringFull);
            GenSpawn.Spawn(item, area.CenterCell + new IntVec3(-3, 0, -2), map);
            var cost = Reforging.Cost(item);
            var materials = ThingMaker.MakeThing(cost.thingDef);
            materials.stackCount = System.Math.Min(cost.count * 3, cost.thingDef.stackLimit);
            GenSpawn.Spawn(materials, area.CenterCell + new IntVec3(-3, 0, -3), map);
            // A relic part and a seal of every faction stand on the map: neither may stand in for the persona core.
            var part = ThingMaker.MakeThing(partDef);
            GenSpawn.Spawn(part, area.CenterCell + new IntVec3(-2, 0, -3), map);
            foreach (var f in Find.FactionManager.AllFactionsListForReading.Where(f => !f.IsPlayer))
                GenSpawn.Spawn(FactionSeals.Make(f, 1), area.CenterCell + new IntVec3(-1, 0, -3), map);

            var report = Reforging.CheckSupplies(item, archTradition, map);
            c.Observe("report", report.Accepted ? "accepted" : report.Reason);
            c.Step(!report.Accepted && report.Reason == "MakersMark_ReforgeNoPersonaCore".Translate().Resolve(), "with no persona core in reach the reforge is refused and the reason says a persona core is missing");
            c.Step(Reforging.CheckAll(item, archTradition, -1, map).Accepted == false, "the window's check refuses it as well");
            c.Step(report.Reason != Reforging.NoSupplyReason(ancient).Resolve() && "MakersMark_PersonaCoreHint".Translate().Resolve().ToLowerInvariant().Contains("persona core"), "the reason and hint name the persona core, not the relic part");
            c.Step(!archTradition.SharesSupplyWith(ancient), "an Archotech pick does not share its supply count with an Ancient one");

            var core = ThingMaker.MakeThing(coreDef);
            GenSpawn.Spawn(core, area.CenterCell + new IntVec3(-2, 0, -2), map);
            c.Step(archTradition.SupplyCount(map) == core.stackCount && ancient.SupplyCount(map) == RelicParts.Count(map) && ancient.SupplyCount(map) >= 1, "the Archotech supply counts persona cores and the Ancient one still counts relic parts");
            c.Step(Reforging.CheckSupplies(item, archTradition, map).Accepted, "with a persona core in reach the supplies are enough");

            var order = ReforgeOrders.Current;
            order.Place(item, archTradition, -1);
            var pack = smith.inventory.innerContainer;
            pack.TryAdd(core.SplitOff(1), 1);
            pack.TryAdd(part.SplitOff(1), 1);
            pack.TryAdd(materials.SplitOff(cost.count), cost.count);
            bool done = Reforging.Complete(smith, item, null);
            c.Step(done && CompMakerTags.Of(item).Has(archTradition), "completing the reforge writes the Archotech tag");
            c.Step(!pack.Any(t => t.def == coreDef) && pack.Any(t => t.def == partDef), "it used up the persona core and left the relic part");
            c.Conclude();
        }

        {
            var c = ctx.Begin(Before);
            GenSpawn.Spawn(tagged, area.CenterCell + new IntVec3(-2, 0, 0), map);
            // The old-format pieces: a faction-made item, a learned faction tradition and a reforge order for it.
            var faction = Find.FactionManager.AllFactionsListForReading.FirstOrDefault(f => MakersMarkWorld.Current.SpecialtyOf(f) is { } s
                && GearClassifier.DefsIn(s.category).Any(d => s.AppliesTo(d) && !GearClassifier.IsOneOff(d)));
            if (!Kit.Require(ctx, Before, (faction != null, "a specialist faction has gear in its category"))) yield break;
            var specialty = MakersMarkWorld.Current.SpecialtyOf(faction);
            var def = GearClassifier.DefsIn(specialty.category).First(d => specialty.AppliesTo(d) && !GearClassifier.IsOneOff(d));
            var factionItem = Make(def);
            MakerRecords.Stamp(factionItem, faction, null, faction.Name, null, null);
            GenSpawn.Spawn(factionItem, area.CenterCell + new IntVec3(-3, 0, 1), map);
            c.Step(CompMakerTags.Of(factionItem)?.Has(specialty) == true, "the faction-made item carries its faction's tag");
            colony.Learn(specialty);
            var orderItem = Make(def);
            GenSpawn.Spawn(orderItem, area.CenterCell + new IntVec3(-1, 0, 1), map);
            ReforgeOrders.Current.Place(orderItem, specialty, -1);
            c.Step(colony.Knows(specialty) && ReforgeOrders.Current.OrderFor(orderItem) != null, "the colony knows the faction tradition and a reforge order names it");
            // A drawn Runic tradition and a tagged item whose def will be gone, as after removing Ideology from a save.
            var runicDef = defs.FirstOrDefault(d => d.flavour == LostFlavour.Runic) ?? defs.First(d => d.flavour == LostFlavour.Ancient); // without Ideology an Ancient def stands in: only the missing def matters
            var ghost = runicDef.Roll();
            ghost.lostDefName = Ghost;
            ((List<Tradition>)lost.Drawn).Add(ghost);
            var ghostItem = Make(Gear(runicDef.category).First());
            ghostItem.TryGetComp<CompQuality>()?.SetQuality(QualityCategory.Normal, ArtGenerationContext.Colony);
            GenSpawn.Spawn(ghostItem, area.CenterCell + new IntVec3(1, 0, 2), map);
            c.Step(CompMakerTags.Of(ghostItem)?.Add(ghost) == true, "an item carries a Runic tag whose def is not loaded");
            // The same for a Void tradition, as after removing Anomaly.
            var voidDef = defs.FirstOrDefault(d => d.flavour == LostFlavour.Void) ?? defs.First(d => d.flavour == LostFlavour.Ancient); // likewise without Anomaly
            var voidGhost = voidDef.Roll();
            voidGhost.lostDefName = GhostVoid;
            ((List<Tradition>)lost.Drawn).Add(voidGhost);
            var voidGhostItem = Make(Gear(voidDef.category).First());
            voidGhostItem.TryGetComp<CompQuality>()?.SetQuality(QualityCategory.Normal, ArtGenerationContext.Colony);
            GenSpawn.Spawn(voidGhostItem, area.CenterCell + new IntVec3(2, 0, 2), map);
            c.Step(CompMakerTags.Of(voidGhostItem)?.Add(voidGhost) == true, "an item carries a Void tag whose def is not loaded");
            c.Observe("drawn", Fingerprint(lost.Drawn));
            if (ModsConfig.IdeologyActive)
            {
                // Grown Runic weapons for the reload: one on the ground at 22 kills, one wielded and fully awakened.
                var grown = RunicWeapon(out var grownTag);
                grownTag.deeds = 22;
                GenSpawn.Spawn(grown, area.CenterCell + new IntVec3(2, 0, -2), map);
                var wielder = Kit.Worker(ctx, area.CenterCell + new IntVec3(-3, 0, -2), WorkTypeDefOf.Crafting);
                wielder.equipment.DestroyAllEquipment();
                var awake = RunicWeapon(out var awakeTag);
                awakeTag.deeds = RunicDef.DeedCount - 1;
                wielder.equipment.AddEquipment(awake);
                Slay(SpawnHostile(wielder.Position + new IntVec3(0, 0, 1)), wielder);
                c.Step(awakeTag.awakened && awakeTag.deeds == 50 && !awakeTag.runicName.NullOrEmpty(), "a wielded Runic weapon is fully awakened and named before the save");
                ctx.Remember("awakeName", awakeTag.runicName);
                var worn = RunicHelm(out var wornTag);
                wornTag.deeds = 22;
                wornTag.wornTicks = 12345;
                GenSpawn.Spawn(worn, area.CenterCell + new IntVec3(3, 0, -2), map);
                ctx.Remember("wornItem", worn.thingIDNumber.ToString());
                var coatForReload = RunicCoat(out var coatTag);
                coatTag.deeds = 40;
                GenSpawn.Spawn(coatForReload, area.CenterCell + new IntVec3(4, 0, -2), map);
                ctx.Remember("coatItem", coatForReload.thingIDNumber.ToString());
                ctx.Remember("grownItem", grown.thingIDNumber.ToString());
                ctx.Remember("wielder", wielder.thingIDNumber.ToString());
            }
            c.Conclude();
            ctx.Remember("voidGhostItem", voidGhostItem.thingIDNumber.ToString());
            ctx.Remember("ghostItem", ghostItem.thingIDNumber.ToString());
            ctx.Remember("drawn", Fingerprint(lost.Drawn));
            ctx.Remember("drawnWithDefs", Fingerprint(lost.Drawn.Where(t => t.Lost != null)));
            ctx.Remember("taught", taughtLost.lostDefName);
            ctx.Remember("lostItem", tagged.thingIDNumber.ToString());
            ctx.Remember("faction", faction.loadID.ToString());
            ctx.Remember("factionItem", factionItem.thingIDNumber.ToString());
            ctx.Remember("orderItem", orderItem.thingIDNumber.ToString());
        }
        yield return Wait.Reload();
    }

    // Runic growth with kills (runic-traditions/02). The weapon is a Legendary blade with the Vow-Steel tag, whether or not the
    // world drew it: growth reads only the tag and its def. Kills go through Pawn.Kill with the damage a wielded weapon deals.
    private static void RunicGrowthCases(BatchContext ctx, CellRect area, List<LostTraditionDef> defs)
    {
        {
            var c = ctx.Begin(Deeds);
            var runicDefs = defs.Where(d => d.flavour == LostFlavour.Runic).ToList();
            c.Observe("deeds", string.Join(", ", runicDefs.Select(d => d.defName + "=" + d.Deed + "/" + d.DeedCount)));
            c.Step(runicDefs.Where(d => d.category.IsWeapon() && d.deed == GrowthDeed.Default).All(d => d.Deed == GrowthDeed.Kills && d.DeedCount == 50),
                "a Runic weapon def with no deed counts 50 kills");
            c.Step(runicDefs.Where(d => d.category.IsApparel() && d.deed == GrowthDeed.Default).All(d => d.Deed == GrowthDeed.DaysWorn && d.DeedCount == 60),
                "a Runic apparel def with no deed counts 60 days worn");
            var bonus = DefDatabase<CraftBonusDef>.GetNamed("MakersMark_Blade_Damage");
            var helmBonus = DefDatabase<CraftBonusDef>.AllDefsListForReading.First(b => b.categories.Contains(GearCategory.Headgear));
            LostTraditionDef Probe(GearCategory category, CraftBonusDef b, GrowthDeed deed) =>
                new LostTraditionDef { defName = "Probe", label = "probe", description = "probe", flavour = LostFlavour.Runic, category = category, bonus = b, deed = deed };
            c.Step(Probe(GearCategory.Blade, bonus, GrowthDeed.Default).Deed == GrowthDeed.Kills, "a Blade def with no deed counts kills");
            c.Step(Probe(GearCategory.Headgear, helmBonus, GrowthDeed.Default).Deed == GrowthDeed.DaysWorn, "a Headgear def with no deed counts days worn");
            c.Step(!Probe(GearCategory.Blade, bonus, GrowthDeed.Default).ConfigErrors().Any(), "a def with no deed passes the config checks");
            c.Step(Probe(GearCategory.Blade, bonus, GrowthDeed.DaysWorn).ConfigErrors().Any(), "a weapon def counting days worn is a config error");
            c.Conclude();
        }

        var killer = Kit.Worker(ctx, area.CenterCell + new IntVec3(3, 0, 3), WorkTypeDefOf.Crafting);
        killer.equipment.DestroyAllEquipment();
        var weapon = RunicWeapon(out var tag);
        killer.equipment.AddEquipment(weapon);
        var stat = RunicDef.bonus.stat;
        var twin = Make(weapon.def);
        twin.TryGetComp<CompQuality>().SetQuality(QualityCategory.Legendary, ArtGenerationContext.Colony);
        float Ratio() => weapon.GetStatValue(stat) / twin.GetStatValue(stat);
        var near = killer.Position + new IntVec3(1, 0, 0);
        {
            var c = ctx.Begin(Kills);
            c.Step(tag.deeds == 0 && tag.CurrentPercent == 10 && System.Math.Abs(Ratio() - 1.10f) < 0.001f, "a new Runic tag starts at 10% (damage x" + Ratio().ToString("0.###") + ")");
            c.Step(Slay(SpawnHostile(near), killer) && tag.deeds == 1, "killing a hostile person with it counts one kill");
            var mech = PawnGenerator.GeneratePawn(DefDatabase<PawnKindDef>.GetNamed("Mech_Scyther"), Faction.OfMechanoids);
            GenSpawn.Spawn(mech, near, ctx.Map);
            c.Step(Slay(mech, killer) && tag.deeds == 2, "killing a hostile mechanoid counts one kill");
            var animal = PawnGenerator.GeneratePawn(PawnKindDefOf.Thrumbo, HostileFaction());
            GenSpawn.Spawn(animal, near, ctx.Map);
            c.Step(Slay(animal, killer) && tag.deeds == 2, "killing a hostile animal does not count");
            var prisoner = SpawnHostile(near);
            prisoner.guest.SetGuestStatus(Faction.OfPlayer, GuestStatus.Prisoner);
            c.Step(prisoner.IsPrisoner && Slay(prisoner, killer) && tag.deeds == 2, "killing a prisoner does not count");
            var executed = SpawnHostile(near);
            executed.Kill(new DamageInfo(DamageDefOf.ExecutionCut, 9999f, 999f, -1f, killer, null, weapon.def));
            c.Step(executed.Dead && tag.deeds == 2, "an execution cut does not count");
            var bled = SpawnHostile(near);
            bled.Kill(null);
            c.Step(bled.Dead && tag.deeds == 2, "a death with no damage, such as bleeding out, does not count");
            c.Step(Slay(SpawnHostile(near), killer) && tag.deeds == 3 && tag.CurrentPercent == 11, "a third kill takes it to 11%");
            c.Observe("ratio", Ratio());
            c.Step(System.Math.Abs(Ratio() - 1.11f) < 0.001f, "the damage stat follows at once (x" + Ratio().ToString("0.###") + ")");
            c.Conclude();
        }

        {
            var c = ctx.Begin(Transfer);
            var raider = SpawnHostile(near);
            killer.equipment.Remove(weapon);
            raider.equipment.DestroyAllEquipment();
            raider.equipment.AddEquipment(weapon);
            var victim = Kit.Worker(ctx, raider.Position + new IntVec3(0, 0, -1), WorkTypeDefOf.Crafting);
            c.Step(Slay(victim, raider) && tag.deeds == 4, "a raider wielding it keeps the 3 kills and adds a fourth by killing a colonist");
            raider.equipment.Remove(weapon);
            killer.equipment.AddEquipment(weapon);
            raider.Destroy();
            c.Step(tag.deeds == 4 && CompMakerTags.Of(weapon).Tags.Contains(tag), "back with the colonist it still has 4 kills");
            var copy = tag.Copy();
            c.Step(copy.SameAs(tag) && copy.deeds == 0 && !copy.awakened, "a copy of the grown tag is the same tradition and starts fresh");
            var comp = CompMakerTags.Of(weapon);
            int slot = comp.Tags.ToList().IndexOf(tag);
            var other = defs.First(d => d.flavour == LostFlavour.Ancient).Roll();
            c.Step(comp.Overwrite(slot, other) && !comp.Tags.Any(t => t.Grows), "reforging another tradition over the Runic tag removes it");
            c.Step(comp.Overwrite(slot, RunicDef.Roll()), "reforging the Runic tradition back on");
            var again = comp.Tags[slot];
            c.Step(again.deeds == 0 && !again.awakened && again.CurrentPercent == 10 && System.Math.Abs(Ratio() - 1.10f) < 0.001f, "the new Runic tag starts again at 10%");
            tag = again;
            c.Conclude();
        }

        {
            var c = ctx.Begin(GrowthCard);
            tag.deeds = 22;
            var card = Fixtures.Card(weapon);
            c.Observe("growth", Fixtures.Line(card, GrowthLabel)).Observe("traits", Fixtures.Line(card, "Traits"));
            c.Step(Fixtures.Line(card, GrowthLabel) == "18% of 30% (22 / 50 kills)", "at 22 kills the growth line shows 18% of 30% (22 / 50 kills)");
            c.Step(Fixtures.Line(card, "Traits")?.Contains("+18%") == true, "and the Traits line shows the +18% bonus");
            c.Conclude();
        }

        {
            var c = ctx.Begin(Cap);
            tag.deeds = 49;
            int letters = AwakeningLetters();
            c.Step(Slay(SpawnHostile(near), killer) && tag.deeds == 50 && tag.CurrentPercent == 30 && tag.awakened, "the 50th kill takes it to its 30% cap, fully awakened");
            c.Step(System.Math.Abs(Ratio() - 1.30f) < 0.001f, "the damage stat is at x1.3 (x" + Ratio().ToString("0.###") + ")");
            var letter = Find.LetterStack.LettersListForReading.LastOrDefault();
            c.Observe("letter", letter == null ? "none" : letter.Label.ToString() + ": " + (letter as ChoiceLetter)?.Text.ToString());
            c.Step(AwakeningLetters() == letters + 1 && (letter as ChoiceLetter)?.Text.ToString().Contains(tag.runicName) == true, "one awakening letter names the weapon");
            c.Step(Slay(SpawnHostile(near), killer) && tag.deeds == 50 && tag.CurrentPercent == 30 && AwakeningLetters() == letters + 1, "a further kill keeps it at 30% and sends no second letter");
            c.Step(Fixtures.Line(Fixtures.Card(weapon), GrowthLabel) == "30%, fully awakened", "the info card says fully awakened");
            c.Conclude();
        }

        // The name an awakened item earns (runic-traditions/08).
        string earned;
        {
            var c = ctx.Begin(Named);
            earned = tag.runicName;
            c.Observe("name", earned ?? "none").Observe("label", weapon.LabelCap.ToString());
            c.Step(!earned.NullOrEmpty(), "the awakened tag has a name");
            c.Step(weapon.LabelCap.ToString().Contains(earned + " (") && weapon.LabelCap.ToString().EndsWith(")"), "the item's label shows the name in front of its own label");
            var letter = Find.LetterStack.LettersListForReading.LastOrDefault(l => l.Label.ToString() == "Runic gear awakened");
            c.Step((letter as ChoiceLetter)?.Text.ToString().Contains(earned) == true, "the awakening letter names the item by its new name");
            c.Step(Fixtures.Line(Fixtures.Card(weapon), "Awakened name") == earned, "the info card shows the name");
            c.Step(Fixtures.Line(Fixtures.Card(weapon), "Traits") != null && CompMakerTags.Of(weapon).Tags.Count > 0, "the Traits line is still there");
            c.Step(System.Math.Abs(Ratio() - 1.30f) < 0.001f, "the name changes no numbers (damage x" + Ratio().ToString("0.###") + ")");
            Slay(SpawnHostile(near), killer);
            c.Step(tag.runicName == earned, "a further kill keeps the name");
            var copy = tag.Copy();
            c.Step(copy.runicName == null && !copy.awakened, "a copy of the tag starts with no name");
            // A save from before names: an awakened tag with no name is named on load, the same each time.
            string kept = tag.runicName;
            tag.runicName = null;
            RunicGrowth.NameOnLoad(weapon, tag);
            string first = tag.runicName;
            tag.runicName = null;
            RunicGrowth.NameOnLoad(weapon, tag);
            c.Step(!first.NullOrEmpty() && tag.runicName == first, "an awakened tag with no name is named on load, the same each time");
            tag.runicName = kept;
            c.Conclude();
        }

        {
            var c = ctx.Begin(NameReforged);
            var comp = CompMakerTags.Of(weapon);
            int slot = comp.Tags.ToList().IndexOf(tag);
            var other = defs.First(d => d.flavour == LostFlavour.Ancient).Roll();
            c.Step(comp.Overwrite(slot, other) && weapon.LabelCap.ToString().IndexOf(earned, System.StringComparison.Ordinal) < 0, "reforging the Runic tag off removes the name from the label");
            c.Step(comp.Overwrite(slot, RunicDef.Roll()) && comp.Tags[slot].runicName == null && comp.RunicName == null, "reforging it back on starts with no name");
            tag = comp.Tags[slot];
            tag.deeds = 49;
            Slay(SpawnHostile(near), killer);
            c.Step(tag.awakened && !tag.runicName.NullOrEmpty() && weapon.LabelCap.ToString().Contains(tag.runicName), "awakening again gives it a name (" + tag.runicName + ")");
            c.Conclude();
        }

        {
            var c = ctx.Begin(NameRelic);
            var ideo = Faction.OfPlayer.ideos?.PrimaryIdeo;
            var relicWeapon = RunicWeapon(out var relicTag);
            var styleable = relicWeapon.TryGetComp<CompStyleable>();
            var relic = ideo?.PreceptsListForReading.OfType<Precept_Relic>().FirstOrDefault();
            if (relic == null && ideo != null)
            {
                relic = (Precept_Relic)PreceptMaker.MakePrecept(PreceptDefOf.IdeoRelic);
                ideo.AddPrecept(relic, init: true);
            }
            c.Step(styleable != null && relic != null, "a Runic weapon can be given a relic precept");
            if (styleable != null && relic != null)
            {
                styleable.SourcePrecept = relic;
                string plain = relicWeapon.LabelCap;
                relicTag.deeds = RunicDef.DeedCount - 1;
                killer.equipment.Remove(weapon);
                killer.equipment.AddEquipment(relicWeapon);
                Slay(SpawnHostile(near), killer);
                string name = relicTag.runicName;
                c.Observe("name", name ?? "none").Observe("label", relicWeapon.LabelCap.ToString());
                c.Step(relicTag.awakened && !name.NullOrEmpty(), "the relic weapon awakened and has a name");
                c.Step(relicWeapon.StyleSourcePrecept is Precept_Relic && relicWeapon.LabelCap.ToString().IndexOf(name, System.StringComparison.Ordinal) < 0, "its label is still the relic's, without the Runic name");
                c.Step(Fixtures.Line(Fixtures.Card(relicWeapon), "Awakened name") == name, "its info card shows the Runic name");
                var letter = Find.LetterStack.LettersListForReading.LastOrDefault(l => l.Label.ToString() == "Runic gear awakened");
                c.Step((letter as ChoiceLetter)?.Text.ToString().Contains(name) == true, "the awakening letter names it by the Runic name");
                styleable.SourcePrecept = null;
                c.Step(relicWeapon.LabelCap.ToString().Contains(name), "with no relic precept the name shows in the label");
                killer.equipment.Remove(relicWeapon);
                killer.equipment.AddEquipment(weapon);
            }
            c.Conclude();
        }

        {
            var c = ctx.Begin(Others);
            var ancient = defs.First(d => d.flavour == LostFlavour.Ancient).Roll();
            var rival = Find.FactionManager.AllFactionsListForReading.First(f => !f.IsPlayer && MakersMarkWorld.CanSpecialise(f));
            var faction = new Tradition(rival, GearCategory.Blade, DefDatabase<CraftBonusDef>.GetNamed("MakersMark_Blade_Damage"), 12);
            var colonyTag = Tradition.ForColony(GearCategory.Blade, DefDatabase<CraftBonusDef>.GetNamed("MakersMark_Blade_Damage"), 9, 1);
            foreach (var t in new[] { ancient, faction, colonyTag }) t.deeds = 7;
            c.Step(ancient.CurrentPercent == ancient.percent && faction.CurrentPercent == 12 && colonyTag.CurrentPercent == 9, "Ancient, faction and colony tags keep their stored bonus, whatever their deed count");
            c.Step(faction.Describe() == "+12% damage" && !ancient.Grows && !faction.Grows && !colonyTag.Grows, "they describe their stored bonus and never grow");
            var plain = Make(weapon.def);
            plain.TryGetComp<CompQuality>().SetQuality(QualityCategory.Legendary, ArtGenerationContext.Colony);
            CompMakerTags.Of(plain).Add(faction);
            killer.equipment.Remove(weapon);
            killer.equipment.AddEquipment((ThingWithComps)plain);
            float before = plain.GetStatValue(stat);
            Slay(SpawnHostile(near), killer);
            c.Step(CompMakerTags.Of(plain).Tags[0].deeds == 0 && plain.GetStatValue(stat) == before, "a kill with a faction-tagged weapon changes nothing");
            c.Conclude();
        }
    }

    // Runic Bow (runic-traditions/07): grows only with kills from at least three quarters of the bow's range.
    private static void LongRangeCases(BatchContext ctx)
    {
        var c = ctx.Begin(LongRange);
        var def = DefDatabase<LostTraditionDef>.GetNamed("MakersMark_Runic_FarshotYew");
        c.Step(def.Deed == GrowthDeed.LongRangeKills && def.DeedCount == 30 && def.rangeShare == 0.75f, "the Bow def counts 30 long-range kills at 0.75 of range");
        var bowDef = Gear(GearCategory.Bow).First(d => def.Roll().AppliesTo(d));
        var bow = (ThingWithComps)Make(bowDef);
        bow.TryGetComp<CompQuality>().SetQuality(QualityCategory.Legendary, ArtGenerationContext.Colony);
        var comp = CompMakerTags.Of(bow);
        comp.Add(def.Roll());
        var tag = comp.Tags.First(t => t.Grows);
        float range = bowDef.Verbs.First().range;
        int far = (int)System.Math.Ceiling(range * 0.75f) + 1, close = (int)(range * 0.75f) - 3;
        var killer = Kit.Worker(ctx, new IntVec3(5, 0, 25), WorkTypeDefOf.Crafting);
        killer.equipment.DestroyAllEquipment();
        killer.equipment.AddEquipment(bow);
        c.Observe("range", range);
        c.Step(Slay(SpawnHostile(killer.Position + new IntVec3(close, 0, 0)), killer) && tag.deeds == 0, "a kill from " + close + " tiles with a " + range + " range bow does not count");
        c.Step(Slay(SpawnHostile(killer.Position + new IntVec3(far, 0, 0)), killer) && tag.deeds == 1, "a kill from " + far + " tiles counts one");
        var animal = PawnGenerator.GeneratePawn(PawnKindDefOf.Thrumbo, HostileFaction());
        GenSpawn.Spawn(animal, killer.Position + new IntVec3(far, 0, 0), ctx.Map);
        c.Step(Slay(animal, killer) && tag.deeds == 1, "a far animal does not count");
        var prisoner = SpawnHostile(killer.Position + new IntVec3(far, 0, 0));
        prisoner.guest.SetGuestStatus(Faction.OfPlayer, GuestStatus.Prisoner);
        c.Step(Slay(prisoner, killer) && tag.deeds == 1, "a far prisoner does not count");
        var executed = SpawnHostile(killer.Position + new IntVec3(far, 0, 0));
        executed.Kill(new DamageInfo(DamageDefOf.ExecutionCut, 9999f, 999f, -1f, killer, null, bowDef));
        c.Step(executed.Dead && tag.deeds == 1, "a far execution does not count");
        var line = Fixtures.Line(Fixtures.Card(bow), "Farshot Yew growth");
        c.Observe("card", line);
        c.Step(line != null && line.Contains("1 / 30 long-range kills"), "the card shows long-range kill progress");
        tag.deeds = 29;
        c.Step(Slay(SpawnHostile(killer.Position + new IntVec3(far, 0, 0)), killer) && tag.deeds == 30 && tag.awakened && tag.CurrentPercent == 30, "the 30th long-range kill awakens it at its cap");
        c.Conclude();
    }

    private static LostTraditionDef RunicDef =>DefDatabase<LostTraditionDef>.GetNamed("MakersMark_Runic_VowSteel");

    // A Legendary blade carrying a fresh Vow-Steel tag.
    private static ThingWithComps RunicWeapon(out Tradition tag)
    {
        var def = Gear(GearCategory.Blade).First(d => d.IsMeleeWeapon && RunicDef.Roll().AppliesTo(d));
        var weapon = (ThingWithComps)Make(def);
        weapon.TryGetComp<CompQuality>().SetQuality(QualityCategory.Legendary, ArtGenerationContext.Colony);
        var comp = CompMakerTags.Of(weapon);
        comp.Add(RunicDef.Roll());
        tag = comp.Tags.First(t => t.Grows);
        return weapon;
    }

    private static LostTraditionDef HelmDef => DefDatabase<LostTraditionDef>.GetNamed("MakersMark_Runic_CarvedBrow");

    // A Legendary helmet carrying a fresh Helm of the Carved Brow tag, which counts days worn.
    private static Apparel RunicHelm(out Tradition tag)
    {
        var def = Gear(GearCategory.Headgear).First(d => d.apparel != null && HelmDef.Roll().AppliesTo(d));
        var helm = (Apparel)Make(def);
        helm.TryGetComp<CompQuality>().SetQuality(QualityCategory.Legendary, ArtGenerationContext.Colony);
        var comp = CompMakerTags.Of(helm);
        comp.Add(HelmDef.Roll());
        tag = comp.Tags.First(t => t.Grows);
        return helm;
    }

    private static string HelmLabel => HelmDef.label + " growth";

    // Runic growth with days worn (runic-traditions/03). Worn apparel ticks no comps, so the sweep credits wear time directly.
    private static void WornGrowthCases(BatchContext ctx, CellRect area)
    {
        var wearer = Kit.Worker(ctx, area.CenterCell + new IntVec3(-3, 0, 3), WorkTypeDefOf.Crafting);
        wearer.apparel.DestroyAll();
        var helm = RunicHelm(out var tag);
        var lying = RunicHelm(out var lyingTag);
        GenSpawn.Spawn(lying, area.CenterCell + new IntVec3(-3, 0, 1), ctx.Map);
        wearer.apparel.Wear(helm, false);
        {
            var c = ctx.Begin(WornDays);
            c.Step(wearer.apparel.WornApparel.Contains(helm) && tag.deeds == 0 && tag.CurrentPercent == 10, "worn Runic apparel starts at 10% with no days");
            LostEffectsSweep.Wear(30000);
            c.Step(tag.deeds == 0 && tag.wornTicks == 30000 && tag.CurrentPercent == 10, "half a day worn does not count a day yet");
            LostEffectsSweep.Wear(30000);
            c.Step(tag.deeds == 1 && tag.wornTicks == 0, "the other half makes one day");
            c.Step(lyingTag.deeds == 0 && lyingTag.wornTicks == 0, "apparel lying on the map gains nothing");
            LostEffectsSweep.Wear(2 * GenDate.TicksPerDay);
            c.Step(tag.deeds == 3 && tag.CurrentPercent == 11, "three days worn takes it to 11%");
            c.Observe("helmCard", string.Join(" | ", Fixtures.Card(helm).Select(kv => kv.Key + "=" + kv.Value)));
            c.Step(Fixtures.Line(Fixtures.Card(helm), HelmLabel) == "11% of 30% (3 / 60 days worn)", "the card shows 11% of 30% (3 / 60 days worn)");
            c.Step(wearer.apparel.TryDrop(helm) && helm.Spawned, "the helmet is taken off and dropped");
            LostEffectsSweep.Wear(GenDate.TicksPerDay);
            c.Step(tag.deeds == 3, "lying on the ground it gains nothing");
            var other = Kit.Worker(ctx, area.CenterCell + new IntVec3(-4, 0, 3), WorkTypeDefOf.Crafting);
            other.apparel.DestroyAll();
            helm.DeSpawn();
            other.apparel.Wear(helm, false);
            LostEffectsSweep.Wear(GenDate.TicksPerDay);
            c.Step(tag.deeds == 4, "a second wearer keeps the days and adds one");
            c.Conclude();
        }

        {
            var c = ctx.Begin(WornCap);
            tag.deeds = 59;
            int letters = AwakeningLetters();
            LostEffectsSweep.Wear(GenDate.TicksPerDay);
            c.Step(tag.deeds == 60 && tag.CurrentPercent == 30 && tag.awakened, "the 60th day takes it to its 30% cap, fully awakened");
            var letter = Find.LetterStack.LettersListForReading.LastOrDefault();
            c.Step(AwakeningLetters() == letters + 1 && (letter as ChoiceLetter)?.Text.ToString().Contains(tag.runicName) == true, "one awakening letter names the helmet");
            LostEffectsSweep.Wear(GenDate.TicksPerDay);
            c.Step(tag.deeds == 60 && AwakeningLetters() == letters + 1, "a further day changes nothing and sends no second letter");
            c.Step(Fixtures.Line(Fixtures.Card(helm), HelmLabel) == "30%, fully awakened", "the card says fully awakened");
            c.Conclude();
        }
    }

    private static LostTraditionDef CoatDef => DefDatabase<LostTraditionDef>.GetNamed("MakersMark_Runic_ShieldwallCoat");

    private static string CoatLabel => CoatDef.label + " growth";

    private static float Sharp(ThingDef d) => d.GetStatValueAbstract(StatDefOf.ArmorRating_Sharp, d.MadeFromStuff ? GenStuff.DefaultStuffFor(d) : null);

    // The weakest torso armour that takes the Shield-Wall tag, so a hit is sometimes deflected, sometimes halved and sometimes not stopped.
    private static ThingDef CoatBase()
    {
        var torso = BodyDefOf.Human.corePart;
        return Gear(GearCategory.Armour).Where(d => d.apparel != null && d.apparel.CoversBodyPart(torso) && Sharp(d) > 0.05f
                && d.apparel.layers.All(l => l == ApparelLayerDefOf.OnSkin || l == ApparelLayerDefOf.Middle) && CoatDef.Roll().AppliesTo(d))
            .OrderBy(Sharp).First();
    }

    // A Legendary coat carrying a fresh Shield-Wall War-Coat tag, which counts hits absorbed.
    private static Apparel RunicCoat(out Tradition tag)
    {
        var coat = (Apparel)Make(CoatBase());
        coat.TryGetComp<CompQuality>().SetQuality(QualityCategory.Legendary, ArtGenerationContext.Colony);
        var comp = CompMakerTags.Of(coat);
        comp.Add(CoatDef.Roll());
        tag = comp.Tags.First(t => t.Grows);
        return coat;
    }

    // One hit of the given size through the armour walk, as the game does it. Returns the damage left after armour.
    private static float Strike(Pawn wearer, Thing attacker, DamageDef def, float amount, float pen = 0f)
    {
        var part = wearer.RaceProps.body.corePart;
        RunicHit.Begin(new DamageInfo(def, amount, pen, -1f, attacker, part), wearer);
        try
        {
            var damageDef = def;
            return ArmorUtility.GetPostArmorDamage(wearer, amount, pen, part, ref damageDef, out _, out _);
        }
        finally { RunicHit.End(); }
    }

    // 300 hits on a war-coat wearer, each from a clean count: how many counted, were reduced, passed, and how many broke a rule
    // (counted twice, counted without reaching the coat, counted when it should not, or with nothing over the coat, differed from "reduced").
    private static (int counted, int reduced, int passed, int wrong) Trials(Pawn wearer, Apparel coat, Tradition tag, Thing attacker, DamageDef def, float amount,
        bool expectCounts, Apparel outer = null, float pen = 0f)
    {
        int counted = 0, reduced = 0, passed = 0, wrong = 0;
        for (int i = 0; i < 300; i++)
        {
            tag.deeds = 0;
            tag.awakened = false;
            coat.HitPoints = coat.MaxHitPoints;
            if (outer != null) outer.HitPoints = outer.MaxHitPoints;
            float left = Strike(wearer, attacker, def, amount, pen);
            bool reached = coat.HitPoints < coat.MaxHitPoints;
            if (tag.deeds > 0) counted++;
            if (left < amount) reduced++; else passed++;
            if (tag.deeds > 1) wrong++;
            if (!reached && tag.deeds > 0) wrong++;
            if (outer == null && expectCounts && (tag.deeds > 0) != (left < amount)) wrong++;
            if (!expectCounts && tag.deeds > 0) wrong++;
        }
        tag.deeds = 0;
        return (counted, reduced, passed, wrong);
    }

    // Runic war-coat growth with hits absorbed (runic-traditions/06).
    private static void WarCoatCases(BatchContext ctx, CellRect area)
    {
        var wearer = Kit.Worker(ctx, area.CenterCell + new IntVec3(-5, 0, 3), WorkTypeDefOf.Crafting);
        wearer.apparel.DestroyAll();
        var coat = RunicCoat(out var tag);
        wearer.apparel.Wear(coat, false);
        var raider = SpawnHostile(wearer.Position + new IntVec3(2, 0, 0));
        {
            var c = ctx.Begin(HitsReduced);
            if (!Kit.Require(ctx, HitsReduced, (wearer.apparel.WornApparel.Contains(coat), "the colonist wears the war-coat"))) return;
            c.Step(tag.deeds == 0 && tag.CurrentPercent == 10 && CoatDef.Deed == GrowthDeed.HitsAbsorbed && CoatDef.DeedCount == 100 && CoatDef.minHitDamage == 5f,
                "the def counts 100 hits absorbed with a 5 damage minimum, and a new tag starts at 10%");
            // Armour penetration brings the coat's rating down to about 0.4, so some hits get through whatever the coat's rating is.
            float rating = coat.GetStatValue(StatDefOf.ArmorRating_Sharp);
            c.Observe("coat", coat.def.defName).Observe("rating", rating);
            var r = Trials(wearer, coat, tag, raider, DamageDefOf.Cut, 20f, true, null, System.Math.Max(0f, rating - 0.4f));
            c.Observe("counted", r.counted).Observe("reduced", r.reduced).Observe("passed", r.passed).Observe("wrong", r.wrong);
            c.Step(r.reduced > 0 && r.passed > 0, "over 300 hits the coat sometimes turned a hit aside and sometimes let it pass");
            c.Step(r.counted == r.reduced && r.wrong == 0, "every deflected or halved hit counted exactly one hit and no passing hit did");
            // The real damage path: the hit goes through DamageWorker_AddInjury.Apply, which holds the attacker for the armour.
            tag.deeds = 0;
            int realHits = 0;
            for (; realHits < 300 && tag.deeds == 0; realHits++)
            {
                wearer.TakeDamage(new DamageInfo(DamageDefOf.Cut, 12f, 0f, -1f, raider, wearer.RaceProps.body.corePart));
                foreach (var h in wearer.health.hediffSet.hediffs.ToList()) wearer.health.RemoveHediff(h);
                coat.HitPoints = coat.MaxHitPoints;
            }
            c.Observe("realHits", realHits);
            c.Step(tag.deeds == 1, "a raider's real hit through the damage worker counts one hit (" + realHits + " hits)");
            c.Conclude();
        }

        {
            var c = ctx.Begin(HitsNotCounted);
            var animal = PawnGenerator.GeneratePawn(PawnKindDefOf.Thrumbo, HostileFaction());
            GenSpawn.Spawn(animal, wearer.Position + new IntVec3(2, 0, 1), ctx.Map);
            var friend = Kit.Worker(ctx, wearer.Position + new IntVec3(0, 0, 2), WorkTypeDefOf.Crafting);
            var byAnimal = Trials(wearer, coat, tag, animal, DamageDefOf.Cut, 20f, false);
            c.Step(byAnimal.reduced > 0 && byAnimal.counted == 0, "a hostile animal's hits count none (" + byAnimal.reduced + " were turned aside)");
            var byFriend = Trials(wearer, coat, tag, friend, DamageDefOf.Cut, 20f, false);
            c.Step(byFriend.reduced > 0 && byFriend.counted == 0, "a colonist's hits count none (" + byFriend.reduced + " were turned aside)");
            var byFire = Trials(wearer, coat, tag, null, DamageDefOf.Flame, 20f, false);
            c.Step(byFire.counted == 0, "fire with no attacker counts none");
            var scratch = Trials(wearer, coat, tag, raider, DamageDefOf.Cut, 4f, false);
            c.Step(scratch.reduced > 0 && scratch.counted == 0, "a hit of 4 damage counts none (" + scratch.reduced + " were turned aside)");
            c.Conclude();
        }

        {
            var c = ctx.Begin(HitsOuter);
            var torso = wearer.RaceProps.body.corePart;
            var outerDef = DefDatabase<ThingDef>.AllDefsListForReading.Where(d => d.IsApparel && d.apparel.CoversBodyPart(torso) && d != coat.def
                && ApparelUtility.CanWearTogether(coat.def, d, wearer.RaceProps.body) && d.apparel.LastLayer.drawOrder > coat.def.apparel.LastLayer.drawOrder
                && Sharp(d) > 0.3f).OrderByDescending(Sharp).FirstOrDefault();
            if (!Kit.Require(ctx, HitsOuter, (outerDef != null, "an armour piece goes over the war-coat"))) return;
            var outer = (Apparel)Make(outerDef);
            wearer.apparel.Wear(outer, false);
            if (!Kit.Require(ctx, HitsOuter, (wearer.apparel.WornApparel.Contains(coat) && wearer.apparel.WornApparel.IndexOf(outer) > wearer.apparel.WornApparel.IndexOf(coat), "the outer piece is worn over the coat"))) return;
            var r = Trials(wearer, coat, tag, raider, DamageDefOf.Cut, 20f, true, outer);
            c.Observe("outer", outerDef.defName).Observe("counted", r.counted).Observe("wrong", r.wrong);
            c.Step(r.counted > 0 && r.counted < 300 && r.wrong == 0, "hits the outer " + outerDef.defName + " stopped never counted for the coat, and some that reached it did (" + r.counted + " of 300)");
            wearer.apparel.Remove(outer);
            outer.Destroy();
            c.Conclude();
        }

        {
            var c = ctx.Begin(HitsNoDays);
            tag.deeds = 0;
            LostEffectsSweep.Wear(2 * GenDate.TicksPerDay);
            c.Step(tag.deeds == 0 && tag.wornTicks == 0, "two days worn add nothing to the war-coat");
            var helm = RunicHelm(out var helmTag);
            var other = Kit.Worker(ctx, area.CenterCell + new IntVec3(-6, 0, 3), WorkTypeDefOf.Crafting);
            other.apparel.DestroyAll();
            other.apparel.Wear(helm, false);
            LostEffectsSweep.Wear(2 * GenDate.TicksPerDay);
            c.Step(helmTag.deeds == 2 && tag.deeds == 0, "the Runic helmet gained two days in the same sweep");
            other.apparel.DestroyAll();
            c.Conclude();
        }

        {
            var c = ctx.Begin(HitsCard);
            tag.deeds = 40;
            var card = Fixtures.Card(coat);
            c.Observe("growth", Fixtures.Line(card, CoatLabel));
            c.Step(Fixtures.Line(card, CoatLabel) == "18% of 30% (40 / 100 hits absorbed)", "at 40 hits the growth line shows 18% of 30% (40 / 100 hits absorbed)");
            var second = Kit.Worker(ctx, area.CenterCell + new IntVec3(-6, 0, 4), WorkTypeDefOf.Crafting);
            second.apparel.DestroyAll();
            wearer.apparel.Remove(coat);
            second.apparel.Wear(coat, false);
            c.Step(second.apparel.WornApparel.Contains(coat) && tag.deeds == 40, "a second wearer takes the coat with its 40 hits");
            for (int i = 0; i < 400 && tag.deeds == 40; i++) { Strike(second, raider, DamageDefOf.Cut, 20f); coat.HitPoints = coat.MaxHitPoints; }
            c.Step(tag.deeds == 41, "the second wearer's absorbed hit takes it to 41");
            tag.deeds = 99;
            int letters = AwakeningLetters();
            for (int i = 0; i < 400 && tag.deeds == 99; i++) { Strike(second, raider, DamageDefOf.Cut, 20f); coat.HitPoints = coat.MaxHitPoints; }
            var letter = Find.LetterStack.LettersListForReading.LastOrDefault();
            c.Step(tag.deeds == 100 && tag.awakened && tag.CurrentPercent == 30, "the 100th hit takes it to its 30% cap, fully awakened");
            c.Step(AwakeningLetters() == letters + 1 && (letter as ChoiceLetter)?.Text.ToString().Contains(tag.runicName) == true, "one awakening letter names the coat");
            for (int i = 0; i < 100; i++) { Strike(second, raider, DamageDefOf.Cut, 20f); coat.HitPoints = coat.MaxHitPoints; }
            c.Step(tag.deeds == 100 && AwakeningLetters() == letters + 1, "further hits change nothing and send no second letter");
            c.Step(Fixtures.Line(Fixtures.Card(coat), CoatLabel) == "30%, fully awakened", "the card says fully awakened");
            second.apparel.DestroyAll();
            c.Conclude();
        }
        raider.Destroy();
    }

    private static Faction HostileFaction() =>
        Find.FactionManager.FirstFactionOfDef(FactionDefOf.Pirate) ?? Find.FactionManager.AllFactionsListForReading.First(f => !f.IsPlayer && !f.Hidden && f.def.humanlikeFaction && f.HostileTo(Faction.OfPlayer));

    private static Pawn SpawnHostile(IntVec3 cell)
    {
        var faction = HostileFaction();
        var pawn = PawnGenerator.GeneratePawn(faction.def.basicMemberKind ?? DefDatabase<PawnKindDef>.GetNamedSilentFail("Pirate") ?? PawnKindDefOf.Villager, faction);
        GenSpawn.Spawn(pawn, cell, Find.CurrentMap);
        return pawn;
    }

    // Kills the victim as a hit from the killer's wielded weapon does. True when it died.
    private static bool Slay(Pawn victim, Pawn killer)
    {
        victim.Kill(new DamageInfo(DamageDefOf.Cut, 9999f, 999f, -1f, killer, null, killer.equipment.Primary.def));
        return victim.Dead;
    }

    private static int AwakeningLetters() => Find.LetterStack.LettersListForReading.Count(l => l.Label.ToString() == "Runic gear awakened");

    private static void CheckDraw(CaseScope c, IReadOnlyList<Tradition> drawn, List<LostTraditionDef> defs)
    {
        c.Observe("drawn", Fingerprint(drawn));
        foreach (var rules in LostFlavours.All)
        {
            var mine = drawn.Where(t => t.Lost?.flavour == rules.Flavour).ToList();
            int pool = defs.Count(d => d.flavour == rules.Flavour);
            var (lo, hi) = rules.Count();
            int min = rules.Active() ? System.Math.Min(lo, pool) : 0, max = rules.Active() ? System.Math.Min(hi, pool) : 0;
            c.Step(mine.Count >= min && mine.Count <= max, "drew " + mine.Count + " " + rules.Flavour + ", between " + min + " and " + max);
        }
        c.Step(drawn.Select(t => t.lostDefName).Distinct().Count() == drawn.Count, "no lost tradition is drawn twice");
        c.Step(drawn.All(t => t.Lost is { } d && t.percent >= d.NewTagMin && t.percent <= d.NewTagMax && t.category == d.category && t.bonusDefName == d.bonus.defName),
            "each has its def's category and trait, at a size inside its def's range");
        c.Step(drawn.All(t => t.IsLost && !t.IsColony && t.Faction == null), "each belongs to no faction and is not the colony's");
        c.Step(drawn.Take(2).All(t => t.Lost?.flavour == LostFlavour.Ancient), "the Ancient traditions come first");
    }

    private static IEnumerable<ThingDef> Gear(GearCategory category) =>
        GearClassifier.DefsIn(category).Where(d => GearClassifier.TakesTags(d) && typeof(ThingWithComps).IsAssignableFrom(d.thingClass));

    private static Thing ById(string id) => id == null ? null : Find.CurrentMap.listerThings.AllThings.FirstOrDefault(t => t.thingIDNumber.ToString() == id);

    private static Thing Make(ThingDef def) => ThingMaker.MakeThing(def, def.MadeFromStuff ? GenStuff.DefaultStuffFor(def) : null);

    private static string ChainFingerprint(LostChains chains) =>
        string.Join(";", chains.Chains.Select(ch => ch.traditionDefName + "/" + ch.step));

    private static string Fingerprint(IEnumerable<Tradition> traditions) =>
        string.Join(";", traditions.OrderBy(t => t.lostDefName).Select(t => t.lostDefName + "/" + t.category + "/" + t.bonusDefName + "/" + t.percent));
}
