# 07: Void tolls toggle

**Status:** done

**Blocked by:** 01

**Recommended model:** sonnet

**Spec:** [Mod settings spec](https://github.com/KyleMHB/mod-ideas/blob/main/specs/makers-mark-settings.md) (idea [#26](https://github.com/KyleMHB/mod-ideas/issues/26)).

**What to build:** A **Void tolls** toggle in the Lost traditions section, default on, shown only when Anomaly is active.

- Off: Void effects keep working; their tolls stop. `LostTolls.Has`/`Of` (or the one place every toll asks whether it applies) return none, so Unease, Pull, Otherworldly hunger and the rest stop applying. Otherworldly hunger no longer stops its effect when unfed.
- Toll thoughts and hediffs already on pawns clear within a rare tick of switching off; `LostTolls.Refresh` dirties situational thoughts.
- The item's card shows no toll line while tolls are off.
- Turning tolls back on starts them fresh: Pull and hunger timers start from that moment, not from when they were switched off.

**Settings plumbing (from 01):** add fields, `ExposeData` lines (camelCase key, `forceSave: true`), load-time clamps and the draw method in this ticket's section file under `Source/Settings/`, and English keys in that section of `MakersMarkSettings.xml`. Auto Mod Config can change a value without the window opening, so read settings when the value is used or apply them at startup, never only when the window closes. Do not run DevTests in game from a worktree; write cases and build.

## Acceptance criteria

- [ ] With tolls off, a pawn holding a Void item has no toll thought or hediff and the effect still fires.
- [ ] An unfed hunger item keeps its effect with tolls off.
- [ ] Switching tolls on and off in a running game adds and clears the thoughts without errors.
- [x] Without Anomaly the row is hidden.

## Comments

Built (game and DevTests, 1.7) and `rwtranslate check` only; the row-hidden criterion is ticked from code reading (`ModsConfig.AnomalyActive`). Scribe key: `voidTollsEnabled` (bool, default true). `LostTolls.Enabled` is the one gate (read from `MakersMarkSettingsMod.Settings` on each use); `Has`/`Of`, the hunger check in `LostHits`, `LostHunger.Hungry`, the card toll line and `LostPull.Sweep` all follow it. `LostTolls.Sweep()` runs on the rare-tick sweep: while off it resets hunger (`fedUntil = 0`) and Pull state on tags it can reach (map weapons and apparel, every pawn's gear and inventory), and on a change it clears the Pull withdrawal memory and dirties every pawn's situational thoughts. Added `SettingsUi.CheckboxRow`. New DevTests case `tolls-off` in `LostTraditionEffectsBatch`.

Needs in-game checking:
- The three unticked criteria, in a running game with Anomaly: Unease and hunger thoughts clear within a rare tick of switching off and return on switching on; an unfed Lifedrain weapon still heals with tolls off.
- Pull: an attached Regrowth piece starts unattached after off then on; a pending withdrawal memory is removed on switching off.
- The `tolls-off` DevTests case, and the existing Unease, Hunger and Regrowth cases at default settings.
- The row is absent without Anomaly, persists across restart, and Reset to defaults turns it on; an Auto Mod Config preset with `voidTollsEnabled`.
- Known gap: tags on items the sweep does not enumerate (off-map, non-pawn storage) keep stale timers until reached.

- 2026-12-05: merged on `mod-settings`. In-game results and the checks still pending are in `../acceptance.md`; criteria ticked earlier were ticked from builds and code reading.
