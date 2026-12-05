# 10: Auto Mod Config preset

**Status:** done

**Blocked by:** 01, 02, 03, 04, 05, 06, 07, 08

**Recommended model:** sonnet

**Spec:** [Mod settings spec](https://github.com/KyleMHB/mod-ideas/blob/main/specs/makers-mark-settings.md) (idea [#26](https://github.com/KyleMHB/mod-ideas/issues/26)). Requested on top of the spec: the settings must work with [Auto Mod Config (Continued)](https://steamcommunity.com/sharedfiles/filedetails/?id=3586136174) (`Garethp.ModlistConfigurator`), as Better Looking Overlays and Adaptive Storage Framework Wealth Adjuster do.

**What to build:** An example preset a modlist curator copies into `RimWorld/Mods`, plus the docs. Copy the layout of `E:\Coding\Rimworld\Better Looking Overlays\Extras\Better-Looking-Overlays-AutoConfig` and its README "Auto Mod Config" section; read that mod's `AGENTS.md` note on the preset.

- `Extras/Makers-Mark-AutoConfig/About/About.xml`: packageId `kylemhb.makersmark.autoconfig`, 1.7 only, depends on and loads after `kylemhb.makersmark` and `Garethp.ModlistConfigurator`.
- `Extras/Makers-Mark-AutoConfig/Defs/Preset.xml`: a `ModlistConfigurator.ModlistPresetDef` whose `<version>` is the mod version the settings ship in, with BLO's comment on when to change it.
- Two settings files with the same content, named for the mod class `MakersMarkSettingsMod`: `Mod_Makers Mark_MakersMarkSettingsMod.xml` (the local folder `deploy.ps1` uses) and `Mod_3850289148_MakersMarkSettingsMod.xml` (the Workshop id in `About/PublishedFileId.txt`). The root is `<SettingsBlock><ModSettings Class="<full name of MakersMarkSettings>">`. Every key 01–08 saves appears at its default, and a comment lists each key, its unit (percent typed as a whole number, days, hours, items), range and what out-of-range values do (clamped on load).
- Check each key in the files against `MakersMarkSettings.ExposeData` so none is missing or misspelled.
- `AGENTS.md`: one line saying the preset's settings files change together whenever a setting is added or renamed, and that Scribe key names are the contract with curators' presets.
- README: an "Auto Mod Config" section on the BLO pattern. Read `writing-copy.md` first. (09 adds the changelog line.)

## Acceptance criteria

- [ ] With the preset enabled in a test profile, Auto Mod Config imports it and the settings page shows the preset's values on first launch.
- [ ] A preset value out of range loads clamped, with no error.
- [x] Both settings files list every saved key and match `ExposeData`.
- [x] The README describes the preset; AGENTS.md has the maintenance note.

## Comments

Built the preset and docs. Checked: all 17 `Scribe_Values.Look` keys appear in both settings files (identical bytes) at their defaults, with units and ranges matching the clamps; the XML parses. The preset `<version>` is 0.4.0, the next minor after About.xml's 0.3.0, to match the release the settings ship in. The two in-game criteria (Auto Mod Config import, out-of-range clamp) are not ticked: they need a test profile in the game. `deploy.ps1` does not copy `Extras`, so a deployed copy lacks the preset.

- 2026-12-05: merged on `mod-settings`. In-game results and the checks still pending are in `../acceptance.md`; criteria ticked earlier were ticked from builds and code reading.
