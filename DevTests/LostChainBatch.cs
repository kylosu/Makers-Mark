using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using RimWorldDevTests;
using Verse;
using Verse.AI.Group;

namespace MakersMark.DevTests;

// The first fragment of a lost tradition and the ancient site with the second. Ancient dangers (their loot) and, with Ideology,
// hacked ancient complex terminals give a first fragment for a tradition whose chain has not started, never within the cooldown.
// Getting it sends a letter and starts the quest, whose site holds the second fragment. Two variants share the cases: one with
// the DLCs (the terminal path) and one with Core only (nothing errors, ancient dangers still drop).
public sealed class LostChainBatch : Batch
{
    private const string P = "makersmark.lostchain.";
    private const string Canary = P + "canary", Temple = P + "ancient-danger-loot-can-drop-a-first-fragment",
        Gate = P + "no-drop-for-a-started-chain-or-within-the-cooldown", Sealed = P + "a-fragment-is-found-when-the-colony-has-it",
        Found = P + "finding-it-sends-the-letter-and-starts-the-quest-with-the-site", Second = P + "the-second-fragment-is-in-the-site-and-its-pickup-signals",
        SiteMap = P + "the-sites-map-holds-the-second-fragment", Terminal = P + "a-hacked-ancient-terminal-can-drop-one", NoIdeology = P + "without-ideology-the-terminal-hook-is-inert",
        RunicWording = P + "a-runic-chain-speaks-of-stones-and-an-ancient-one-is-unchanged",
        ArchotechWording = P + "an-archotech-chain-speaks-of-signals-and-machine-minds",
        LootFlavours = P + "loot-drops-ancient-or-runic-never-void-or-archotech", RelicHunt = P + "a-successful-relic-hunt-gives-a-runic-first-fragment",
        Study = P + "studying-an-anomaly-can-drop-a-void-first-fragment",
        Device = P + "destroying-an-archotech-device-drops-an-archotech-first-fragment", Reload = P + "reload-keeps-the-chain-and-the-cooldown",
        VoidGuard = P + "a-void-chains-site-is-guarded-by-entities-not-a-stash-threat", ArchotechGuard = P + "an-archotech-chains-site-is-guarded-by-mechanoids-and-the-last-but-one-holds-a-persona-core",
        NoAnomaly = P + "without-anomaly-there-is-no-entity-guard-and-the-ancient-site-keeps-its-threat",
        SettingOff = P + "with-lost-traditions-off-no-source-starts-a-chain-and-a-placed-one-carries-on";

    private readonly bool coreOnly;

    public LostChainBatch(bool coreOnly) { this.coreOnly = coreOnly; }

    public override string Id => coreOnly ? "makersmark-lostchain-core" : "makersmark-lostchain";
    public override int SegmentCount => 2;
    public override int MapSize => 50;

    public override IReadOnlyList<PlannedCase> Plan
    {
        get
        {
            var plan = new List<PlannedCase>
            {
                new PlannedCase(Canary, Levels.Mechanical, "the chain's numbers, quest, site part and ancient danger loot option are loaded, with the terminal def present only with Ideology"),
                new PlannedCase(Temple, Levels.Mechanical, "the loot option makes a first fragment of a drawn tradition and the chain counts as placed"),
                new PlannedCase(Gate, Levels.Mechanical, "while the cooldown runs, or every drawn tradition's chain has started, the option makes nothing; after it, only an unstarted tradition's"),
                new PlannedCase(Sealed, Levels.Mechanical, "a fragment in a sealed casket, another faction's pack or no hands is not the colony's; in a colonist's pack or in the open on the home map it is"),
                new PlannedCase(Found, Levels.PlayerWorkflow, "the colony getting a placed first fragment sends the letter naming the tradition, starts its quest and reveals a site on the world map"),
                new PlannedCase(SiteMap, Levels.PlayerWorkflow, "the site's own map, once generated, has the second fragment lying on it, not yet the colony's"),
                new PlannedCase(Second, Levels.PlayerWorkflow, "the site holds the second fragment of the same tradition, and a colonist taking it signals the quest and moves the chain on"),
            };
            plan.Add(new PlannedCase(LootFlavours, Levels.Mechanical, "the loot roll's first fragments are only Ancient or Runic (Runic only with Ideology), never Void or Archotech"));
            if (!coreOnly) plan.Add(new PlannedCase(RelicHunt, Levels.PlayerWorkflow, "a RelicHuntSuccess event gives one found Runic first fragment and its quest; within the cooldown, with no Runic tradition left, or with only other flavours unstarted it gives nothing; a terminal never drops a Runic one"));
            if (coreOnly) plan.Add(new PlannedCase(NoIdeology, Levels.Mechanical, "with no Ideology there is no terminal def, the hook is applied and a hack drops nothing and logs nothing"));
            else plan.Add(new PlannedCase(Terminal, Levels.PlayerWorkflow, "hacking an ancient complex terminal gives its hacker a first fragment, finds it at once and starts the quest; a second hack within the cooldown gives none"));
            if (!coreOnly) plan.Add(new PlannedCase(RunicWording, Levels.PlayerWorkflow, "a Runic chain's first letter, quest, site, fragment and holder text speak of carved stones and an old cairn, its fragment item and study lines are worded the same, and an Ancient chain keeps its wording"));
            plan.Add(new PlannedCase(ArchotechWording, Levels.PlayerWorkflow, "an Archotech chain's first letter, quest, fragment item, holder letters and study lines speak of records, an archotech signal and machine minds, and say nothing of ruins or archives"));
            if (!coreOnly) plan.Add(new PlannedCase(Study, Levels.PlayerWorkflow, "with the chance at 1 a study session that gives knowledge drops a Void first fragment next to the studier, found at once; none inside the cooldown, with no unstarted Void tradition, under the disabled playstyle, or for a session without knowledge; it is never another flavour's"));
            plan.Add(new PlannedCase(Device, Levels.PlayerWorkflow, "killing a crashed ship part (and with Royalty a condition causer, a defoliator or an auto-mortar) on the home map drops one Archotech first fragment with its leavings, placed then found by the colony with its quest; deconstructing it, a started chain or the cooldown drops nothing; the device list loads without Royalty; it is never another flavour's"));
            plan.Add(new PlannedCase(SettingOff, Levels.PlayerWorkflow, "with the Lost traditions setting off, loot, a hacked terminal, a relic hunt, anomaly study and a destroyed archotech device start no chain; a fragment placed before the switch is still found with its quest; turned back on, loot drops one again, once"));
            if (coreOnly) plan.Add(new PlannedCase(NoAnomaly, Levels.Mechanical, "with no Anomaly the entity guard part is not loaded, an Ancient chain's site is guarded by a vanilla item stash threat and no entity part"));
            else plan.Add(new PlannedCase(VoidGuard, Levels.PlayerWorkflow, "a Void chain's quest, site, fragment and letters speak of whispers, shards and a sealed vault; its site holds fragment 2 and is guarded by the entity guard part and no vanilla stash threat; its map spawns hostile Entities of one listed kind and keeps the fragment; an Ancient chain's site has a vanilla threat and no entity guard"));
            plan.Add(new PlannedCase(ArchotechGuard, Levels.PlayerWorkflow, "an Archotech chain's quest site holds fragment 2 and a persona core (three fragments), is guarded by sleeping mechanoids (a mech cluster only with Royalty and its chance) and has no other stash threat; the guard tag is on the mechanoid parts, a site of fragment 1 or another flavour holds no persona core"));
            plan.Add(new PlannedCase(Reload, Levels.Mechanical, "after save and load the chain's step, its quest, a placed fragment in its casket and the cooldown are as before"));
            return plan;
        }
    }

    private static ThingSetMaker_Sum.Option TempleOption()
    {
        var temple = DefDatabase<ThingSetMakerDef>.GetNamedSilentFail("MapGen_AncientTempleContents");
        return (temple?.root as ThingSetMaker_Sum)?.options.FirstOrDefault(o => o.thingSetMaker is ThingSetMaker_LostFragment);
    }

    private static LostFragment Drop(ThingSetMaker_Sum.Option option) => option.thingSetMaker.Generate().OfType<LostFragment>().SingleOrDefault();

    /// <summary>A drop of an Ancient tradition's first fragment: Runic ones can drop too, and these cases follow the Ancient chain.</summary>
    private static LostFragment DropAncient(LostChains chains, ThingSetMaker_Sum.Option option)
    {
        for (int i = 0; i < 60; i++)
        {
            chains.Clear();
            var f = Drop(option);
            if (f == null || f.TraditionDef.flavour == LostFlavour.Ancient) return f;
            f.Destroy();
        }
        chains.Clear();
        return null;
    }

