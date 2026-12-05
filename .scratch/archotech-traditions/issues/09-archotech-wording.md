# 09: Archotech wording

**Status:** done

**Blocked by:** 01, runic-traditions 05 (picking wording by flavour)

**Recommended model:** sonnet

**Spec:** [Archotech lost traditions spec](https://github.com/KyleMHB/mod-ideas/blob/main/specs/makers-mark-archotech-traditions.md) (idea [#26](https://github.com/KyleMHB/mod-ideas/issues/26)). Where the spec lists an open question with a recommendation, build the recommendation.

**What to build:** An Archotech tradition's chain reads as machine minds, not the collapse. Its first-fragment letter, quest name and description, site and holder text, fragment items and study messages speak of archotech signals, machine minds and things that fell from orbit, where the Ancient versions speak of data cores and the collapse. Use the flavour-based wording selection Runic 05 adds; the other flavours' wording doesn't change. Keep every line translatable.

## Acceptance criteria

- [x] An Archotech chain's letter, quest, sites, holder, fragments and study messages use the Archotech wording.
- [x] Ancient, Runic and Void wording is unchanged.
- [x] Every new line is a translation key, with no hard-coded English.

## Comments

Verified in game on verify-batch-4 (seed 1): `makersmark-lostchain` passes the Archotech wording case, which now also expects the "fallen machine" site part from 04. Quest rules used `p=2`, a random weight in RimWorld grammar, so flavour wording won only some of the time; they now use `priority=2`.
