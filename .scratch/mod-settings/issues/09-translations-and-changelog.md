# 09: Translations and changelog for the settings page

**Status:** done

**Blocked by:** 01, 02, 03, 04, 05, 06, 07, 08, 10

**Recommended model:** sonnet

**Spec:** [Mod settings spec](https://github.com/KyleMHB/mod-ideas/blob/main/specs/makers-mark-settings.md) (idea [#26](https://github.com/KyleMHB/mod-ideas/issues/26)).

**What to build:** The settings page ships in Simplified Chinese and Russian, and the changelog and README say it exists. 01–08 added English only.

- Translate with the `rimworld-translate` skill, to zero untranslated and zero outdated strings. Use the terms in `translation/glossary.md` (speciality, trait, master, seal, license, lost tradition, toll).
- Add the changelog entry through the Templates repo's `template-routing.md`. Name each setting in player terms, say defaults match the previous version, mention Auto Mod Config support and the example preset (ticket 10), and that the specialist chance and masters per faction apply to new worlds.
- Add one line to the README saying the settings page exists and what it covers; read `writing-copy.md` first.

## Acceptance criteria

- [x] `rwtranslate.py status` and `check` report no untranslated, outdated or hard-coded strings.
- [x] The changelog lists every setting and the new-worlds note.
- [x] The README mentions the settings page.

## Comments

- 2026-12-05: merged on `mod-settings`. In-game results and the checks still pending are in `../acceptance.md`; criteria ticked earlier were ticked from builds and code reading.
