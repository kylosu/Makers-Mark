# 02: Trait strength

**Status:** ready-for-agent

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
- [ ] Runic growth text still reads in raw progress toward its cap.
- [ ] At 100%, every existing DevTest passes and no displayed number changes.
