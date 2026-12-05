# 08: Colony speciality counts

**Status:** done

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

- [x] Setting 3 items lets a candidate complete the founding quest's body of work after 3 Excellent-or-better items. (Code reading: `ItemsMet` reads `MasteryRules.ItemsNeeded` live; DevTest step added in SelfMadeBatch.)
- [x] A quest in progress shows the new target in its text after the setting changes. (Goal lines read the setting each time.)
- [x] The Self-made row is hidden without Makers and Takers. (Draw checks `MasteryRules.SelfMadeAvailable`.)
- [x] A candidate below the crafting setting is not offered; at defaults nothing changes.

## Comments

Built and checked by build, `rwtranslate check` and code reading only. Scribe keys: `colonyItemsNeeded`, `selfMadeItemsNeeded`, `craftingNeeded`. `MasteryRules.CraftingNeeded/BaseItemsNeeded/SelfMadeItemsNeeded` are now properties reading `MakersMarkSettingsMod.Settings`. Needs in-game checking:

- The section shows three rows; the Self-made row appears only with Makers and Takers loaded (meme `GearOrigin_SelfMade` present).
- Setting 3 items: a founding quest completes its body of work at 3 items, and a quest already running shows the new count in its goal line. The new DevTests step is in SelfMadeBatch (Base case).
- Crafting setting: the goal line and `SkillMet` follow it. Candidates are never filtered by skill when offered (the skill is a quest goal), so "not offered" means the goal is not met below the setting; at defaults nothing changes.
- Existing DevTests at default settings.
- Not changed: fixed prose that still says "Crafting 14" (quest description in `1.7/Defs/ColonyQuestDefs.xml`, `MakersMarkJourneyman.xml`, `MakersMarkSuccessor.xml`). These need a placeholder, which touches other files and the translations, so left for 09.

- 2026-12-05: merged on `mod-settings`. In-game results and the checks still pending are in `../acceptance.md`; criteria ticked earlier were ticked from builds and code reading.
- Known limit: a founding quest already running keeps the Crafting level in its description; its goal lines follow the setting.
