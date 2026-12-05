# Mod settings: acceptance checklist

Candidate: `mod-settings` at the commit that adds this file (tickets 01–10 merged, review fixes, test fixes).

## Passed

- 1.7 build and DevTests build, 0 errors; `rwtranslate status`/`check`: 0 untranslated, 0 outdated, no hard-coded strings.
- Full DevTests run-all (2026-12-05 18:05): 298 pass. Every new settings case passed: specialist chance 0/100, trait strength 0/50/200%, master roster and 10-day replacement, wandering master 0%/100%, seal/license frequency, reforging cost and work and an order keeping its cost, lost traditions off, study hours, colony counts.
- Re-runs after two test fixes: licenses 7/7, lost tradition effects 44/45 including `tolls-off`.
- Auto Mod Config preset: all 17 saved keys in both settings files, matching `ExposeData`; XML parses.

## Failed, not caused by this branch

- `losteffects.agony` "pain stops at +0.30": also failed on main earlier on 2026-12-05 (12:23, 12:31), before this branch existed.
- `lostchainlength` two- and four-fragment cases fail at random: the test expects "fragment" in the label, but a Runic tradition says "stone" ("Stonesinger's Maul, stone 1 of 2"). Also failed on main at 04:04.
- `lostchain-core` "without Ideology/Anomaly" cases fail only under run-all, which loads every DLC; they pass with their own mod set.

## Pending (not observed)

- Settings page in the game: layout on a 1080p screen, typing outside a range clamps, values survive a restart, Reset to defaults, Void tolls row hidden without Anomaly, Self-made row hidden without Makers and Takers.
- Auto Mod Config importing the example preset on first launch, and an out-of-range preset value loading clamped.
