# 07: Void tolls toggle

**Status:** ready-for-agent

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
- [ ] Without Anomaly the row is hidden.
