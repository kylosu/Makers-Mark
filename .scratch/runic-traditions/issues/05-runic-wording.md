# 05: Runic wording

**Status:** done

**Blocked by:** 01

**Recommended model:** sonnet

**Spec:** [Runic lost traditions spec](https://github.com/KyleMHB/mod-ideas/blob/main/specs/makers-mark-runic-traditions.md) (idea [#26](https://github.com/KyleMHB/mod-ideas/issues/26)). Where the spec lists an open question with a recommendation, build the recommendation.

**What to build:** A Runic tradition's chain reads as the old ways, not the time before the collapse. Its first-fragment letter, quest name and description, site and holder text, fragment items and study messages speak of carved stones, sagas and the old peoples, where the Ancient versions speak of data cores and the collapse. Ancient wording doesn't change. Pick the wording by the tradition's flavour, keeping every line translatable.

Chinese and Russian translations are a later pass, as they were for the Ancient flavour. Add the English keys only.

## Acceptance criteria

- [x] A Runic chain shows Runic wording at each step, from the first letter to the end of the study.
- [x] An Ancient chain's wording is unchanged.
- [x] Every new line is a translation key, with no hard-coded English.

## Comments

Built (C# wording, Keyed lines, Runic site def, quest rules) with a case in makersmark-lostchain; not yet run in game, so no criterion is ticked and the status stays open.

Verified in game on batch verify-batch-2 (seed 1; makersmark-losttraditions, lostchain, lostchain-core, startup, relicparts, losttraditioneffects all pass).
