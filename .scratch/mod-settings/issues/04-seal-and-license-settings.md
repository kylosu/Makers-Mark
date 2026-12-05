# 04: Seal and license settings

**Status:** ready-for-agent

**Blocked by:** 01

**Recommended model:** sonnet

**Spec:** [Mod settings spec](https://github.com/KyleMHB/mod-ideas/blob/main/specs/makers-mark-settings.md) (idea [#26](https://github.com/KyleMHB/mod-ideas/issues/26)).

**What to build:** A Seals and licenses section with three settings.

- **Seal frequency (%)**, default 100, range 0–1000. Multiplies every seal chance: `StockGenerator_Seal`'s `chance` (`Patches/SealStock.xml`) and each chance on `CompProperties_Seal` read in `SealSources` (quest reward, ally gift, hostile master, hostile leader, settlement drop). Each product caps at 100%. 0 turns every source off. Counts are unchanged.
- **License frequency (%)**, default 100, range 0–1000. Multiplies `StockGenerator_License`'s `chance` and `CompProperties_License.questRewardChance`, each capped at 100%.
- **Reforging uses a seal**, default on. Off: a faction-tradition reforge needs materials and work only. `Reforging.CheckSupplies`, the order check and `Complete` skip the seal; the reforge window's cost line drops it. Lost-tradition supplies (relic parts, shards, persona cores) are still required.

Keep the multiplying in one helper per kind so a new seal source picks it up by calling it.
- Prefer applying the multipliers where the chance is read. If a `StockGenerator` chance must be written into the def, keep the original value and compute from it each time, applied at startup and on change, so changes do not compound.

**Settings plumbing (from 01):** add fields, `ExposeData` lines (camelCase key, `forceSave: true`), load-time clamps and the draw method in this ticket's section file under `Source/Settings/`, and English keys in that section of `MakersMarkSettings.xml`. Auto Mod Config can change a value without the window opening, so read settings when the value is used or apply them at startup, never only when the window closes. Do not run DevTests in game from a worktree; write cases and build.

## Acceptance criteria

- [ ] At 0% seal frequency, dev-spawned traders, quest rewards, ally gifts, raids and attacked settlements yield no seals.
- [ ] At 1000%, a source with a 35% chance always yields seals; nothing exceeds 100%.
- [ ] At 0% license frequency, traders never stock a license and quest rewards never hold one.
- [ ] With seals off, a faction reforge completes with no seal on the map and none is consumed; a lost-tradition reforge still asks for its supply.
- [ ] At defaults, every chance equals its def value.