    private static Site LostSite(LostTraditionDef def) =>
        Find.WorldObjects.Sites.FirstOrDefault(s => s.parts.Any(p => p.def.defName.StartsWith("MakersMark_LostFragmentStash") && p.things != null
            && p.things.OfType<LostFragment>().Any(f => f.TraditionDefName == def.defName)));

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        yield return Wait.Ticks(2);
        // The full batch tests Runic and Void chains and the Ideology terminal; a set without those DLCs belongs to the core variant.
        if (!coreOnly && !(ModsConfig.IdeologyActive && ModsConfig.AnomalyActive))
        {
            Kit.SkipRemaining(ctx, this, "needs Ideology and Anomaly; makersmark-lostchain-core covers a set without them", CoverageReasons.NotApplicable);
            yield break;
        }
        // These cases follow a three-fragment chain, whatever the XML gives each tradition; chain lengths have their own batch.
        LostFragmentCounts.SetAll(3);
        var map = ctx.Map;
        var lost = LostTraditions.Current;
        var chains = LostChains.Current;

        if (index == 1)
        {
            var c = ctx.Begin(Reload);
            if (!Kit.Require(ctx, Reload, (chains != null && lost != null, "the components are on the loaded world"))) yield break;
            var found = DefDatabase<LostTraditionDef>.GetNamed(ctx.Recall("found"));
            var placed = DefDatabase<LostTraditionDef>.GetNamed(ctx.Recall("placed"));
            var foundChain = chains.Of(found);
            c.Step(foundChain != null && foundChain.step >= ChainStep.Found, "the found chain is still found");
            var savedQuest = foundChain?.Quest;
            c.Step(savedQuest != null && savedQuest.State == QuestState.Ongoing && savedQuest.root == LostChainDefOf.MakersMark_LostChain, "its quest is still ongoing");
            c.Step(Find.WorldObjects.Sites.Any(site => site.parts.Any(p => p.def.defName == "MakersMark_LostFragmentStash")), "its site is still on the world map");
            var placedChain = chains.Of(placed);
            c.Step(placedChain != null && placedChain.step == ChainStep.Placed && placedChain.firstFragment is LostFragment f && f.Number == 1, "the other chain is still placed, with its fragment");
            c.Observe("cooldown", chains.LastDropTick + " saved as " + ctx.Recall("lastDrop"));
            c.Step(chains.LastDropTick.ToString() == ctx.Recall("lastDrop") && !chains.CooldownElapsed, "the cooldown is still running from the same tick");
            chains.Poll();
            c.Step(chains.Of(placed)?.step == ChainStep.Placed, "the sealed fragment is not found by a poll after the load");
            chains.Clear();
            c.Conclude();
            yield break;
        }

        var option = TempleOption();
        var settings = LostChains.Settings;
        var area = Kit.Area(ctx, 14, 9);
        var near = area.CenterCell;
        {
            var c = ctx.Begin(Canary);
            c.Step(LostChainDefOf.MakersMark_LostChainSettings != null && settings.cooldownDays > 0f && settings.terminalChance > 0f && settings.terminalChance <= 1f, "the chain's numbers are in XML");
            c.Observe("cooldownDays", settings.cooldownDays);
            c.Step(LostChainDefOf.MakersMark_LostChain != null && DefDatabase<SitePartDef>.GetNamedSilentFail("MakersMark_LostFragmentStash") != null, "the quest and the site part are loaded");
            c.Step(option != null && option.chance > 0f && option.chance < 1f, "the ancient danger loot has a first fragment option with an XML chance between 0 and 1");
            c.Step((ThingDefOf.AncientTerminal != null) == ModsConfig.IdeologyActive, "the ancient terminal def exists exactly when Ideology is active");
            c.Step(lost != null && lost.Drawn.Count >= 2 && chains != null, "the world drew at least two lost traditions");
            c.Step(!near.Fogged(map), "the test area is out of the fog");
            if (option == null || lost == null || lost.Drawn.Count < 2 || chains == null) yield break;
            c.Conclude();
        }

        chains.Clear();
        LostTraditionDef firstDef;
        {
            var c = ctx.Begin(Temple);
            var fragment = Drop(option);
            c.Step(fragment != null && fragment.Number == 1, "the option made one first fragment");
            firstDef = fragment?.TraditionDef;
            c.Step(firstDef != null && lost.Of(firstDef) != null, "of a tradition this world drew");
            c.Step(chains.Of(firstDef)?.step == ChainStep.Placed, "the chain counts as started, placed");
            c.Step(chains.LastDropTick >= 0, "the cooldown has begun");
            if (fragment == null) yield break;
            fragment.Destroy();
            c.Conclude();
        }

        {
            var c = ctx.Begin(Gate);
            chains.Clear();
            var first = Drop(option);
            c.Step(first != null && !option.thingSetMaker.CanGenerate(default), "right after one drop the option cannot make another");
            c.Step(Drop(option) == null, "and makes nothing");
            chains.LastDropTick = -1;
            var second = Drop(option);
            c.Step(second != null && second.TraditionDefName != first.TraditionDefName, "after the cooldown it drops another tradition's, not the started one's");
            // Every drawn tradition started, the cooldown over: nothing drops.
            var stand = new List<LostFragment>();
            foreach (var d in chains.Unstarted()) { var f = LostFragments.Make(d, 1); stand.Add(f); AddChain(chains, new LostChain { traditionDefName = d.defName, step = ChainStep.Placed, firstFragment = f }); }
            chains.LastDropTick = -1;
            c.Step(chains.Unstarted().Count == 0 && chains.CooldownElapsed && !option.thingSetMaker.CanGenerate(default) && Drop(option) == null, "with every drawn tradition started and no cooldown, nothing drops");
            foreach (var f in stand) f.Destroy();
            first.Destroy();
            second.Destroy();
            chains.Clear();
            c.Conclude();
        }

