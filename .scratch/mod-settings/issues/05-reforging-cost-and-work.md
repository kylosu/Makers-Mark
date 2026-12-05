# 05: Reforging cost and work settings

**Status:** ready-for-agent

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
- [ ] At 0% material cost, a reforge completes without materials and the job does not try to fetch any.
- [ ] Changing the settings does not change an order already placed.
- [ ] At defaults, cost and work are unchanged.
