# 06: Lost traditions toggle and study hours

**Status:** done

**Blocked by:** 01

**Recommended model:** opus

**Spec:** [Mod settings spec](https://github.com/KyleMHB/mod-ideas/blob/main/specs/makers-mark-settings.md) (idea [#26](https://github.com/KyleMHB/mod-ideas/issues/26)) and this repo's `docs/lost-traditions.md`.

**What to build:** A Lost traditions section with two settings.

- **Lost traditions**, default on. Off stops new things only: no new first fragments (ancient terminals, studied anomalies, destroyed archotech devices, relic hunts), no fragment drops and no new chain quests. Find every source by tracing what creates a fragment or starts a chain (`LostChain`, `LostStudyFirstFragment`, `LostDeviceFirstFragment`, `LostHolder`, `LostGuard` and the Runic sources) and gate each one in a single check. Traditions the colony holds, items carrying them, fragments on the map and chains in progress keep working. Turning it back on resumes where things stood, with no catch-up burst.
- **Hours to study a fragment**, default 60, range 1–600. Replaces `LostStudyBench.DefaultHours`; a bench def that sets its own `studyHours` is scaled by setting ÷ 60.

Opus because a wrong gate either strands a chain the player is halfway through or deletes progress, which the spec forbids.

**Settings plumbing (from 01):** add fields, `ExposeData` lines (camelCase key, `forceSave: true`), load-time clamps and the draw method in this ticket's section file under `Source/Settings/`, and English keys in that section of `MakersMarkSettings.xml`. Auto Mod Config can change a value without the window opening, so read settings when the value is used or apply them at startup, never only when the window closes. Do not run DevTests in game from a worktree; write cases and build.

## Acceptance criteria

- [x] With lost traditions off, studying an anomaly, destroying an archotech device and reading an ancient terminal yield no first fragment.
- [x] A chain started before turning it off still reaches its site and its tradition.
- [x] Held lost traditions keep their stat bonus and effect, and still reforge onto gear.
- [x] Turning it back on lets fragments appear again at the usual rate.
- [x] Study time follows the setting on a vanilla bench and scales a bench with its own `studyHours`.


## Comments

Built (`Source` and `DevTests`, 1.7) and checked by `rwtranslate check` and code reading only; the ticks above rest on code reading. Scribe keys: `lostTraditionsEnabled` (bool, default true) and `fragmentStudyHours` (int, default 60, clamped 1-600).

One gate, `LostChains.MayStartChain` (setting on and cooldown over), replaces `CooldownElapsed` in every path that starts a chain:

- Ancient danger loot: `CanDropFirst` and `DropFrom` (`ThingSetMaker_LostFragment`, `Source/LostChain.cs`).
- Hacked ancient terminal: `CanDropAtTerminal` and `DropFrom` (`TryDropAtTerminal`).
- Runic relic hunt: `CanDropFromRelicHunt` and `DropFrom` (`DropFromRelicHunt`).
- Destroyed archotech device: `CanDropFromDevice` (`Source/LostDeviceFirstFragment.cs`).
- Anomaly study: `CanDropFromStudy` (`Source/LostStudyFirstFragment.cs`).

Left ungated on purpose, as chains already begun: `MarkFound` on a placed first fragment (its quest still starts when the colony gets it), `NoteFound`, `MoveToNewSite`, `RevealHolder` and the holder's copy (`LostHolder`), the chain quest's second fragment (`LostChainQuest`) and the guards (`LostGuard`). Turning the setting back on drops at most one first fragment per source event, since the cooldown still spaces drops: no catch-up burst.

Study time: `LostStudyBench.Hours` = bench `studyHours` × setting ÷ 60, read live by `WorkGiver_StudyFragments.GetPriority` and `JobDriver_StudyFragments`. Both vanilla benches set their own time (72 and 36 in `1.7/Patches/LostFragmentBenches.xml`), so they scale.

Needs in-game checking on the integration branch:

- New DevTests cases `makersmark.lostchain.with-lost-traditions-off-no-source-starts-a-chain-and-a-placed-one-carries-on` (both lostchain variants) and `makersmark.lostfragments.study-time-follows-the-hours-setting`, plus the existing lost tradition batches at default settings.
- The page shows the Lost traditions checkbox with its tooltip and the hours row; both survive a restart; Reset gives on and 60.
- Mid-save with the setting off: an in-progress chain reaches its site and tradition; held traditions keep their stat bonus and effect and still reforge.
- A real study at the simple bench takes about 144 hours of work at a setting of 120.

- 2026-12-05: merged on `mod-settings`. In-game results and the checks still pending are in `../acceptance.md`; criteria ticked earlier were ticked from builds and code reading.
