# 01: Settings page with the specialist chance

**Status:** done

**Blocked by:** none

**Recommended model:** sonnet

**Spec:** [Mod settings spec](https://github.com/KyleMHB/mod-ideas/blob/main/specs/makers-mark-settings.md) (idea [#26](https://github.com/KyleMHB/mod-ideas/issues/26)). Where the spec lists an open question with a recommendation, build the recommendation.

**What to build:** The mod gets a settings page under Options > Mod settings > Maker's Mark, with its first setting: the chance a faction specialises. This ticket lays the groundwork the other tickets add rows to.

- Add `MakersMarkSettings : ModSettings` and `MakersMarkSettingsMod : Mod` that loads it with `GetSettings`. `MakersMarkMod` keeps its Harmony startup unchanged.
- The page is drawn in sections with a `Listing_Standard`. Numbers are text boxes (`Widgets.TextFieldNumeric`, or the listing's text-field-numeric helper) clamped to the spec's ranges. No sliders. Percentages are typed as whole numbers.
- Add a small helper for a labelled numeric row with an optional grey note under it, so later tickets add a row in one line. One of the notes is "Applies to new worlds."
- A Reset to defaults button at the bottom restores every value the settings object holds.
- First setting: **Chance a faction specialises (%)**, default 60, range 0–100, note "Applies to new worlds". `SpecialtyRoller` reads it in place of `SpecialistChance`.
- Every label, tooltip and note is a keyed string in English, in a new `Languages/English/Keyed/MakersMarkSettings.xml`. Translations come in 09.

**Auto Mod Config (see 10).** The settings file must be safe for a curator's preset to write:

- Add `Garethp.ModlistConfigurator` to `loadAfter` in `About/About.xml`.
- Read the settings lazily: the Mod constructor stores itself, and the first `GetSettings` happens on first use (a static `Settings` property), not in the constructor. Auto Mod Config imports in its own Mod constructor, and Mod constructors are not run in load order, so reading in ours could load the old file before the import.
- Scribe key names are the contract with presets. Use the field name in camelCase as the key (`specialistChancePercent`), never rename one, and save every value with `forceSave: true` so a preset file always shows every key.
- After loading (`Scribe.mode == LoadSaveMode.PostLoadInit`, or at the end of `ExposeData` when loading), clamp every value to its range, since preset files are hand-edited. Put the clamp beside each field so later tickets add theirs in the same place.

**Seams for 02–08, which run in parallel.** Lay the page out so each ticket adds its section without touching another's lines: one `partial` file per section under `Source/Settings/` (Specialities, Masters, Seals and licenses, Reforging, Lost traditions, Colony speciality), each with its fields, its `ExposeData` part, its clamp and a `DrawX(Listing_Standard)` method; the page calls them in that fixed order. Sections other than Specialities start empty. Keyed strings go in one file grouped by section comments.

**1.6.** The spec keeps the last shipped 1.6 assembly with no settings page. Remove the 1.6 build step from `deploy.ps1` (with a comment saying why) so a deploy leaves the deployed `1.6/Assemblies` untouched.

**Tests.** The shared RimWorld install is leased to one checkout, so do not run DevTests in game from a worktree. Write any new DevTests case and build both `Source` and `DevTests`; in-game runs happen on the integration branch.

## Acceptance criteria

- [ ] The page opens from Options > Mod settings and shows the specialist chance with its note.
- [ ] Typing a value outside 0–100 clamps it; the value survives a game restart.
- [ ] At 0, a new world has no specialist factions and nothing errors; at the default, world generation is unchanged.
- [ ] Reset to defaults puts the value back to 60.
- [ ] Existing DevTests pass with default settings. (Needs an in-game run; build verified, new case added in SpecialtiesBatch.)

## Comments

Built and checked by build, `rwtranslate check` and code reading only. Needs in-game checking on the integration branch:

- The page opens from Options > Mod settings > Maker's Mark and shows the chance row, tooltip and "Applies to new worlds." note; typing outside 0-100 clamps; the value survives a restart; Reset to defaults gives 60.
- A new world at 0 has no specialist factions and nothing errors; at 60 generation is unchanged.
- The SpecialtiesBatch case "a chance of 0 rolls no specialists and 100 rolls every faction one", and the existing DevTests at default settings.
- With Auto Mod Config, a preset writing `specialistChancePercent` is read (lazy `Settings` property).

Seams: `Source/Settings/MakersMarkSettings.<Section>.cs` per section, each with `Expose<S>`, `Clamp<S>`, `Reset<S>` and `Draw<S>(Listing_Standard)`; `MakersMarkSettings.cs` already calls all six. Row helper: `SettingsUi.NumericRow`. Strings in `Languages/English/Keyed/MakersMarkSettings.xml` under section comments.

- 2026-12-05: merged on `mod-settings`. In-game results and the checks still pending are in `../acceptance.md`; criteria ticked earlier were ticked from builds and code reading.
