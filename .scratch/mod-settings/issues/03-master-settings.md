# 03: Master settings

**Status:** done

**Blocked by:** 01

**Recommended model:** sonnet

**Spec:** [Mod settings spec](https://github.com/KyleMHB/mod-ideas/blob/main/specs/makers-mark-settings.md) (idea [#26](https://github.com/KyleMHB/mod-ideas/issues/26)). Build the spec's recommendation on its open question: a faction may have 0 masters.

**What to build:** A Masters section with four settings.

- **Fewest masters per faction**, default 1, range 0–5, and **Most masters per faction**, default 3, range 0–5 (0 so both can be 0, per the open question). `MasterRoster` rolls the roster cap from them in place of `MinRoster`/`MaxRoster`. If fewest is typed above most, most is raised to match; the load-time clamp applies the same rule to preset files. Note: "Applies to new worlds."
- **Days to train a replacement**, default 60, range 1–600. `RosterLifecycle.ReplacementCooldown` reads it in ticks. A vacancy already counting down keeps its date.
- **Wandering master frequency (%)**, default 100, range 0–1000. Multiplies the wandering master incident's `baseChance` (`Defs/WanderingMasterDefs.xml`), for example through the incident worker's chance or by setting the def's value after defs load and when the setting changes. 0 means the quest never fires.
- If the wandering master chance is written into the def rather than computed when read, keep the def's original `baseChance` and always compute from it, so changing the setting twice does not compound. Prefer computing it when the incident worker reads its chance.

**Settings plumbing (from 01):** add fields, `ExposeData` lines (camelCase key, `forceSave: true`), load-time clamps and the draw method in this ticket's section file under `Source/Settings/`, and English keys in that section of `MakersMarkSettings.xml`. Auto Mod Config can change a value without the window opening, so read settings when the value is used or apply them at startup, never only when the window closes. Do not run DevTests in game from a worktree; write cases and build.

## Acceptance criteria

- [ ] With fewest and most both at 0, a new world's specialists have no masters, and licenses still teach their speciality.
- [x] Typing fewest 4 with most 3 raises most to 4.
- [x] A master killed after setting 10 days gets a replacement about 10 days later.
- [x] At 0% wandering master frequency the incident's chance is 0; at 100% it is unchanged.

## Comments

Built (1.7 only, Release) and the translation check passes. Ticked: the typing rule (Draw and Clamp raise most to fewest), the cooldown (`ReplacementCooldown` now reads `replacementDays` * ticks per day at use; vacancies store their date so a running one is unchanged) and the wandering chance (`IncidentWorker_WanderingMaster.BaseChanceThisGame` is the def's `baseChance` times the percent, computed on each read so it never compounds). `LifecycleBatch` canary now has cases for the 10-day cooldown and the 0%/100% chance; `ReplacementCooldownOverride` replaces the old settable field for tests.

Needs in-game checking:
- First criterion (0 and 0 gives a new world's specialists no masters, licenses still teach): `rosterCap` 0 builds an empty roster in code, but nothing was run with it.
- Typing fewest 4 over most 3 in the settings window shows most becoming 4 (buffer reset).
- Kill a master with the days set to 10 and see the replacement about 10 days later.
- The incident's real fire rate at 0% and 100% (only `BaseChanceThisGame` is asserted).
- The LifecycleBatch cases themselves were not run.

- 2026-12-05: merged on `mod-settings`. In-game results and the checks still pending are in `../acceptance.md`; criteria ticked earlier were ticked from builds and code reading.