        var colonist = Kit.Worker(ctx, near + new IntVec3(0, 0, -3), WorkTypeDefOf.Research, SkillDefOf.Intellectual);
        colonist.workSettings.SetPriority(WorkTypeDefOf.Research, 0);
        {
            var c = ctx.Begin(Sealed);
            var fragment = LostFragments.Make(lost.Drawn[0].Lost, 1);
            c.Step(!LostChains.IsWithColony(fragment), "a fragment held by nothing is not the colony's");
            var raider = Find.FactionManager.AllFactionsListForReading.FirstOrDefault(f => !f.IsPlayer && f.HostileTo(Faction.OfPlayer) && f.def.humanlikeFaction && !f.def.hidden);
            if (raider != null)
            {
                var pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(raider.RandomPawnKind(), raider, forceGenerateNewPawn: true));
                pawn.inventory.innerContainer.TryAdd(fragment);
                c.Step(!LostChains.IsWithColony(fragment), "in another faction's pack it is not");
                pawn.inventory.innerContainer.Remove(fragment);
                pawn.Destroy();
            }
            var casket = (Building_Casket)ThingMaker.MakeThing(ThingDefOf.AncientCryptosleepCasket);
            GenSpawn.Spawn(casket, near + new IntVec3(3, 0, 0), map);
            c.Step(casket.TryAcceptThing(fragment) && fragment.ParentHolder == casket, "(setup) the fragment is in the casket");
            c.Step(!LostChains.IsWithColony(fragment), "inside a sealed casket on the home map it is not");
            casket.GetDirectlyHeldThings().Remove(fragment);
            casket.Destroy();
            colonist.inventory.innerContainer.TryAdd(fragment);
            c.Step(LostChains.IsWithColony(fragment), "in a colonist's pack it is");
            colonist.inventory.innerContainer.Remove(fragment);
            GenSpawn.Spawn(fragment, near, map);
            c.Step(LostChains.IsWithColony(fragment), "lying unfogged on the home map it is");
            fragment.Destroy();
            c.Conclude();
        }

        LostTraditionDef foundDef = null;
        Quest quest = null;
        Site foundSite = null;
        {
            var c = ctx.Begin(Found);
            chains.Clear();
            var fragment = DropAncient(chains, option);
            foundDef = fragment?.TraditionDef;
            if (!Kit.Require(ctx, Found, (fragment != null, "the option made a fragment"))) yield break;
            int letters = Find.LetterStack.LettersListForReading.Count;
            chains.Poll();
            c.Step(chains.Of(foundDef) == null, "a fragment that never reached the world frees its tradition to drop again");
            chains.Clear();
            fragment.Destroy();
            fragment = DropAncient(chains, option);
            foundDef = fragment.TraditionDef;
            var holding = (Building_Casket)ThingMaker.MakeThing(ThingDefOf.AncientCryptosleepCasket);
            GenSpawn.Spawn(holding, near + new IntVec3(-4, 0, 0), map);
            c.Step(holding.TryAcceptThing(fragment), "(setup) the fragment is sealed in a casket");
            chains.Poll();
            c.Step(chains.Of(foundDef)?.step == ChainStep.Placed && Find.LetterStack.LettersListForReading.Count == letters, "while it is sealed in a casket a poll changes nothing");
            holding.GetDirectlyHeldThings().Remove(fragment);
            holding.Destroy();
            GenSpawn.Spawn(fragment, near, map);
            chains.Poll();
            var chain = chains.Of(foundDef);
            c.Step(chain.step == ChainStep.Found, "once it lies in the open the chain is found");
            c.Step(Find.LetterStack.LettersListForReading.Skip(letters).Any(l => l.Label.ToString().Contains(foundDef.LabelCap)), "a letter names the lost tradition");
            quest = chain.Quest;
            c.Step(quest != null && quest.State == QuestState.Ongoing && quest.root == LostChainDefOf.MakersMark_LostChain, "its quest is ongoing");
            c.Observe("quest", quest?.name);
            c.Step(quest != null && quest.name.Contains(foundDef.LabelCap), "named for the tradition");
            var site = LostSite(foundDef);
            c.Step(site != null && site.Spawned, "a site is on the world map");
            foundSite = site;
            c.Observe("site", site?.Label);
            c.Step(quest?.PartsListForReading.OfType<QuestPart_LostFragmentWatch>().Any() == true, "the quest watches for the second fragment");
            int before = Find.LetterStack.LettersListForReading.Count;
            chains.Poll();
            c.Step(Find.LetterStack.LettersListForReading.Count == before && Find.QuestManager.QuestsListForReading.Count(q => q.root == LostChainDefOf.MakersMark_LostChain) == 1, "a later poll starts no second quest or letter");
            fragment.Destroy();
            c.Conclude();
        }

        {
            var c = ctx.Begin(Second);
            var site = quest == null ? null : LostSite(foundDef);
            if (!Kit.Require(ctx, Second, (site != null, "the quest's site is on the world map"))) yield break;
            var part = site.parts.First(p => p.def.defName.StartsWith("MakersMark_LostFragmentStash"));
            var second = part.things.OfType<LostFragment>().First();
            c.Step(second.Number == 2 && second.TraditionDefName == foundDef.defName, "the site holds fragment 2 of the same tradition");
            c.Observe("site contents", string.Join(", ", part.things.Select(t => t.LabelCap)));
            var watch = quest.PartsListForReading.OfType<QuestPart_LostFragmentWatch>().First();
            chains.Poll();
            c.Step(!watch.Fired && chains.Of(foundDef).step == ChainStep.Found, "while the fragment is in the site the chain stays at the first step");
            // The colony takes it out of the site (the site's map is not generated here).
            part.things.Remove(second);
            colonist.inventory.innerContainer.TryAdd(second);
            chains.Poll();
            c.Step(watch.Fired, "a colonist carrying it fires the watch");
            c.Step(chains.Of(foundDef).step >= ChainStep.LastRevealed, "the chain is past its second step");
            c.Step(quest.State == QuestState.Ongoing, "the quest goes on, for the steps that follow");
            c.Conclude();
            // Back in the site for the reload case, which looks the site up by its fragment.
            colonist.inventory.innerContainer.Remove(second);
            part.things.TryAdd(second);
            ctx.Remember("found", foundDef.defName);

            // The site's own map: the stash gen step puts the second fragment on it, where the colony does not have it yet.
            var c2 = ctx.Begin(SiteMap);
            var siteMap = GetOrGenerateMapUtility.GetOrGenerateMap(site.Tile, new IntVec3(50, 1, 50), null);
            var onSite = siteMap == null ? null : LostFragments.Of(foundDef).FirstOrDefault(f => f.Number == 2 && f.MapHeld == siteMap);
            c2.Step(siteMap != null, "the site's map generated");
            c2.Step(onSite != null && onSite.Spawned, "fragment 2 lies on it");
            c2.Step(onSite != null && !LostChains.IsWithColony(onSite), "and is not the colony's until a colonist carries it off");
            if (siteMap != null)
            {
                onSite?.DeSpawn();
                onSite?.Destroy();
                Current.Game.DeinitAndRemoveMap(siteMap, false);
            }
            c2.Conclude();
        }

        if (!coreOnly)
        {
            var c = ctx.Begin(RunicWording);
            var runic = lost.Drawn.Select(t => t.Lost).FirstOrDefault(d => d?.flavour == LostFlavour.Runic)
                ?? DefDatabase<LostTraditionDef>.AllDefs.FirstOrDefault(d => d.flavour == LostFlavour.Runic);
            if (!Kit.Require(ctx, RunicWording, (runic != null && foundDef != null, "a Runic def and the Ancient chain of the earlier case exist"))) yield break;
            // The Ancient chain of the earlier case keeps the base lines, the quest name and the ancient archive.
            c.Step(foundDef.flavour == LostFlavour.Ancient && LostWording.Key("MakersMark_FragmentFoundText", foundDef) == "MakersMark_FragmentFoundText"
                && LostWording.Key("MakersMark_QuestStudyFragments", foundDef) == "MakersMark_QuestStudyFragments", "an Ancient def reads the base lines");
            c.Step(quest != null && quest.name.StartsWith("The lost", System.StringComparison.OrdinalIgnoreCase), "the Ancient quest is still 'The lost ...'");
            var ancientSecond = LostFragments.Make(foundDef, 2);
            c.Step(ancientSecond.LabelCap.ToString().Contains("fragment 2") && ancientSecond.DescriptionDetailed == LostFragmentDefOf.MakersMark_LostFragment.description, "an Ancient fragment is still labelled and described by its def");
            ancientSecond.Destroy();
            c.Step(LostWording.StashPart(LostFlavour.Ancient)?.defName == "MakersMark_LostFragmentStash", "the Ancient chain's site is the ancient archive");

            chains.Clear();
            chains.LastDropTick = -1;
            var firstRunic = LostFragments.Make(runic, 1);
            AddChain(chains, new LostChain { traditionDefName = runic.defName, step = ChainStep.Placed, firstFragment = firstRunic });
            int lettersBefore = Find.LetterStack.LettersListForReading.Count;
            GenSpawn.Spawn(firstRunic, near, map);
            chains.Poll();
            var runicChain = chains.Of(runic);
            c.Step(runicChain?.step == ChainStep.Found, "the Runic chain is found");
            var letter = Find.LetterStack.LettersListForReading.Skip(lettersBefore).OfType<ChoiceLetter>().FirstOrDefault(l => l.Label.ToString().Contains(runic.LabelCap));
            c.Observe("letter", letter?.Label.ToString() + " | " + letter?.Text.ToString());
            c.Step(letter != null && letter.Label.ToString().StartsWith("An old way") && letter.Text.ToString().Contains("carved stone") && !letter.Text.ToString().Contains("ruins"), "the first letter speaks of an old way and a carved stone");
            var runicQuest = runicChain?.Quest;
            c.Observe("quest", runicQuest?.name + " | " + runicQuest?.description.ToString());
            c.Step(runicQuest != null && runicQuest.name.StartsWith("The old way of", System.StringComparison.OrdinalIgnoreCase) && runicQuest.description.ToString().Contains("saga") && !runicQuest.description.ToString().Contains("ancient archive"), "the quest is named and told in the old ways");
            var runicSite = Find.WorldObjects.Sites.FirstOrDefault(site => site.parts.Any(p => p.things != null && p.things.OfType<LostFragment>().Any(f => f.TraditionDefName == runic.defName)));
            var runicPart = runicSite?.parts.FirstOrDefault(p => p.things != null);
            c.Observe("site", runicSite?.Label + " / " + runicPart?.def.defName);
            c.Step(runicPart != null && runicPart.def.defName == "MakersMark_LostFragmentStash_Runic" && runicPart.def.label == "old cairn", "the site is an old cairn");
            var stone = runicPart?.things.OfType<LostFragment>().FirstOrDefault();
            c.Observe("fragment", stone?.LabelCap + " | " + stone?.DescriptionDetailed);
            c.Step(stone != null && stone.LabelCap.ToString().Contains("stone 2") && stone.DescriptionDetailed.Contains("carved stone"), "the fragment is a numbered stone with its own description");
            c.Step(runicQuest != null && runicQuest.PartsListForReading.OfType<QuestPart_LostFragmentWatch>().Any(w => w.DescriptionPart != null && w.DescriptionPart.Contains("cairn")), "the quest's line speaks of the cairn");
            if (stone != null)
            {
                runicPart.things.Remove(stone);
                colonist.inventory.innerContainer.TryAdd(stone);
                int before = Find.LetterStack.LettersListForReading.Count;
                chains.Poll();
                var next = Find.LetterStack.LettersListForReading.Skip(before).OfType<ChoiceLetter>().Select(l => l.Label.ToString() + " | " + l.Text.ToString()).ToList();
                c.Observe("after the second stone", string.Join(" // ", next));
                c.Step(next.Count > 0 && next.All(t => t.ToLowerInvariant().Contains("stone")) && !next.Any(t => t.Contains("fragment")), "the holder letter speaks of stones, not fragments");
                colonist.inventory.innerContainer.Remove(stone);
                stone.Destroy();
            }
            c.Step(LostWording.Key("MakersMark_LostTraditionLearned", runic) == "MakersMark_LostTraditionLearned_Runic"
                && LostWording.Own("StudyFragmentsReport", runic) == "reading carved stones.", "the study's learned message and job report are the Runic ones");
            firstRunic.Destroy();
            chains.Clear();
            c.Conclude();
        }

        {
            var c = ctx.Begin(ArchotechWording);
            var arch = DefDatabase<LostTraditionDef>.AllDefs.FirstOrDefault(d => d.flavour == LostFlavour.Archotech);
            if (!Kit.Require(ctx, ArchotechWording, (arch != null, "an Archotech def exists"))) yield break;
            c.Step(LostWording.Key("MakersMark_FragmentFoundText", arch) == "MakersMark_FragmentFoundText_Archotech"
                && LostWording.Key("MakersMark_QuestStudyFragments", arch) == "MakersMark_QuestStudyFragments_Archotech"
                && LostWording.Key("MakersMark_LostTraditionLearned", arch) == "MakersMark_LostTraditionLearned_Archotech"
                && LostWording.Own("StudyFragmentsReport", arch) == "decoding archotech records.", "the Archotech def has its own lines");

            chains.Clear();
            chains.LastDropTick = -1;
            var firstArch = LostFragments.Make(arch, 1);
            AddChain(chains, new LostChain { traditionDefName = arch.defName, step = ChainStep.Placed, firstFragment = firstArch });
            int lettersBefore = Find.LetterStack.LettersListForReading.Count;
            GenSpawn.Spawn(firstArch, near, map);
            chains.Poll();
            var archChain = chains.Of(arch);
            c.Step(archChain?.step == ChainStep.Found, "the Archotech chain is found");
            var letter = Find.LetterStack.LettersListForReading.Skip(lettersBefore).OfType<ChoiceLetter>().FirstOrDefault(l => l.Label.ToString().Contains(arch.LabelCap));
            c.Observe("letter", letter?.Label.ToString() + " | " + letter?.Text.ToString());
            c.Step(letter != null && letter.Label.ToString().StartsWith("An archotech signal") && letter.Text.ToString().Contains("machine mind") && !letter.Text.ToString().Contains("ruins") && !letter.Text.ToString().Contains("archive"), "the first letter speaks of an archotech signal and a machine mind");
            var archQuest = archChain?.Quest;
            c.Observe("quest", archQuest?.name + " | " + archQuest?.description.ToString());
            c.Step(archQuest != null && archQuest.name.StartsWith("The archotech signal of", System.StringComparison.OrdinalIgnoreCase) && archQuest.description.ToString().Contains("machine mind") && !archQuest.description.ToString().Contains("ancient archive that"), "the quest is named and told in machine minds");
            var archSite = LostSite(arch);
            var record = archSite?.parts.Where(p => p.things != null).SelectMany(p => p.things.OfType<LostFragment>()).FirstOrDefault(f => f.TraditionDefName == arch.defName);
            c.Observe("fragment", record?.LabelCap + " | " + record?.DescriptionDetailed);
            c.Step(record != null && record.LabelCap.ToString().Contains("record 2") && record.DescriptionDetailed.Contains("machine mind"), "the fragment is a numbered record with its own description");
            c.Step(archSite != null && archSite.parts.Any(p => p.def.defName == "MakersMark_LostFragmentStash_Archotech" && p.def.label == "fallen machine")
                && !archSite.parts.Any(p => p.def.defName == "MakersMark_LostFragmentStash"), "the site is a fallen machine, not the ancient archive");
            c.Step(archQuest != null && archQuest.PartsListForReading.OfType<QuestPart_LostFragmentWatch>().Any(w => w.DescriptionPart != null && w.DescriptionPart.Contains("machine fell")), "the quest's line speaks of where the machine fell");
            if (record != null)
            {
                archSite.parts.First(p => p.things != null && p.things.Contains(record)).things.Remove(record);
                colonist.inventory.innerContainer.TryAdd(record);
                int before = Find.LetterStack.LettersListForReading.Count;
                chains.Poll();
                var next = Find.LetterStack.LettersListForReading.Skip(before).OfType<ChoiceLetter>().Select(l => l.Label.ToString() + " | " + l.Text.ToString()).ToList();
                c.Observe("after the second record", string.Join(" // ", next));
                c.Step(next.Count > 0 && next.All(t => t.ToLowerInvariant().Contains("record")) && !next.Any(t => t.Contains("fragment")), "the next letter speaks of records, not fragments");
                colonist.inventory.innerContainer.Remove(record);
                record.Destroy();
            }
            // Ancient wording is untouched by the new lines.
            c.Step(LostWording.Key("MakersMark_FragmentFoundText", foundDef) == "MakersMark_FragmentFoundText", "an Ancient def still reads the base lines");
            firstArch.Destroy();
            chains.Clear();
            c.Conclude();
        }

        if (coreOnly)
        {
            var c = ctx.Begin(NoIdeology);
            var hack = AccessTools.Method(typeof(CompHackable), "OnHacked");
            var owners = Harmony.GetPatchInfo(hack)?.Postfixes.Select(p => p.owner) ?? Enumerable.Empty<string>();
            c.Step(ThingDefOf.AncientTerminal == null, "there is no ancient terminal def");
            c.Step(owners.Contains(MakersMarkMod.HarmonyId), "the hack hook is applied all the same");
            chains.Clear();
            var comp = new CompHackable { parent = (ThingWithComps)ThingMaker.MakeThing(ThingDefOf.Wall, ThingDefOf.WoodLog) };
            Patch_CompHackable_OnHacked_Fragment.Postfix(comp, colonist);
            c.Step(chains.Chains.Count == 0 && chains.CanDropFirst, "a hack through the hook starts no chain, though one could drop");
            c.Conclude();
        }
        else
        {
            var c = ctx.Begin(Terminal);
            var def = ThingDefOf.AncientTerminal;
            if (!Kit.Require(ctx, Terminal, (def != null, "Ideology's ancient terminal exists"))) yield break;
            float chance = settings.terminalChance;
            chains.Clear();
            Thing terminal = null, other = null;
            try
            {
                settings.terminalChance = 1f;
                terminal = GenSpawn.Spawn(ThingMaker.MakeThing(def), near + new IntVec3(4, 0, 0), map);
                other = GenSpawn.Spawn(ThingMaker.MakeThing(def), near + new IntVec3(4, 0, 2), map);
                int quests = Find.QuestManager.QuestsListForReading.Count(q => q.root == LostChainDefOf.MakersMark_LostChain);
                terminal.TryGetComp<CompHackable>().Hack(1000000f, colonist);
                var chain = chains.Chains.SingleOrDefault();
                c.Step(chain != null && chain.step == ChainStep.Found, "hacking the terminal started a chain, found at once");
                var held = colonist.inventory.innerContainer.OfType<LostFragment>().FirstOrDefault(f => f.TraditionDefName == chain?.traditionDefName);
                c.Step(held != null && held.Number == 1, "the hacker carries a first fragment");
                c.Step(Find.QuestManager.QuestsListForReading.Count(q => q.root == LostChainDefOf.MakersMark_LostChain) == quests + 1, "the quest started");
                other.TryGetComp<CompHackable>().Hack(1000000f, colonist);
                c.Step(chains.Chains.Count == 1, "a second terminal hacked within the cooldown gave nothing");
                chains.LastDropTick = -1;
                var third = GenSpawn.Spawn(ThingMaker.MakeThing(def), near + new IntVec3(4, 0, 4), map);
                third.TryGetComp<CompHackable>().Hack(1000000f, colonist);
                c.Step(chains.Chains.Count == 2 && chains.Chains.Select(x => x.traditionDefName).Distinct().Count() == 2, "after the cooldown another terminal drops another tradition's");
                settings.terminalChance = 0f;
                chains.LastDropTick = -1;
                c.Step(chains.Unstarted().Count > 0, "(setup) a tradition is left for the zero chance to hold back");
                var fourth = GenSpawn.Spawn(ThingMaker.MakeThing(def), near + new IntVec3(6, 0, 4), map);
                int before = chains.Chains.Count;
                fourth.TryGetComp<CompHackable>().Hack(1000000f, colonist);
                c.Step(chains.Chains.Count == before, "the terminal's chance is the XML one: at 0 nothing drops");
                c.Conclude();
            }
            finally
            {
                settings.terminalChance = chance;
            }
        }

        {
            var c = ctx.Begin(LootFlavours);
            var seen = new HashSet<LostFlavour>();
            for (int i = 0; i < 80; i++)
            {
                chains.Clear();
                var f = Drop(option);
                if (f == null) continue;
                seen.Add(f.TraditionDef.flavour);
                f.Destroy();
            }
            chains.Clear();
            c.Observe("seen", string.Join(", ", seen));
            c.Step(seen.Contains(LostFlavour.Ancient) && seen.All(x => x == LostFlavour.Ancient || x == LostFlavour.Runic), "loot only ever drops Ancient or Runic first fragments");
            c.Step(seen.Contains(LostFlavour.Runic) == (ModsConfig.IdeologyActive && lost.HasDrawnFlavour(LostFlavour.Runic)), "a Runic one drops exactly when the world drew Runic traditions (Ideology)");
            c.Conclude();
        }

        if (!coreOnly)
        {
            var c = ctx.Begin(RelicHunt);
            var hunt = DefDatabase<HistoryEventDef>.GetNamedSilentFail("RelicHuntSuccess");
            if (!Kit.Require(ctx, RelicHunt, (hunt != null && lost.HasDrawnFlavour(LostFlavour.Runic), "Ideology's relic hunt event exists and the world drew Runic traditions"))) yield break;
            var runicDefs = lost.Drawn.Select(t => t.Lost).Where(d => d != null && d.flavour == LostFlavour.Runic).ToList();
            chains.Clear();
            int quests = Find.QuestManager.QuestsListForReading.Count(q => q.root == LostChainDefOf.MakersMark_LostChain);
            Find.HistoryEventsManager.RecordEvent(new HistoryEvent(hunt));
            var chain = chains.Chains.SingleOrDefault();
            c.Step(chain != null && chain.TraditionDef.flavour == LostFlavour.Runic && chain.step == ChainStep.Found, "a successful hunt started one Runic chain, found at once");
            c.Step(Find.QuestManager.QuestsListForReading.Count(q => q.root == LostChainDefOf.MakersMark_LostChain) == quests + 1, "and its quest started");
            c.Step(LostFragments.Of(chain?.TraditionDef).Any(f => f.Number == 1 && LostChains.IsWithColony(f)), "the fragment is with the colony");
            int count = chains.Chains.Count;
            Find.HistoryEventsManager.RecordEvent(new HistoryEvent(hunt));
            c.Step(chains.Chains.Count == count, "a second hunt within the cooldown gives nothing");
            // Every Runic tradition started, the cooldown over: nothing to give, no error.
            chains.LastDropTick = -1;
            foreach (var d in runicDefs.Where(d => chains.Of(d) == null)) AddChain(chains, new LostChain { traditionDefName = d.defName, step = ChainStep.Found });
            count = chains.Chains.Count;
            Find.HistoryEventsManager.RecordEvent(new HistoryEvent(hunt));
            c.Step(chains.CooldownElapsed && chains.Chains.Count == count, "with no unstarted Runic tradition a hunt gives nothing");
            // Only an Ancient tradition unstarted: a hunt never gives it, and a terminal never gives a Runic one.
            chains.Clear();
            foreach (var d in lost.Drawn.Select(t => t.Lost).Where(d => d != null && d.flavour != LostFlavour.Ancient)) AddChain(chains, new LostChain { traditionDefName = d.defName, step = ChainStep.Found });
            count = chains.Chains.Count;
            Find.HistoryEventsManager.RecordEvent(new HistoryEvent(hunt));
            c.Step(chains.Chains.Count == count && !chains.CanDropFromRelicHunt, "a hunt never gives an Ancient tradition's fragment");
            chains.Clear();
            foreach (var d in lost.Drawn.Select(t => t.Lost).Where(d => d != null && d.flavour == LostFlavour.Ancient)) AddChain(chains, new LostChain { traditionDefName = d.defName, step = ChainStep.Found });
            c.Step(chains.CooldownElapsed && chains.Unstarted().Any(d => d.flavour == LostFlavour.Runic) && !chains.CanDropAtTerminal && !chains.TryDropAtTerminal(null, null), "with only Runic traditions unstarted a terminal drops nothing");
            chains.Clear();
            c.Conclude();
        }

        if (!coreOnly)
        {
            var c = ctx.Begin(Study);
            var studiableDef = DefDatabase<ThingDef>.AllDefsListForReading.FirstOrDefault(d => d.defName == "GoldenCube" && d.GetCompProperties<CompProperties_Studiable>() != null)
                ?? DefDatabase<ThingDef>.AllDefsListForReading.FirstOrDefault(d => d.category == ThingCategory.Building && d.GetCompProperties<CompProperties_Studiable>() != null);
            if (!Kit.Require(ctx, Study, (ModsConfig.AnomalyActive && studiableDef != null && lost.Drawn.Any(t => t.Lost?.flavour == LostFlavour.Void), "Anomaly's studiable thing exists and the world drew a Void tradition"))) yield break;
            float chance = settings.studyChancePerKnowledge;
            var difficulty = Find.Storyteller.difficulty;
            var playstyle = difficulty.AnomalyPlaystyleDef;
            var off = DefDatabase<AnomalyPlaystyleDef>.AllDefsListForReading.FirstOrDefault(d => !d.enableAnomalyContent);
            if (!Kit.Require(ctx, Study, (off != null, "a playstyle without Anomaly content exists"))) yield break;
            Thing studied = null;
            try
            {
                var comp = (studied = GenSpawn.Spawn(ThingMaker.MakeThing(studiableDef), near + new IntVec3(-4, 0, 3), map)).TryGetComp<CompStudiable>();
                c.Step(chance > 0f && chance <= 1f, "the chance per knowledge point is in XML");
                chains.Clear();
                settings.studyChancePerKnowledge = 1f;
                comp.Study(colonist, 0.87f, 0f);
                c.Step(chains.Chains.Count == 0, "a session that gives no knowledge never rolls");
                settings.studyChancePerKnowledge = 0f;
                comp.Study(colonist, 0.87f, 1f);
                c.Step(chains.Chains.Count == 0, "at a chance of 0 a session drops nothing");
                settings.studyChancePerKnowledge = 1f;
                int quests = Find.QuestManager.QuestsListForReading.Count(q => q.root == LostChainDefOf.MakersMark_LostChain);
                comp.Study(colonist, 0.87f, 1f);
                var chain = chains.Chains.SingleOrDefault();
                c.Step(chain != null && chain.TraditionDef?.flavour == LostFlavour.Void && chain.step == ChainStep.Found, "with the chance at 1 a session drops a Void first fragment, found at once");
                c.Step(Find.QuestManager.QuestsListForReading.Count(q => q.root == LostChainDefOf.MakersMark_LostChain) == quests + 1, "its quest started");
                var lying = LostFragments.All().FirstOrDefault(f => f.TraditionDefName == chain?.traditionDefName && f.Number == 1);
                c.Step(lying != null && lying.Spawned && lying.Position.DistanceTo(colonist.Position) < 6f, "the fragment lies next to the studier");
                comp.Study(colonist, 0.87f, 1f);
                c.Step(chains.Chains.Count == 1, "a second session inside the shared cooldown drops nothing");
                chains.Clear();
                chains.LastDropTick = Find.TickManager.TicksGame;
                comp.Study(colonist, 0.87f, 1f);
                c.Step(chains.Chains.Count == 0, "the cooldown a loot drop started holds study back too");
                chains.LastDropTick = -1;
                difficulty.AnomalyPlaystyleDef = off;
                comp.Study(colonist, 0.87f, 1f);
                difficulty.AnomalyPlaystyleDef = playstyle;
                c.Step(chains.Chains.Count == 0, "under the playstyle with no Anomaly content study drops nothing");
                foreach (var v in chains.UnstartedVoid()) AddChain(chains, new LostChain { traditionDefName = v.defName, step = ChainStep.AllFound });
                int started = chains.Chains.Count;
                comp.Study(colonist, 0.87f, 1f);
                c.Step(chains.UnstartedVoid().Count == 0 && chains.Chains.Count == started && chains.Chains.All(x => x.TraditionDef?.flavour == LostFlavour.Void), "with every Void tradition started study drops nothing, and never an Ancient, Runic or Archotech fragment");
                c.Conclude();
            }
            finally
            {
                settings.studyChancePerKnowledge = chance;
                difficulty.AnomalyPlaystyleDef = playstyle;
                studied?.Destroy();
                chains.Clear();
            }
        }

        {
            var c = ctx.Begin(Device);
            if (!Kit.Require(ctx, Device, (lost.HasDrawnFlavour(LostFlavour.Archotech), "the world drew its Archotech tradition"))) yield break;
            var devices = LostChains.Settings.archotechDevices;
            c.Step(devices.Any(d => d.defName == "PsychicDronerShipPart") && devices.Any(d => d.defName == "DefoliatorShipPart"), "the device list in XML names both crashed ship parts");
            c.Step(devices.Any(d => d.defName == "PsychicDroner") == ModsConfig.RoyaltyActive, "the condition causers are listed exactly when Royalty is active");
            c.Step(devices.Any(d => d.defName == "Defoliator") == ModsConfig.RoyaltyActive && devices.Any(d => d.defName == "Turret_AutoMortar") == ModsConfig.RoyaltyActive, "the defoliator and the auto-mortar are listed exactly when Royalty is active");
            var cell = near + new IntVec3(0, 0, 3);
            var shipPart = DefDatabase<ThingDef>.GetNamed("PsychicDronerShipPart");
            chains.Clear();
            // Deconstructing is not a kill.
            var part = GenSpawn.Spawn(ThingMaker.MakeThing(shipPart), cell, map);
            part.Destroy(DestroyMode.Deconstruct);
            c.Step(chains.Chains.Count == 0 && LostFragments.All().All(f => f.TraditionDef?.flavour != LostFlavour.Archotech), "deconstructing a ship part drops nothing");
            // Inside the cooldown.
            chains.LastDropTick = Find.TickManager.TicksGame;
            part = GenSpawn.Spawn(ThingMaker.MakeThing(shipPart), cell, map);
            part.Destroy(DestroyMode.KillFinalize);
            c.Step(chains.Chains.Count == 0, "a kill inside the shared cooldown drops nothing");
            // A kill.
            chains.Clear();
            int quests = Find.QuestManager.QuestsListForReading.Count(q => q.root == LostChainDefOf.MakersMark_LostChain);
            part = GenSpawn.Spawn(ThingMaker.MakeThing(shipPart), cell, map);
            part.Destroy(DestroyMode.KillFinalize);
            var chain = chains.Chains.SingleOrDefault();
            c.Step(chain != null && chain.TraditionDef?.flavour == LostFlavour.Archotech && chain.step == ChainStep.Placed, "killing a ship part started one Archotech chain, placed");
            var lying = LostFragments.All().FirstOrDefault(f => f.TraditionDefName == chain?.traditionDefName && f.Number == 1);
            c.Step(lying != null && lying.Spawned && lying.Position.DistanceTo(cell) < 8f, "the fragment lies by the ship part's leavings");
            chains.Poll();
            c.Step(chains.Of(chain?.TraditionDef)?.step == ChainStep.Found && Find.QuestManager.QuestsListForReading.Count(q => q.root == LostChainDefOf.MakersMark_LostChain) == quests + 1, "the colony having it sends the letter and starts its quest");
            // A started chain.
            chains.LastDropTick = -1;
            part = GenSpawn.Spawn(ThingMaker.MakeThing(shipPart), cell, map);
            int count = chains.Chains.Count;
            part.Destroy(DestroyMode.KillFinalize);
            c.Step(chains.Chains.Count == count && !chains.CanDropFromDevice, "with the Archotech chain started a kill drops nothing");
            chains.Clear();
            if (ModsConfig.RoyaltyActive)
            {
                var causer = GenSpawn.Spawn(ThingMaker.MakeThing(DefDatabase<ThingDef>.GetNamed("PsychicDroner")), cell, map);
                causer.Destroy(DestroyMode.KillFinalize);
                c.Step(chains.Chains.Count == 1 && chains.Chains[0].TraditionDef?.flavour == LostFlavour.Archotech, "killing a condition causer drops it too");
                foreach (var defName in new[] { "Defoliator", "Turret_AutoMortar" })
                {
                    foreach (var f in LostFragments.All().ToList()) if (f.Spawned) f.Destroy();
                    chains.Clear();
                    var device = GenSpawn.Spawn(ThingMaker.MakeThing(DefDatabase<ThingDef>.GetNamed(defName)), cell, map);
                    device.Destroy(DestroyMode.KillFinalize);
                    c.Step(chains.Chains.Count == 1 && chains.Chains[0].TraditionDef?.flavour == LostFlavour.Archotech, "killing a " + defName + " drops an Archotech first fragment");
                }
            }
            foreach (var f in LostFragments.All().ToList()) if (f.Spawned) f.Destroy();
            chains.Clear();
            c.Conclude();
        }

        {
            var c = ctx.Begin(SettingOff);
            var modSettings = MakersMarkSettingsMod.Settings;
            bool wasOn = modSettings.lostTraditionsEnabled;
            Thing studied = null;
            float studyChance = settings.studyChancePerKnowledge, terminalChance = settings.terminalChance;
            try
            {
                chains.Clear();
                modSettings.lostTraditionsEnabled = false;
                c.Step(!option.thingSetMaker.CanGenerate(default) && Drop(option) == null && !chains.CanDropFirst, "with the setting off, ancient danger loot makes no first fragment");
                if (!coreOnly && ThingDefOf.AncientTerminal != null)
                {
                    settings.terminalChance = 1f;
                    var terminal = GenSpawn.Spawn(ThingMaker.MakeThing(ThingDefOf.AncientTerminal), near + new IntVec3(6, 0, 0), map);
                    terminal.TryGetComp<CompHackable>().Hack(1000000f, colonist);
                    c.Step(chains.Chains.Count == 0, "a hacked ancient terminal gives none");
                    var hunt = DefDatabase<HistoryEventDef>.GetNamedSilentFail("RelicHuntSuccess");
                    if (hunt != null) Find.HistoryEventsManager.RecordEvent(new HistoryEvent(hunt));
                    c.Step(chains.Chains.Count == 0 && !chains.CanDropFromRelicHunt, "a successful relic hunt gives none");
                }
                var studiableDef = DefDatabase<ThingDef>.AllDefsListForReading.FirstOrDefault(d => d.defName == "GoldenCube" && d.GetCompProperties<CompProperties_Studiable>() != null);
                if (ModsConfig.AnomalyActive && studiableDef != null)
                {
                    settings.studyChancePerKnowledge = 1f;
                    var comp = (studied = GenSpawn.Spawn(ThingMaker.MakeThing(studiableDef), near + new IntVec3(-4, 0, 3), map)).TryGetComp<CompStudiable>();
                    comp.Study(colonist, 0.87f, 1f);
                    c.Step(chains.Chains.Count == 0 && !chains.CanDropFromStudy, "studying an anomaly turns up none");
                }
                if (lost.HasDrawnFlavour(LostFlavour.Archotech))
                {
                    GenSpawn.Spawn(ThingMaker.MakeThing(DefDatabase<ThingDef>.GetNamed("PsychicDronerShipPart")), near + new IntVec3(0, 0, 3), map).Destroy(DestroyMode.KillFinalize);
                    c.Step(chains.Chains.Count == 0 && LostFragments.All().All(f => f.TraditionDef?.flavour != LostFlavour.Archotech), "destroying an archotech device drops none");
                }
                // A placed first fragment from before the switch is a chain already begun: the colony getting it still starts its quest.
                var placedDef = chains.Unstarted().FirstOrDefault(d => d.flavour == LostFlavour.Ancient);
                if (placedDef != null)
                {
                    var placed = LostFragments.Make(placedDef, 1);
                    GenSpawn.Spawn(placed, near + new IntVec3(2, 0, -2), map);
                    AddChain(chains, new LostChain { traditionDefName = placedDef.defName, step = ChainStep.Placed, firstFragment = placed });
                    chains.Poll();
                    var placedChain = chains.Of(placedDef);
                    c.Step(placedChain?.step == ChainStep.Found && placedChain.Quest != null, "a fragment placed before the switch is still found and its quest starts");
                    placed.Destroy();
                }
                chains.Clear();
                modSettings.lostTraditionsEnabled = true;
                var again = Drop(option);
                c.Step(again != null && chains.Chains.Count == 1, "turned back on, loot drops a first fragment again");
                c.Step(Drop(option) == null, "and only one, as the cooldown still spaces drops");
                again?.Destroy();
                c.Conclude();
            }
            finally
            {
                modSettings.lostTraditionsEnabled = wasOn;
                settings.studyChancePerKnowledge = studyChance;
                settings.terminalChance = terminalChance;
                studied?.Destroy();
                foreach (var f in LostFragments.All().ToList()) if (f.Spawned) f.Destroy();
                chains.Clear();
            }
        }

        // The sites' guards. The Ancient chain's site (the quest of the Found case) is guarded by a vanilla item stash threat; a Void
        // chain's, started the same way, by Maker's Mark's entity guard in its place.
        {
            var ancientSite = foundSite;
            bool vanillaThreat = ancientSite != null && ancientSite.parts.Any(p => p.def.tags.Contains("ItemStashQuestThreat"));
            bool entityPart = ancientSite != null && ancientSite.parts.Any(p => p.def.defName == "MakersMark_VoidGuard");
            if (coreOnly)
            {
                var c = ctx.Begin(NoAnomaly);
                c.Step(DefDatabase<SitePartDef>.GetNamedSilentFail("MakersMark_VoidGuard") == null, "the entity guard part is not loaded");
                c.Step(!LostFlavours.Active(LostFlavour.Void), "the Void flavour is not active");
                c.Observe("ancient site parts", ancientSite == null ? "none" : string.Join(", ", ancientSite.parts.Select(p => p.def.defName)));
                c.Step(vanillaThreat && !entityPart, "an Ancient chain's site has a vanilla item stash threat and no entity guard");
                c.Conclude();
            }
            else
            {
                var c = ctx.Begin(VoidGuard);
                var voidDef = DefDatabase<LostTraditionDef>.AllDefsListForReading.FirstOrDefault(d => d.flavour == LostFlavour.Void);
                if (!Kit.Require(ctx, VoidGuard, (voidDef != null && DefDatabase<SitePartDef>.GetNamedSilentFail("MakersMark_VoidGuard") != null, "with Anomaly a Void def and the entity guard part are loaded"))) yield break;
                c.Observe("ancient site parts", ancientSite == null ? "none" : string.Join(", ", ancientSite.parts.Select(p => p.def.defName)));
                c.Step(vanillaThreat && !entityPart, "an Ancient chain's site has a vanilla item stash threat and no entity guard");
                chains.Clear();
                var first = LostFragments.Make(voidDef, 1);
                GenSpawn.Spawn(first, near, map);
                AddChain(chains, new LostChain { traditionDefName = voidDef.defName, step = ChainStep.Placed, firstFragment = first });
                chains.Poll();
                var voidChain = chains.Of(voidDef);
                c.Step(voidChain?.step == ChainStep.Found && voidChain.Quest != null, "the Void chain's quest started");
                var site = LostSite(voidDef);
                if (!Kit.Require(ctx, VoidGuard, (site != null, "the Void quest's site is on the world map"))) yield break;
                var guardPart = site.parts.FirstOrDefault(p => p.def.defName == "MakersMark_VoidGuard");
                c.Observe("void site parts", string.Join(", ", site.parts.Select(p => p.def.defName)));
                c.Step(guardPart != null, "the site is guarded by the entity guard part");
                c.Step(!site.parts.Any(p => p.def.tags.Contains("ItemStashQuestThreat")), "and has no vanilla item stash threat");
                var stash = site.parts.FirstOrDefault(p => p.def.defName == "MakersMark_LostFragmentStash_Void");
                c.Step(stash?.things != null && stash.things.OfType<LostFragment>().Any(f => f.Number == 2 && f.TraditionDefName == voidDef.defName), "the sealed vault holds fragment 2 of the tradition");
                c.Step(stash?.def.label == "sealed vault" && !site.parts.Any(p => p.def.defName == "MakersMark_LostFragmentStash"), "and is the Void site, not the ancient archive");
                var voidQuest = voidChain.Quest;
                c.Observe("void quest", voidQuest?.name + " | " + voidQuest?.description.ToString());
                c.Step(voidQuest != null && voidQuest.name.StartsWith("The whispers of", System.StringComparison.OrdinalIgnoreCase)
                    && voidQuest.description.ToString().Contains("shard") && !voidQuest.description.ToString().Contains("ancient archive"), "the quest is named and told in whispers");
                var shard = stash?.things.OfType<LostFragment>().FirstOrDefault();
                c.Observe("fragment", shard?.LabelCap + " | " + shard?.DescriptionDetailed);
                c.Step(shard != null && shard.LabelCap.ToString().Contains("shard 2") && shard.DescriptionDetailed.Contains("whispers"), "the fragment is a numbered shard with its own description");
                c.Step(voidQuest != null && voidQuest.PartsListForReading.OfType<QuestPart_LostFragmentWatch>().Any(w => w.DescriptionPart != null && w.DescriptionPart.Contains("sealed vault")), "the quest's line speaks of the sealed vault");
                c.Step(LostWording.Key("MakersMark_FragmentFoundText", voidDef) == "MakersMark_FragmentFoundText_Void" && LostWording.Key("MakersMark_HolderRevealedText", voidDef) == "MakersMark_HolderRevealedText_Void"
                    && LostWording.Key("MakersMark_LostTraditionLearned", voidDef) == "MakersMark_LostTraditionLearned_Void" && LostWording.Own("StudyFragmentsReport", voidDef) == "listening to whispering shards.", "the letters, holder, learned message and study report are the Void ones");
                var kind = guardPart == null ? null : SitePartWorker_VoidGuard.KindFor(guardPart.parms);
                c.Step(kind != null && SitePartWorker_VoidGuard.KindNames.Contains(kind.defName), "its guard kind is one of the listed groups: " + kind?.defName);
                c.Step(guardPart != null && kind != null && guardPart.parms.threatPoints >= Faction.OfEntities.def.MinPointsToGeneratePawnGroup(kind), "its threat points can buy the group");
                var siteMap = GetOrGenerateMapUtility.GetOrGenerateMap(site.Tile, new IntVec3(50, 1, 50), null);
                c.Step(siteMap != null, "the site's map generated");
                if (siteMap != null)
                {
                    var allowed = Faction.OfEntities.def.pawnGroupMakers.Where(m => m.kindDef == kind).SelectMany(m => m.options).Select(o => o.kind).ToList();
                    var entities = siteMap.mapPawns.AllPawnsSpawned.Where(p => p.Faction == Faction.OfEntities).ToList();
                    c.Observe("entities", string.Join(", ", entities.Select(p => p.kindDef.defName)));
                    c.Step(entities.Count > 0, "the map has entity guards");
                    c.Step(entities.All(p => p.HostileTo(Faction.OfPlayer)), "all hostile to the colony");
                    c.Step(entities.All(p => allowed.Contains(p.kindDef)), "all of the chosen group's kinds");
                    c.Step(entities.All(p => p.GetLord() != null), "and led, so they act");
                    c.Step(LostFragments.Of(voidDef).Any(f => f.Number == 2 && f.MapHeld == siteMap), "fragment 2 lies on the map");
                    foreach (var pawn in entities) pawn.Destroy();
                    var onMap = LostFragments.Of(voidDef).FirstOrDefault(f => f.MapHeld == siteMap);
                    onMap?.DeSpawn();
                    onMap?.Destroy();
                    Current.Game.DeinitAndRemoveMap(siteMap, false);
                }
                // Leave nothing of the Void chain for the reload case's fixed setup.
                voidChain.Quest?.End(QuestEndOutcome.Unknown, false);
                Find.WorldObjects.Remove(site);
                first.Destroy();
                chains.Clear();
                c.Conclude();
            }
        }

        // An Archotech chain: mechanoids guard its site and the last-but-one fragment's site holds a persona core.
        {
            var c = ctx.Begin(ArchotechGuard);
            var archDef = DefDatabase<LostTraditionDef>.AllDefsListForReading.FirstOrDefault(d => d.flavour == LostFlavour.Archotech);
            if (!Kit.Require(ctx, ArchotechGuard, (archDef != null && archDef.fragments == 3, "an Archotech def exists, set to three fragments"))) yield break;
            var chainSettings = LostChains.Settings;
            float mechChance = chainSettings.mechClusterGuardChance;
            chainSettings.mechClusterGuardChance = 0f;
            Site site = null, later = null;
            LostFragment first = null;
            try
            {
                c.Step(archDef.Rules.GuardTag == LostFlavourRules.ArchotechGuardTag, "the flavour names its own guard tag");
                var tagged = SiteMakerHelper.SitePartDefsWithTag(LostFlavourRules.ArchotechGuardTag).Select(p => p.defName).ToList();
                c.Observe("tagged parts", string.Join(", ", tagged));
                c.Step(tagged.Contains("SleepingMechanoids"), "sleeping mechanoids carry the guard tag");
                c.Step(tagged.Contains("MechCluster") == ModsConfig.RoyaltyActive, "the mech cluster carries it with Royalty and only then");
                c.Step(LostChains.SiteSupply(archDef, 2) is { } core && core.def.defName == "AIPersonaCore" && core.stackCount == 1, "fragment 2 of three holds one persona core");
                c.Step(LostChains.SiteSupply(archDef, 1) == null && LostChains.SiteSupply(archDef, 3) == null, "no other fragment's site does");
                c.Step(LostChains.SiteSupply(lost.Drawn.Select(t => t.Lost).First(d => d.flavour == LostFlavour.Ancient), 2) == null, "an Ancient chain's site holds none");
                chains.Clear();
                first = LostFragments.Make(archDef, 1);
                GenSpawn.Spawn(first, near, map);
                AddChain(chains, new LostChain { traditionDefName = archDef.defName, step = ChainStep.Placed, firstFragment = first });
                chains.Poll();
                site = LostSite(archDef);
                if (!Kit.Require(ctx, ArchotechGuard, (site != null, "the Archotech quest's site is on the world map"))) yield break;
                c.Observe("site parts", string.Join(", ", site.parts.Select(p => p.def.defName)));
                var stash = site.parts.FirstOrDefault(p => p.def.defName == "MakersMark_LostFragmentStash_Archotech");
                c.Step(stash != null && stash.def.label == "fallen machine" && LostWording.StashPart(LostFlavour.Archotech) == stash.def, "the site is the fallen machine part, not the ancient archive");
                if (stash == null) yield break;
                c.Observe("stash", string.Join(", ", stash.things.Select(t => t.LabelCap + " x" + t.stackCount)));
                c.Step(stash.things.OfType<LostFragment>().Any(f => f.Number == 2), "the stash holds fragment 2");
                c.Step(stash.things.Count(t => t.def.defName == "AIPersonaCore") == 1, "and exactly one persona core");
                var threats = site.parts.Where(p => p.def.tags.Contains("ItemStashQuestThreat")).Select(p => p.def.defName).ToList();
                c.Step(threats.Count == 1 && threats[0] == "SleepingMechanoids", "with the chance at 0 the only guard is sleeping mechanoids, and no other stash threat: " + string.Join(", ", threats));
                // The later sites are guarded too, and the last-but-one's holds the core: a four-fragment chain, fragment 2 found.
                archDef.fragments = 4;
                var chain = chains.Of(archDef);
                chain.waiting = null;
                chain.place = null;
                chains.NoteFound(archDef, 2);
                later = Find.WorldObjects.Sites.FirstOrDefault(x => x != site && x.parts.Any(p => p.things != null && p.things.OfType<LostFragment>().Any(f => f.Number == 3 && f.TraditionDefName == archDef.defName)));
                c.Step(later != null, "fragment 3 lies in a new site");
                if (later != null)
                {
                    c.Observe("later site parts", string.Join(", ", later.parts.Select(p => p.def.defName)));
                    var laterStash = later.parts.First(p => p.def.defName.StartsWith("MakersMark_LostFragmentStash"));
                    c.Step(laterStash.def.defName == "MakersMark_LostFragmentStash_Archotech", "it is a fallen machine site");
                    c.Step(laterStash.things.Count(t => t.def.defName == "AIPersonaCore") == 1, "holding one persona core next to fragment 3");
                    var laterGuards = later.parts.Where(p => p.def.tags.Contains(LostFlavourRules.ArchotechGuardTag)).Select(p => p.def.defName).ToList();
                    c.Step(laterGuards.Count == 1 && laterGuards[0] == "SleepingMechanoids", "guarded by sleeping mechanoids (cluster chance at 0): " + string.Join(", ", laterGuards));
                    c.Step(!later.parts.Any(p => p.def.tags.Contains("ItemStashQuestThreat") && !p.def.tags.Contains(LostFlavourRules.ArchotechGuardTag)), "and by no other stash threat");
                }
                // The quest's own condition decides: with violent quests off no later site is guarded either, but the core stays.
                var difficulty = Find.Storyteller.difficulty;
                bool violent = difficulty.allowViolentQuests;
                try
                {
                    difficulty.allowViolentQuests = false;
                    c.Step(LostLaterGuards.For(archDef, 3, site.Tile) == null, "with violent quests off a later Archotech site gets no guard");
                    c.Step(LostChains.SiteSupply(archDef, 3) != null, "and the last-but-one site still gets its persona core");
                    difficulty.allowViolentQuests = true;
                    c.Step(LostLaterGuards.For(archDef, 3, site.Tile) != null, "with violent quests on it does");
                }
                finally { difficulty.allowViolentQuests = violent; }
                var ancientDef = lost.Drawn.Select(t => t.Lost).First(d => d.flavour == LostFlavour.Ancient);
                c.Step(LostLaterGuards.For(ancientDef, 2, later?.Tile ?? site.Tile) == null && LostLaterGuards.For(archDef, 4, site.Tile) == null, "an Ancient later site and an Archotech last fragment get no guard from it");
            }
            finally
            {
                archDef.fragments = 3;
                if (later != null) { later.parts.SelectMany(p => p.things ?? new ThingOwner<Thing>()).OfType<LostFragment>().ToList().ForEach(f => f.Destroy()); Find.WorldObjects.Remove(later); }
                chainSettings.mechClusterGuardChance = mechChance;
                if (site != null)
                {
                    chains.Of(archDef)?.Quest?.End(QuestEndOutcome.Unknown, false);
                    Find.WorldObjects.Remove(site);
                }
                first?.Destroy();
                chains.Clear();
            }
            c.Conclude();
        }

        // The reload case: one chain found (its quest and site already exist), one placed in a sealed casket, and a running cooldown.
        {
            chains.Clear();
            var foundDefName = ctx.Recall("found");
            var def = DefDatabase<LostTraditionDef>.GetNamed(foundDefName);
            chains.LastDropTick = -1;
            // A chain for the found tradition, as the quest left it, with the quest of the earlier case.
            var found = new LostChain { traditionDefName = def.defName, step = ChainStep.Found, questId = quest?.id ?? -1 };
            AddChain(chains, found);
            var other = lost.Drawn.Select(t => t.Lost).First(d => d != def);
            var sealedFragment = LostFragments.Make(other, 1);
            var casket = (Building_Casket)ThingMaker.MakeThing(ThingDefOf.AncientCryptosleepCasket);
            GenSpawn.Spawn(casket, near + new IntVec3(-4, 0, 0), map);
            if (!casket.TryAcceptThing(sealedFragment)) Kit.Require(ctx, Reload, (false, "the casket takes the fragment"));
            AddChain(chains, new LostChain { traditionDefName = other.defName, step = ChainStep.Placed, firstFragment = sealedFragment });
            chains.LastDropTick = Find.TickManager.TicksGame;
            ctx.Remember("placed", other.defName);
            ctx.Remember("lastDrop", chains.LastDropTick.ToString());
        }
        yield return Wait.Reload();
    }

    // Adds a chain the way a drop does, for the reload case's fixed setup.
    private static void AddChain(LostChains chains, LostChain chain) =>
        ((List<LostChain>)AccessTools.Field(typeof(LostChains), "chains").GetValue(chains)).Add(chain);
}
