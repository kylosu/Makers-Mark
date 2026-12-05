# 03: Archotech first fragments from destroyed archotech devices

**Status:** done

**Blocked by:** 01

**Recommended model:** sonnet

**Spec:** [Archotech lost traditions spec](https://github.com/KyleMHB/mod-ideas/blob/main/specs/makers-mark-archotech-traditions.md) (idea [#26](https://github.com/KyleMHB/mod-ideas/issues/26)). Where the spec lists an open question with a recommendation, build the recommendation.

**What to build:** Destroying an archotech device that fell with the mechanoids drops the Archotech first fragment.

- **The devices** are a list in XML, next to the existing chain settings, so other mods can add theirs:
  - Core's crashed ship parts, `PsychicDronerShipPart` and `DefoliatorShipPart`.
  - With Royalty, the mech cluster condition causers: the buildings tagged `MechClusterProblemCauser` in `Buildings_ConditionCausers.xml`. List them with `MayRequire`.
- **What counts.** The device is killed on a player home map, by anyone: colonists, turrets, mortars, fire or raiders. Deconstructing, minifying, or despawning it any other way doesn't count, and neither does destroying it on a site or another faction's map.
- **Check first** which vanilla call marks a building as killed rather than deconstructed or despawned in 1.7. The `DestroyMode` it is destroyed with is the likely signal; confirm it before relying on it.
- **The drop** is guaranteed when the world's Archotech tradition hasn't started and the 30-day cooldown shared with the other flavours has passed. The fragment lies with the device's leavings, as a found fragment, so its letter is sent and its quest starts when a colonist picks it up, as Ancient first fragments do.
- **Only Archotech.** This source never drops an Ancient, Runic or Void fragment.

## Acceptance criteria

- [x] Killing a crashed ship part on a home map drops the Archotech first fragment and starts its quest.
- [x] With Royalty, killing a mech cluster's condition causer does the same.
- [ ] Deconstructing a device, killing one off a home map, a started Archotech chain or the shared cooldown means no drop, and nothing errors.
- [x] Without Royalty, the device list loads without errors and ship parts still drop the fragment.
- [x] The source never drops a fragment of another flavour.

## Comments

Verified in game on verify-batch-4 (seed 1): `makersmark-lostchain` and `makersmark-lostchain-core` pass, including the device case. Notes: killed means DestroyMode.KillFinalize or KillFinalizeLeavingsOnly; the device list is archotechDevices in LostChainDefs.xml; Defoliator and auto-mortar causers are not listed. Not tested: killing a device off a home map (guarded by `map.IsPlayerHome`), so the third criterion stays unticked.

Added the mech cluster's Defoliator and Turret_AutoMortar to the list in `LostChainDefs.xml`, each with `MayRequire` Royalty, so there is no C# change and no def-name literal in the Source. The chain batch checks both are listed exactly when Royalty is active and that killing each one drops the first fragment (dlcs mod set).
