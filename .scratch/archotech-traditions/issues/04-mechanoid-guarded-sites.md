# 04: Mechanoids guard an Archotech chain's sites, and the last holds a persona core

**Status:** done

**Blocked by:** 01, void-traditions 04 (picking the site guard by flavour)

**Recommended model:** sonnet

**Spec:** [Archotech lost traditions spec](https://github.com/KyleMHB/mod-ideas/blob/main/specs/makers-mark-archotech-traditions.md) (idea [#26](https://github.com/KyleMHB/mod-ideas/issues/26)). Where the spec lists an open question with a recommendation, build the recommendation.

**What to build:** An Archotech chain's guarded sites are guarded by mechanoids, and the last of them holds a persona core.

- **The guard.** The lost chain quest picks site parts by the `ItemStashQuestThreat` tag (`LostChainDefs.xml`), and Void 04 makes that pick depend on the flavour. In the same place, an Archotech site uses Core's `SleepingMechanoids` site part. With Royalty, it sometimes uses the `MechCluster` site part instead, at a chance set in XML.
- **When a site is guarded.** The quest already sets `siteThreatChance` to 1 or 0 on a condition. Keep that condition as it is and swap only what guards the site; don't make every Archotech site guarded.
- **The persona core.** The guarded site holding the last-but-one fragment (fragment 3 of 4 by default) also holds one persona core next to its fragment. Earlier sites don't.
- The sites' fragments and relic-part chance are otherwise unchanged. Ancient, Runic and Void sites keep their guards.

## Acceptance criteria

- [x] An Archotech chain's guarded site spawns sleeping mechanoids, or with Royalty sometimes a mech cluster, and no item stash threat.
- [x] Without Royalty, only sleeping mechanoids are used and nothing errors.
- [x] The site holding the last-but-one fragment also holds exactly one persona core; earlier sites hold none.
- [x] Sites of other flavours are unchanged.

## Comments

Verified in game on verify-batch-4 (seed 1): `makersmark-lostchain` and `makersmark-lostchain-core` pass (the guard case checks sleeping mechanoids, no stash threat, one persona core on the last-but-one site, other flavours unchanged). Not exercised: a Royalty mech cluster actually being picked (the chance is in XML). Fixed on the way: the `MechCluster` tag patch failed at startup without Royalty; it now tests for the def, not the mod id.

Review fix: later sites made by `MoveToNewSite` were always guarded. `LostLaterGuards.For` now returns no guard when violent quests are off, the same condition the quest's `siteThreatChance` uses; the persona core on the last-but-one site does not depend on the guard. Covered by a new step in the `makersmark-lostchain` Archotech guard case.
