# 02: Trait strength

**Status:** done

**Blocked by:** 01

**Recommended model:** opus

**Spec:** [Mod settings spec](https://github.com/KyleMHB/mod-ideas/blob/main/specs/makers-mark-settings.md) (idea [#26](https://github.com/KyleMHB/mod-ideas/issues/26)), "Trait strength in one place" under Design and decisions.

**What to build:** A **Trait strength (%)** setting, default 100, range 0–300, in the Specialities section. It scales the stat bonus of every tradition on gear: faction, colony and lost, including Runic growth. Effects are not scaled.

- Add `Tradition.EffectivePercent`: `CurrentPercent` × trait strength, rounded. At 100% it equals `CurrentPercent`.
- Switch these readers to it:
  - `CompMakerTags` resolving factors (`bonus.FactorAt(tag.CurrentPercent)`). This feeds `StatPart_MakerTag` and `Patch_VerbProperties_AdjustedArmorPenetration`.
  - `Tradition.Describe()`.
  - `Dialog_Reforge`: `Worth`, `Best`, the bar fill, the per-stat total and the group ordering.
  - `ColonyTraditions`' ordering of known traditions.
- Leave on `CurrentPercent`: `RunicGrowth`'s progress text (its cap is unscaled) and the founding quest's choice dialog (it shows the def's min–max range).
- Cached factors in `CompMakerTags` must refresh when the setting changes, so a running game shows the new value without a reload.

Opus because a missed reader leaves one stat, or the card text, silently out of step with the others.

**Settings plumbing (from 01):** add fields, `ExposeData` lines (camelCase key, `forceSave: true`), load-time clamps and the draw method in this ticket's section file under `Source/Settings/`, and English keys in that section of `MakersMarkSettings.xml`. Auto Mod Config can change a value without the window opening, so read settings when the value is used or apply them at startup, never only when the window closes. Do not run DevTests in game from a worktree; write cases and build.

## Acceptance criteria

- [ ] At 200%, a +15% armour penetration trait gives +30% in the stat breakdown, in melee armour penetration and in the info card text.
- [ ] At 0%, traits stay on items and show +0%; stats are unchanged from untraited gear.
- [ ] The reforge window's bars and totals match the stat breakdown at 50% and 200%.
- [x] Runic growth text still reads in raw progress toward its cap. (Code reading: `RunicGrowth` still reads `CurrentPercent`.)
- [ ] At 100%, every existing DevTest passes and no displayed number changes. (Code reading: `Tradition.Scaled(p, 100)` is exactly `p`; needs an in-game DevTests run.)

## Comments

Built (Source 1.7 and DevTests) and checked by `rwtranslate check` and code reading only. Scribe key: `traitStrengthPercent` (default 100, clamp 0-300, `forceSave`).

- `Tradition.EffectivePercent` = `Tradition.Scaled(CurrentPercent, setting)`, integer maths rounding half away from zero (13 at 50% is 7, where banker's rounding would give 6).
- `CompMakerTags` stores the strength its cached factors were built at and rebuilds them when the setting differs, so the settings window, an Auto Mod Config write and a DevTest poking the field all refresh without a reload.
- Switched: `CompMakerTags` factors, `Tradition.Describe()`, `Dialog_Reforge` `Worth`, `Best`, contribution bar fill, per-stat total tick and both orderings, `ColonyTraditions.KnownFor` ordering.
- Left raw, as a decision to review: `Dialog_Reforge.StrengthBar` (the small bar showing where a trait falls in its def's min-max range). The range is unscaled, so scaling would fill every bar at 200% and empty it at 0%. The contribution bar's 30% full-width scale is also unchanged, so at 200% a stat's bar saturates sooner (it clamps).
- Reducing traits (attack speed, aim time, fire rate) reach at most 30% in shipped defs, so 300% gives a factor of 0.1 at worst; no floor added.

Needs in-game checking:
- New TagsBatch case `makersmark.tags.trait-strength-setting` (200% gives x1.3 penetration, "+30% armour penetration" and the x1.3 breakdown note; 50% reads +8%; 0% reads +0% with stats equal to untagged; on an item first resolved at 100%).
- At 200%, a +15% armour penetration trait in the stat breakdown and info card; melee damage in combat.
- Reforge window bars and totals against the stat breakdown at 50% and 200%.
- Runic growth card line at 200% still reads raw progress toward its cap.
- Settings row, tooltip and note on the page; clamping outside 0-300; Reset to defaults gives 100.
- Every existing DevTest at default settings.

- 2026-12-05: merged on `mod-settings`. In-game results and the checks still pending are in `../acceptance.md`; criteria ticked earlier were ticked from builds and code reading.
