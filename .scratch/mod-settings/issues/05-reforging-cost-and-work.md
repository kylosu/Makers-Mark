# 05: Reforging cost and work settings

**Status:** done

**Blocked by:** 01

**Recommended model:** sonnet

**Spec:** [Mod settings spec](https://github.com/KyleMHB/mod-ideas/blob/main/specs/makers-mark-settings.md) (idea [#26](https://github.com/KyleMHB/mod-ideas/issues/26)).

**What to build:** A Reforging section with two settings.

- **Material cost (% of item value)**, default 25, range 0–200. `Reforging.Cost` reads it in place of `MaterialShare`. At 0 the material line is dropped and no materials are hauled; the minimum of 1 in `Cost` applies only above 0.
- **Work time (%)**, default 100, range 10–1000. `Reforging.WorkFor` multiplies its clamped result by it.
- Orders already placed keep the cost they were placed with. If an order recomputes cost on completion today, store it when the order is placed.

**Settings plumbing (from 01):** add fields, `ExposeData` lines (camelCase key, `forceSave: true`), load-time clamps and the draw method in this ticket's section file under `Source/Settings/`, and English keys in that section of `MakersMarkSettings.xml`. Auto Mod Config can change a value without the window opening, so read settings when the value is used or apply them at startup, never only when the window closes. Do not run DevTests in game from a worktree; write cases and build.

## Acceptance criteria

- [ ] The reforge window's cost and work match the settings at 0%, 25% and 200% material and at 50% and 300% work.
- [x] At 0% material cost, a reforge completes without materials and the job does not try to fetch any.
- [x] Changing the settings does not change an order already placed.
- [x] At defaults, cost and work are unchanged.

## Comments

Built (game and DevTests) and `rwtranslate check` only; the ticked criteria come from code reading; the first stays open because no window was seen. Order cost is stored on `ReforgeOrder` (`makersMarkMaterialPercent`, `makersMarkWorkPercent`; old orders read as 25 and 100). Needs in-game checking:

- The Reforge window's cost and work at 0/25/200% material and 50/300% work (the material line is hidden at 0).
- A reforge at 0% completes with no materials on the map and the master fetches none (only seal).
- Place an order, change the settings, save and load: the order keeps its old cost and work.
- The new DevTests step in `refused-without-seal-master-or-on-unique-and-above-tech`.
- Settings page rows and the Auto Mod Config keys `reforgeMaterialPercent` and `reforgeWorkPercent`.

- 2026-12-05: merged on `mod-settings`. In-game results and the checks still pending are in `../acceptance.md`; criteria ticked earlier were ticked from builds and code reading.
