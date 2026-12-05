# Mod settings: acceptance checklist

Candidate: `mod-settings` at the commit that adds this file (tickets 01–10 merged, review fixes, test fixes).

## Passed

- 1.7 build and DevTests build, 0 errors; `rwtranslate status`/`check`: 0 untranslated, 0 outdated, no hard-coded strings.
- Full DevTests run-all (2026-12-05 18:05): 298 pass. Every new settings case passed: specialist chance 0/100, trait strength 0/50/200%, master roster and 10-day replacement, wandering master 0%/100%, seal/license frequency, reforging cost and work and an order keeping its cost, lost traditions off, study hours, colony counts.
- Re-runs after two test fixes: licenses 7/7, lost tradition effects 44/45 including `tolls-off`.
- Auto Mod Config preset: all 17 saved keys in both settings files, matching `ExposeData`; XML parses.
- Auto Mod Config import (2026-12-05, temporary preset with chance 30, Void tolls off and trait strength 9999, AMC 3586136174 loaded first): AMC wrote both settings files into the test profile on first launch, and the startup batch passed with no Maker's Mark errors while the out-of-range value was in the file. Fixture removed afterwards.
- 1.6: quest strings the old 1.6 assembly calls keep their old text; the Crafting-level text uses new keys.

## Failed, not caused by this branch

- `losteffects.agony` "pain stops at +0.30": also failed on main earlier on 2026-12-05 (12:23, 12:31), before this branch existed.
- `lostchainlength` two- and four-fragment cases fail at random: the test expects "fragment" in the label, but a Runic tradition says "stone" ("Stonesinger's Maul, stone 1 of 2"). Also failed on main at 04:04.
- `losteffects.lifedrain` NullReferenceException in the test's `Strike` helper, which ended that batch early under run-all: also seen at 15:31 on 2026-12-05, before this branch (17:49). It passes when the batch runs on its own.
- `lostchain-core` "without Ideology/Anomaly" cases fail only under run-all, which loads every DLC; they pass with their own mod set.

- Settings page in the game (2026-12-05, AMC test preset loaded): the page fits in its window at 1456x819 and scrolls; it showed the imported values (30, trait strength 300 after clamping 9999, Void tolls off); the Self-made row is hidden without Makers and Takers; typing 9999 days became 600; closing the page wrote the values to the settings file; Reset to defaults put every value back (60, 100, Void tolls on) and closing saved them.
- Values surviving a restart: covered by the two halves above. Closing the page writes the file, and the import check shows the mod reads that file at startup. A direct restart check isn't possible in the harness, which deletes every `Mod_*.xml` before each launch.

## Pending (not observed)

- Void tolls row hidden without Anomaly: every test mod set includes Anomaly.

## Known limit

- A founding quest already running keeps the Crafting level written into its description when it was made; its goal lines follow the setting.
