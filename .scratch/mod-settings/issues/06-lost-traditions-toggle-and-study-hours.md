# 06: Lost traditions toggle and study hours

**Status:** ready-for-agent

**Blocked by:** 01

**Recommended model:** opus

**Spec:** [Mod settings spec](https://github.com/KyleMHB/mod-ideas/blob/main/specs/makers-mark-settings.md) (idea [#26](https://github.com/KyleMHB/mod-ideas/issues/26)) and this repo's `docs/lost-traditions.md`.

**What to build:** A Lost traditions section with two settings.

- **Lost traditions**, default on. Off stops new things only: no new first fragments (ancient terminals, studied anomalies, destroyed archotech devices, relic hunts), no fragment drops and no new chain quests. Find every source by tracing what creates a fragment or starts a chain (`LostChain`, `LostStudyFirstFragment`, `LostDeviceFirstFragment`, `LostHolder`, `LostGuard` and the Runic sources) and gate each one in a single check. Traditions the colony holds, items carrying them, fragments on the map and chains in progress keep working. Turning it back on resumes where things stood, with no catch-up burst.
- **Hours to study a fragment**, default 60, range 1–600. Replaces `LostStudyBench.DefaultHours`; a bench def that sets its own `studyHours` is scaled by setting ÷ 60.

Opus because a wrong gate either strands a chain the player is halfway through or deletes progress, which the spec forbids.

**Settings plumbing (from 01):** add fields, `ExposeData` lines (camelCase key, `forceSave: true`), load-time clamps and the draw method in this ticket's section file under `Source/Settings/`, and English keys in that section of `MakersMarkSettings.xml`. Auto Mod Config can change a value without the window opening, so read settings when the value is used or apply them at startup, never only when the window closes. Do not run DevTests in game from a worktree; write cases and build.

## Acceptance criteria

- [ ] With lost traditions off, studying an anomaly, destroying an archotech device and reading an ancient terminal yield no first fragment.
- [ ] A chain started before turning it off still reaches its site and its tradition.
- [ ] Held lost traditions keep their stat bonus and effect, and still reforge onto gear.
- [ ] Turning it back on lets fragments appear again at the usual rate.
- [ ] Study time follows the setting on a vanilla bench and scales a bench with its own `studyHours`.
