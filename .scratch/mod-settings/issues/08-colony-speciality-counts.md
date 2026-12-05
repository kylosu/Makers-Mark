# 08: Colony speciality counts

**Status:** ready-for-agent

**Blocked by:** 01

**Recommended model:** sonnet

**Spec:** [Mod settings spec](https://github.com/KyleMHB/mod-ideas/blob/main/specs/makers-mark-settings.md) (idea [#26](https://github.com/KyleMHB/mod-ideas/issues/26)).

**What to build:** A Colony speciality section with three settings, read live by `MasteryRules` so quests in progress use the new target at once.

- **Items a candidate must craft**, default 12, range 1–100, in place of `BaseItemsNeeded`.
- **Items a Self-made candidate must craft**, default 8, range 1–100, in place of `SelfMadeItemsNeeded`. Shown only when Makers and Takers is loaded.
- **Crafting skill a candidate needs**, default 14, range 0–20, in place of `CraftingNeeded`.

These apply to the founding, journeyman and change quests alike, since all read `MasteryRules`.

**Settings plumbing (from 01):** add fields, `ExposeData` lines (camelCase key, `forceSave: true`), load-time clamps and the draw method in this ticket's section file under `Source/Settings/`, and English keys in that section of `MakersMarkSettings.xml`. Auto Mod Config can change a value without the window opening, so read settings when the value is used or apply them at startup, never only when the window closes. Do not run DevTests in game from a worktree; write cases and build.

## Acceptance criteria

- [ ] Setting 3 items lets a candidate complete the founding quest's body of work after 3 Excellent-or-better items.
- [ ] A quest in progress shows the new target in its text after the setting changes.
- [ ] The Self-made row is hidden without Makers and Takers.
- [ ] A candidate below the crafting setting is not offered; at defaults nothing changes.
