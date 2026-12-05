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
        RunicOnce = P + "runic-draw-happens-once",
        VoidDefs = P + "void-defs-load-with-anomaly", VoidDraw = P + "void-draws-only-with-anomaly-content", VoidLoot = P + "void-never-drops-from-loot-or-terminals",
        VoidChain = P + "void-chain-reaches-a-reforged-item", VoidLate = P + "save-without-void-draws-it-once-on-first-load-with-anomaly-content",
        VoidGone = P + "void-tags-and-draws-go-quiet-without-anomaly",
        ArchDefs = P + "archotech-defs-load-without-a-dlc", ArchDraw = P + "world-draws-exactly-one-archotech", ArchLoot = P + "archotech-never-drops-from-loot-or-terminals",
        ArchChain = P + "archotech-chain-reaches-a-reforged-item", ArchLate = P + "save-without-archotech-draws-one-once-and-keeps-the-rest",
        ArchReload = P + "archotech-draw-survives-a-reload";

    public override string Id => "makersmark-losttraditions";
    public override int SegmentCount => 5;
    public override int MapSize => 50;

    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(Canary, Levels.Mechanical, "the lost tradition defs and the world component are loaded"),
        new PlannedCase(Draw, Levels.Mechanical, "the new world drew two to four lost traditions (at most as many as there are defs), no def twice, each bonus inside its def's range, none known to the colony"),
        new PlannedCase(NoCraft, Levels.Mechanical, "after the colony learns a drawn lost tradition, neither a colony master's craft nor a non-master's in its category carries it"),
        new PlannedCase(AnyEra, Levels.Mechanical, "the tagging dev action puts the known lost tradition on the lowest and highest tech gear of its category in a normal slot, refuses another category or an unknown lost tradition, and the tag shrinks a faction tag on the same stat"),
        new PlannedCase(OneOff, Levels.Mechanical, "unique and persona weapons take no tag, and the tagging dev action refuses a known lost tradition of their category"),
        new PlannedCase(Card, Levels.Mechanical, "the info card shows the lost tradition's name and its bonus"),
        new PlannedCase(Before, Levels.Mechanical, "the drawn and known traditions are fingerprinted, with a faction tag, a learned faction tradition and a reforge order made as before"),
        new PlannedCase(Reload, Levels.Mechanical, "after save and load the world has the same lost traditions, the colony still knows its lost tradition, and the tagged item still carries it"),
        new PlannedCase(OldSave, Levels.Mechanical, "a save with no lost traditions draws them on load, and the faction tag, learned faction tradition and reforge order still match"),
        new PlannedCase(RunicDefs, Levels.Mechanical, "with Ideology the six Runic defs (two Blade, Blunt, Bow, Headgear, Armour) load without config errors, with no effect and a fixed 10% start and 30% cap"),
        new PlannedCase(ConfigRules, Levels.Mechanical, "a Runic def with an effect or a start at or above its cap is a config error, an Ancient def with no effect is still one, and a Runic def needs no percent range"),
        new PlannedCase(RunicChain, Levels.Mechanical, "a Runic tradition's fragments exist, its study teaches it, a dev-action tag reforges it onto an item of its category with a relic part, and the info card shows its 10% start"),
        new PlannedCase(RunicLate, Levels.Mechanical, "a save that drew its Ancient traditions but no Runic ones draws 1-2 Runic on its first load with Ideology, and leaves the Ancient ones as they were"),
        new PlannedCase(RunicOnce, Levels.Mechanical, "the load after that draws nothing again"),
        new PlannedCase(RunicGone, Levels.Mechanical, "a Runic tag and a drawn Runic tradition whose def is gone survive a reload, and the effects, info card, chain and study code read them without error"),
        new PlannedCase(VoidDefs, Levels.Mechanical, "with Anomaly the six Void defs (Blade and Blunt Lifedrain, Pistol and Rifle Agony, Armour and Clothing Regrowth) load without config errors, each with 3 fragments and a 20-25% rolled size, and each effect fits only its categories"),
        new PlannedCase(VoidDraw, Levels.Mechanical, "the world drew 1-2 Void traditions without repeats with Anomaly content enabled; under the disabled playstyle none are drawn and the flavour is not marked drawn, and switching back draws them on the next load, once"),
        new PlannedCase(VoidLoot, Levels.Mechanical, "with only Void traditions unstarted nothing drops from loot or a terminal, and an ancient danger's drops never start a Void chain"),
        new PlannedCase(VoidChain, Levels.Mechanical, "a Void tradition's fragments exist, its study teaches it, a dev-action tag reforges it onto an item of its category with a relic part, and the info card shows its bonus and effect name"),
        new PlannedCase(VoidLate, Levels.Mechanical, "a save that drew its other flavours but no Void ones draws 1-2 Void on its first load with Anomaly content, and leaves the rest as they were"),
        new PlannedCase(VoidGone, Levels.Mechanical, "a Void tag and a drawn Void tradition whose def is gone survive a reload, and the effects, info card, chain and study code read them without error"),
        new PlannedCase(ArchDefs, Levels.Mechanical, "the six Archotech defs (Rifle Psychic daze, Blade Psychic panic, two Headgear with Psychic attunement and Calm mind, Armour Psychic ward, Utility Soothe aura) load without a DLC and without config errors, each with 4 fragments and a 25-30% rolled size, a def with 2 fragments is a config error, and each effect fits only its categories"),
        new PlannedCase(ArchDraw, Levels.Mechanical, "the new world drew exactly one Archotech tradition besides its other flavours, no def twice, with its bonus inside 25-30%, and the draw is marked done"),
        new PlannedCase(ArchLoot, Levels.Mechanical, "with only the Archotech tradition unstarted nothing drops from loot or a terminal, and a long run of drops never starts an Archotech chain"),
        new PlannedCase(ArchChain, Levels.Mechanical, "the Archotech tradition's four fragments exist, its study teaches it, a dev-action tag reforges it onto an item of its category with a relic part, and the info card shows its bonus and effect name"),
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
            c.Step(lost.Drawn.Any(t => t.Lost?.flavour == LostFlavour.Runic) && lost.HasDrawnFlavour(LostFlavour.Runic), "the drawn Runic traditions are still there after the reload");
            c.Conclude();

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
                g.Step(lost.Drawn.Any(t => t.Lost?.flavour == LostFlavour.Void) && lost.HasDrawnFlavour(LostFlavour.Void), "the drawn Void traditions are still there after the reload");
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
            var c = ctx.Begin(RunicLate);
            c.Step(lost != null && lost.HasDrawnFlavour(LostFlavour.Runic) && lost.HasDrawnFlavour(LostFlavour.Ancient), "the world has drawn both flavours");
            if (lost == null) yield break;
            var ancient = lost.Drawn.Where(t => t.Lost?.flavour == LostFlavour.Ancient).ToList();
            var runic = lost.Drawn.Where(t => t.Lost?.flavour == LostFlavour.Runic).ToList();
            c.Observe("drawn", Fingerprint(lost.Drawn));
            c.Step(Fingerprint(ancient) == ctx.Recall("ancientOnly"), "the Ancient traditions are the ones drawn before");
            c.Step(runic.Count >= 1 && runic.Count <= 2 && runic.Count == runic.Select(t => t.lostDefName).Distinct().Count(), "1-2 Runic traditions were drawn, no def twice");
            c.Step(runic.All(t => t.percent == 10), "each starts at 10%");
            string once = Fingerprint(lost.Drawn);
            ctx.Remember("lateDrawn", once);
            c.Conclude();

            var v = ctx.Begin(VoidLate);
            var voids = lost.Drawn.Where(t => t.Lost?.flavour == LostFlavour.Void).ToList();
            v.Step(lost.HasDrawnFlavour(LostFlavour.Void), "the world has drawn the Void flavour");
            v.Step(voids.Count >= 1 && voids.Count <= 2 && voids.Count == voids.Select(t => t.lostDefName).Distinct().Count(), "1-2 Void traditions were drawn, no def twice");
            v.Step(voids.All(t => t.percent >= t.Lost.minPercent && t.percent <= t.Lost.maxPercent), "each rolled a size inside its def's range");
            v.Step(Fingerprint(ancient) == ctx.Recall("ancientOnly"), "the Ancient traditions are still the ones drawn before");
            v.Conclude();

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

        {
            var c = ctx.Begin(VoidDefs);
            var voidDefs = defs.Where(d => d.flavour == LostFlavour.Void).ToList();
            c.Observe("anomaly", ModsConfig.AnomalyActive).Observe("void", string.Join(", ", voidDefs.Select(d => d.defName)));
            c.Step(ModsConfig.AnomalyActive, "Anomaly is active in this mod set");
            c.Step(voidDefs.Count == 6, "six Void defs loaded");
            c.Step(voidDefs.All(d => !d.ConfigErrors().Any()), "no Void def has a config error");
            var expected = new[] { (GearCategory.Blade, LostEffect.Lifedrain), (GearCategory.Blunt, LostEffect.Lifedrain), (GearCategory.Pistol, LostEffect.Agony),
                (GearCategory.Rifle, LostEffect.Agony), (GearCategory.Armour, LostEffect.Regrowth), (GearCategory.Clothing, LostEffect.Regrowth) };
            c.Step(expected.All(e => voidDefs.Count(d => d.category == e.Item1 && d.lostEffect == e.Item2) == 1), "one def each for Blade and Blunt (Lifedrain), Pistol and Rifle (Agony), Armour and Clothing (Regrowth)");
            c.Step(voidDefs.All(d => d.fragments == 3 && d.minPercent == 20 && d.maxPercent == 25), "each has 3 fragments and a 20-25% rolled size");
            c.Step(voidDefs.All(d => { int p = d.Roll().percent; return p >= 20 && p <= 25; }), "a rolled Void tradition lands inside its range");
            c.Step(voidDefs.All(d => !string.IsNullOrWhiteSpace(d.label) && !string.IsNullOrWhiteSpace(d.description)), "each has a name and lore");
            var cats = System.Enum.GetValues(typeof(GearCategory)).Cast<GearCategory>().Where(g => g != GearCategory.None).ToList();
            c.Step(cats.All(g => LostEffects.Fits(LostEffect.Lifedrain, g) == (g == GearCategory.Blade || g == GearCategory.Blunt)
                && LostEffects.Fits(LostEffect.Agony, g) == (g == GearCategory.Pistol || g == GearCategory.Rifle)
                && LostEffects.Fits(LostEffect.Regrowth, g) == (g == GearCategory.Armour || g == GearCategory.Clothing)), "each Void effect fits only its own categories");
            var probe = new LostTraditionDef { defName = "Probe", label = "probe", description = "probe", flavour = LostFlavour.Void, category = GearCategory.Rifle,
                bonus = voidDefs.First(d => d.category == GearCategory.Rifle).bonus, lostEffect = LostEffect.Lifedrain, minPercent = 20, maxPercent = 25 };
            c.Step(probe.ConfigErrors().Any(), "a Void def with an effect that does not fit its category is a config error");
            c.Step(new LostTraditionDef { defName = "Probe2", label = "probe", description = "probe", flavour = LostFlavour.Void, category = GearCategory.Rifle, bonus = probe.bonus, minPercent = 20, maxPercent = 25 }.ConfigErrors().Any(), "a Void def with no effect is a config error, as an Ancient one");
            c.Conclude();
        }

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

        {
            var c = ctx.Begin(VoidChain);
            var voidTradition = lost.Drawn.FirstOrDefault(t => t.Lost?.flavour == LostFlavour.Void);
            if (!Kit.Require(ctx, VoidChain, (voidTradition != null, "the world drew a Void tradition"))) yield break;
            var def = voidTradition.Lost;
            c.Observe("void", def.defName + " " + def.category + " " + def.lostEffect);
            var fragments = Enumerable.Range(1, def.fragments).Select(n => LostFragments.Make(def, n)).ToList();
            c.Step(fragments.Select(f => f.Number).Distinct().Count() == def.fragments && fragments.All(f => f.TraditionDef == def), "a fragment exists for each of its " + def.fragments + " numbers");
            c.Step(LostStudies.Current.Advance(voidTradition, 1f) && colony.Knows(voidTradition), "finishing its study teaches the colony the Void tradition");
            c.Step(voidTradition.NeedsRelicPart, "reforging with it spends an ancient relic part (until the shard ticket)");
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

        {
            var c = ctx.Begin(ArchDefs);
            var archDefs = defs.Where(d => d.flavour == LostFlavour.Archotech).ToList();
            c.Observe("archotech", string.Join(", ", archDefs.Select(d => d.defName)));
            c.Step(archDefs.Count == 6, "six Archotech defs loaded");
            c.Step(archDefs.All(d => !d.ConfigErrors().Any()), "no Archotech def has a config error");
            var expected = new[] { (GearCategory.Rifle, LostEffect.PsychicDaze), (GearCategory.Blade, LostEffect.PsychicPanic), (GearCategory.Headgear, LostEffect.PsychicAttunement),
                (GearCategory.Headgear, LostEffect.CalmMind), (GearCategory.Armour, LostEffect.PsychicWard), (GearCategory.Utility, LostEffect.SootheAura) };
            c.Step(expected.All(e => archDefs.Count(d => d.category == e.Item1 && d.lostEffect == e.Item2) == 1), "one def each for Rifle (daze), Blade (panic), Headgear (attunement and calm mind), Armour (ward) and Utility (soothe aura)");
            c.Step(archDefs.All(d => d.fragments == 4 && d.minPercent == 25 && d.maxPercent == 30), "each has 4 fragments and a 25-30% rolled size");
            c.Step(archDefs.All(d => { int p = d.Roll().percent; return p >= 25 && p <= 30; }), "a rolled Archotech tradition lands inside its range");
            c.Step(archDefs.All(d => !string.IsNullOrWhiteSpace(d.label) && !string.IsNullOrWhiteSpace(d.description)), "each has a name and lore");
            c.Step(archDefs.Select(d => d.category + "/" + d.bonus.defName + "/" + d.lostEffect).Distinct().Count() == archDefs.Count, "no category repeats a trait and effect pair");
            var cats = System.Enum.GetValues(typeof(GearCategory)).Cast<GearCategory>().Where(g => g != GearCategory.None).ToList();
            c.Step(cats.All(g => LostEffects.Fits(LostEffect.PsychicDaze, g) == g.IsWeapon()
                && LostEffects.Fits(LostEffect.PsychicPanic, g) == (g == GearCategory.Rifle || g == GearCategory.Blade)
                && LostEffects.Fits(LostEffect.PsychicAttunement, g) == g.IsApparel() && LostEffects.Fits(LostEffect.PsychicWard, g) == g.IsApparel()
                && LostEffects.Fits(LostEffect.SootheAura, g) == (g == GearCategory.Headgear || g == GearCategory.Armour || g == GearCategory.Utility)
                && LostEffects.Fits(LostEffect.CalmMind, g) == (g == GearCategory.Headgear)), "each Archotech effect fits only its own categories");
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
            c.Step(lost.HasDrawnFlavour(LostFlavour.Archotech) && LostFlavours.Active(LostFlavour.Archotech), "the flavour is active with no DLC condition and is marked drawn");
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
            c.Step(archTradition.NeedsRelicPart, "reforging with it spends an ancient relic part (until the persona core ticket)");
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
            var runicDef = defs.First(d => d.flavour == LostFlavour.Runic);
            var ghost = runicDef.Roll();
            ghost.lostDefName = Ghost;
            ((List<Tradition>)lost.Drawn).Add(ghost);
            var ghostItem = Make(Gear(runicDef.category).First());
            ghostItem.TryGetComp<CompQuality>()?.SetQuality(QualityCategory.Normal, ArtGenerationContext.Colony);
            GenSpawn.Spawn(ghostItem, area.CenterCell + new IntVec3(1, 0, 2), map);
            c.Step(CompMakerTags.Of(ghostItem)?.Add(ghost) == true, "an item carries a Runic tag whose def is not loaded");
            // The same for a Void tradition, as after removing Anomaly.
            var voidDef = defs.First(d => d.flavour == LostFlavour.Void);
            var voidGhost = voidDef.Roll();
            voidGhost.lostDefName = GhostVoid;
            ((List<Tradition>)lost.Drawn).Add(voidGhost);
            var voidGhostItem = Make(Gear(voidDef.category).First());
            voidGhostItem.TryGetComp<CompQuality>()?.SetQuality(QualityCategory.Normal, ArtGenerationContext.Colony);
            GenSpawn.Spawn(voidGhostItem, area.CenterCell + new IntVec3(2, 0, 2), map);
            c.Step(CompMakerTags.Of(voidGhostItem)?.Add(voidGhost) == true, "an item carries a Void tag whose def is not loaded");
            c.Observe("drawn", Fingerprint(lost.Drawn));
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
        string.Join(";", traditions.Select(t => t.lostDefName + "/" + t.category + "/" + t.bonusDefName + "/" + t.percent));
}
