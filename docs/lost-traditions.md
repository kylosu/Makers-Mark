# Designing legendary traditions

Read this before adding a legendary tradition or changing one's category, trait, effect or percent range in
`1.7/Defs/LostTraditions/LostTraditionDefs.xml`. A legendary tradition is a rare reward, so every one should be worth chasing.
The first set was built for lore and an even spread of effects, and 7 of its 12 traditions had to be rebalanced.

## Rules

Design the mechanics first, then write the lore to fit them.

1. **The trait matters in most colonies, most of the time.** Core combat stats qualify: damage, armour penetration,
   accuracy, range, sharp or blunt armour, attack speed, move speed. A situational stat (heat armour, cold or heat
   insulation, carrying capacity) needs a wider percent range or an effect that makes up for it.
2. **The effect works during the gear's normal use.** The effect's row in `LostEffectsTable` lists the categories it fits, and a
   mismatch is a config error. Within that split, prefer the effect a player will notice: self-repair and slower wear
   on gear that gets hit, hit effects on weapons that hit often.
3. **No category repeats a trait and effect pair.** Two traditions in one category should play differently.
4. **Every tradition rates strong or middling in the table below.** Add a row for each new tradition. Ask the user
   before shipping one you would rate weak.

## Game facts behind the effects

These were checked against the 1.7 game code. The Templates repository's
`tools/rimworld-dev-tests/docs/game-facts.md` names the methods.

- Equipped weapons take no damage when they're used. They lose hit points only on the ground, to rot, fire and
  explosions. Worn apparel takes damage whenever its armour absorbs a hit.
- Gear mass counts only towards caravan and transport loads and a pawn's carrying capacity. It doesn't slow the pawn.
- Carrying is two separate numbers. The `CarryingCapacity` stat (75) only sets how much one hauling trip moves
  (`Pawn_CarryTracker.MaxStackSpaceEver`, `HaulAIUtility`). Inventory and caravan capacity is `MassUtility.Capacity`,
  35 kg times body size, which never reads the stat. A carrying effect has to raise both to feel like carrying more.
- Vanilla staggers a target for 95 ticks on melee hits, explosions, and bullets whose stopping power reaches the
  target's body size. A human (size 1) is staggered by the revolver, LMG, bows, bolt-action and sniper rifles and the
  shotgun (stopping power 1 to 3), but not by bullets left at the default 0.5, such as the autopistol's and the assault
  rifle's. A stagger effect has to beat that: the lost one lasts 180 ticks and lands on any size, but shortens above body size 1
  (a thrumbo, size 4, gets 45 ticks). At full length, three stagger revolvers kept a manhunting thrumbo from ever reaching
  them; run `makersmark-staggerplay` after changing the stagger.

## Effect pool

The effects a legendary tradition def can name, agreed with the user on 2026-12-05. A def picks one from its flavour's pool and its
category's fit. Effects marked "built" exist in `LostEffect`. The rest are agreed but not built yet: each hook marked "check"
must be read in the 1.7 game code before its ticket is written. Runic traditions have no bespoke effect.

An effect is left out of the pool when it only raises a stat a faction trait already rolls (`Defs/CraftBonusDefs.xml`):
damage, armour penetration, accuracy, cooldown, warmup, range, the three armour types, insulation, carrying capacity and move
speed. A legendary tradition must do something factions can't, not the same thing at a bigger size.

### Ancient weapons

| Effect | Size | Fits | Hook | State |
|---|---|---|---|---|
| Mechanoid damage | +25% | any weapon | | Built |
| Animal damage | +25% | any weapon | | Built, used by no tradition |
| Stagger | 180 ticks | any weapon | `StaggerHandler.StaggerFor` | Built |
| Bleed | +50% bleed rate | any weapon | | Built |
| Big game damage | +35% against big animals | Rifle | as Animal damage, for an animal whose `BodySize` is at least the def's `minTargetBodySize` (2 in XML) | Built |
| Insectoid damage | +25% | Blade, Blunt, Shotgun, Heavy | as Animal damage, for a target with `RaceProps.Insect`; it stacks with Animal damage | Built |
| Entity damage | +25% | any weapon | Anomaly pawns; the def needs `MayRequire` on Anomaly (check) | Agreed |
| EMP on hit | an extra EMP hit, 4 damage, a 2 s stun | Rifle, Heavy, Blunt | `Pawn.PostApplyDamage` postfix dealing Core EMP damage with no weapon | Built |
| Wounds hurt more | +50% pain per wound | Pistol, Bow | a postfix on `Hediff_Injury.PainOffset`, read from a mark on the wound's comp set in the `AddHediff` prefix; the mark survives a merge into an existing wound | Built |
| Hunted animals rarely turn on you | rare revenge on a hit | Bow | `StatPart_LostStealth` sets the wielder's `HuntingStealth` to 1, which the stat's curve caps at 90%, so the game's manhunter-on-damage chance is a tenth of what it was, not zero | Built |
| Shots never hit allies | | Heavy, Shotgun, Rifle | `Projectile.CanHit` postfix for bullets; absorbed in the `Pawn.PreApplyDamage` prefix for blasts | Built |
| Ignores cover | no cover penalty | Rifle, Pistol | postfix on `ShotReport.HitReportFor` that zeroes the cover chance and clears the covers; removes the miss into cover, not a wall in the path | Built |
| Wielder melee dodge | +12 percentage points of melee dodge chance, flat for every fighter | Blade, Blunt | a Harmony postfix on `StatWorker.FinalizeValue` for `MeleeDodgeChance`, after the stat's curve (a stat part only runs before it) | Built |
| Wielder pain threshold | | any weapon | the wielder's `PainShockThreshold` (check) | Agreed |
| Faster skill learning | more Shooting or Melee XP | any weapon | the skill's learn factor (check) | Agreed |
| Opening shot | +30% against an unhurt target | Bow, Rifle | as Mechanoid damage, for a target with no `Hediff_Injury`; a permanent injury such as an old scar doesn't count, so only the first hit of a burst gets it | Built |
| Merciful | enemies the weapon downs never die from the downing roll | Blunt | `overrideDeathOnDownedChance` set to 0 around `Pawn_HealthTracker.CheckForStateChange`; does not cover a hit that kills outright, bleeding out, or a kind with `forceDeathOnDowned` | Built |

Big game damage stacks with Animal damage: they are different effects, so a big animal hit by a weapon with both takes both.

### Ancient apparel

| Effect | Size | Fits | Hook | State |
|---|---|---|---|---|
| Slower wear | −30% damage taken | any apparel | `ArmorUtility.ApplyArmor` | Built |
| Self-repair | 1% of hit points an hour | any apparel | | Built |
| More carrying | +50% | any apparel | the wearer's `CarryingCapacity` and `MassUtility.Capacity` | Built; replaced less mass (−20%), which barely mattered |
| Never flinches | shorter staggers | Armour, Headgear | the wearer's `StaggerDurationFactor` | Agreed |
| Wearer pain threshold | | Armour, Headgear | `PainShockThreshold` (check) | Agreed |
| Wearer melee dodge | | Armour, Utility | `MeleeDodgeChance` (check) | Agreed |
| Faster healing | `InjuryHealingFactor` ×1.5, `ImmunityGainSpeed` ×1.1 | Clothing | stat parts on the wearer's two stats; neither stat has a cap or a curve | Built |
| Work speed | | Clothing, Utility | `GeneralLaborSpeed` (check) | Agreed |
| Better trade and recruiting | `NegotiationAbility` ×1.25, `TradePriceImprovement` ×1.25 | Headgear, Clothing | stat parts on the wearer's two stats; `NegotiationAbility` is what recruiting, enslaving and peace talks read (not `SocialImpact`), and `TradePriceImprovement` is capped at 0.395 after the parts | Built |
| Rest or hunger | slower hunger or faster rest | Clothing | `RestRateMultiplier`, `HungerRateMultiplier` (check) | Agreed |
| Gas immunity | no toxic buildup or lung rot | Headgear | the wearer's `ToxicEnvironmentResistance` set to 1, a Core stat that also covers toxic fallout and rot stink, plus a patch on `GasUtility.IsAffectedByExposure` for Biotech's tox gas hediff. The def needs no DLC: the stat and method are in the base game, and only the gas itself comes from Biotech. | Built |
| Fireproof | the wearer can't be set alight | Armour | the wearer's `Flammability` set to 0; a flame weapon's own hit still damages | Built |
| Deflects shots | a small chance to stop a projectile | Armour | 15% of ranged hits (not melee, blasts or armour-ignoring damage) do nothing; absorbed in the `Pawn.PreApplyDamage` prefix like a shield belt, one roll per hit | Built |
| Field medic | better tend quality away from a bed | Utility | a postfix on `TendUtility.CalculateBaseTendQuality` (four arguments) adding 0.10, the hospital bed's offset, when the patient has no bed; a stat part cannot see the patient | Built |
| Clear sight | no accuracy penalty from darkness, weather or smoke | Headgear | postfix on `ShotReport.HitReportFor` that sets the weather and gas factors to 1 and raises a negative darkness offset to 0, leaving a positive one | Built |
| Sure-footed | terrain doesn't slow the wearer | Utility | the terrain path cost in the pawn's move cost (check) | Agreed; no tradition uses it yet |

### Runic

Runic traditions keep no bespoke effect. Both variations on growth, agreed with the user on 2026-12-05 and now in the Runic spec, are
built (`.scratch/runic-traditions/issues/`: 02 counts deeds per def; 06 hits absorbed, 07 long-range kills, 08 the name).
Kills are counted in a `Pawn.Kill` prefix, absorbed hits in a patch on the private `ArmorUtility.ApplyArmor`; the name comes
from the mod's own RulePackDef through `NameGenerator`, not `CompGeneratedNames`.

- **What counts as growth can differ by def.** The Armour war-coat grows with the hits its armour absorbs, and the Bow with
  kills made at long range, in place of the default days worn and kills.
- **A fully awakened item earns a generated name.** It changes no numbers.

### Void

Loaded only with Anomaly. Each effect has one fixed toll. See the
[Void spec](https://github.com/KyleMHB/mod-ideas/blob/main/specs/makers-mark-anomaly-traditions.md).

| Effect | Toll | Fits | Hook | State |
|---|---|---|---|---|
| Agony | Unease | Pistol, Rifle | a psychic pain hediff (`MakersMark_LostAgony`, stacks by severity) added in `PostApplyDamage` | Built |
| Lifedrain | Otherworldly hunger | Blade, Blunt | | Built |
| Regrowth | Pull | Armour, Clothing | | Built |
| Unblinking | Unease | Headgear | on the gear sweep (`LostEffects.Unblink`), `BecomeVisible` on hostile pawns within 12 cells of the wearer that are `IsPsychologicallyInvisible`; a hidden colonist is left alone | Built |
| Marked | Otherworldly hunger | Shotgun, Bow | a hit target takes 15% more damage from everyone for 5 seconds, through a hediff (`MakersMark_LostMarked`) whose stage sets `IncomingDamageFactor` 1.15, added in `PostApplyDamage`; a second hit restarts its `HediffComp_Disappears` timer and never stacks it; a hungry weapon marks nothing | Built |
| Shroud | Pull | Utility | no dark mood thought (`ThoughtWorker_Dark`), no dark speed penalty (`StatPart_Glow`) and no harm from unnatural darkness; aim is left out, since darkness only changes it through Ideology precepts | Built |

### Archotech

Psychic only, with no DLC needed and no stronger copy of an Ancient effect. See the
[Archotech spec](https://github.com/KyleMHB/mod-ideas/blob/main/specs/makers-mark-archotech-traditions.md).

| Effect | Fits | Hook | State |
|---|---|---|---|
| Psychic daze | weapons | a new mild consciousness hediff | Built |
| Psychic attunement | apparel | `PsychicSensitivity` | Built |
| Psychic ward | apparel | drone thought worker, daze immunity, psychic shock length | Built |
| Mindsight | Rifle | ignores cover and clears weather, smoke and a darkness penalty against a pawn with a mind (not a mechanoid, `PsychicSensitivity` above 0; `LostEffects.HasMind`), in the shot report postfix Ignores cover and Clear sight share; a wall in the path still stops the shot | Built |
| Psychic panic | Rifle, Blade, Pistol | a small chance, scaled by the target's psychic sensitivity, of Core `PanicFlee`; the chance is the def's `panicChance` (8% on the Dread Monoedge, 5% on the Hushed Sidearm, which hits more often). Not rolled on a pawn already in a mental state | Built |
| Soothe aura | Headgear, Armour, Utility | a +4 mood lift (scaled by psychic sensitivity) for colonists within 6 cells of the wearer, once however many wearers are near; a situational thought as the psychic soother uses, size in `ArchotechEffectDefs.xml` | Built |
| Calm mind | Headgear | MentalBreakThreshold 0.10 lower (a StatPart on the stat) | Built; Archotech only, so no Ancient tradition repeats it |

### Rules for new effects

- **An effect is one enum value, one row in `LostEffectsTable.All` and its English keys.** The row holds the categories it
  fits, its toll, its info card values and whether it shows a mote. A check at startup logs an error for an effect with no row
  or a missing `_Label`, `_Value`, `_Desc` or `_Mote` key.
- **A wearer or wielder effect counts once per pawn.** Dodge, pain threshold and the like don't add up across several items
  carrying the same effect. Code reads `LostEffects.OnPawn` (the primary weapon or worn apparel, yes or no), never its own loop
  over gear.
- **A wielder and a wearer variant of one stat are one `LostEffect` value,** named for the stat and not the slot (`MeleeDodge`,
  `PainThreshold`), with its `LostEffectsTable` row listing both the weapon and the apparel categories. The effect pool keeps a row per
  side, since the rows record which categories fit.
- **A toll never escalates, costs at most -5 mood and sends no letter or alert.** Each Void effect's row in `LostEffectsTable` names its
  toll; the info card shows it under the effect and the item's inspect line shows its state. A toll counts once per
  pawn (`LostTolls.OnPawn`, yes or no across the weapon and apparel), so two items with the same toll cost it once.
- **A hit effect is a row with an `OnHit`.** `LostHits` holds the one `PostApplyDamage` hook and the checks every hit effect
  shares: a wounding hit from the wielder's own weapon, a living target unless the row acts on a killing blow, a spawned target
  where the row needs one, and no effect from a hungry item. The row's `OnHit` does only what is particular to the effect.
- **A hit effect shows when it lands,** with a mote or a combat log line, so the player sees what the tradition did. An effect that lands on a chance or changes the target's state shows a mote; a flat bonus on every qualifying hit does not, since the info card already names it.

### Not yet shaped

Agreed as directions on 2026-12-05, with no effect or tradition written yet:

- Vanilla stats nothing touches: arrest success, tame chance, toxic resistance, caravan speed and aiming delay.
- Conditional bonuses: while no ally is adjacent, or on the first shot after standing still.

### Left out

- Wear, repair and carrying effects on weapons, because equipped weapons don't wear and are not worn.
- Mood on kill.
- Fire on hit, which burns the colony's own base.
- Lifesteal, healing on kill and instant-kill chances.
- Infection and dismemberment, which matter after the fight, mostly to prisoners.
- Slow on hit, which repeats Stagger.
- No mood penalty for tattered apparel, which Self-repair already covers.
- For Archotech: berserk on hit, which is as swingy as psychic shock, and psyfocus or neural heat effects, which need Royalty.

## Current traditions

| Tradition | Category | Trait | Effect | Rating |
|---|---|---|---|---|
| Ironclad Protocol | Armour | Sharp armour | Slower wear | Strong |
| Sunplate Ceramic | Armour | Blunt armour | Slower wear | Strong |
| Crown of the Watch | Headgear | Blunt armour | Self-repair | Strong |
| Weave of the Long Night | Clothing | Cold insulation | Self-repair | Middling: the trait depends on the biome, so its range is 25–35%; self-repair is steady but only matters on worn gear |
| Porter's Frame Standard | Utility | Move speed | More carrying | Strong: faster hauling and bigger caravans in any colony |
| Stretcher-Bearer's Rig | Utility | Carrying capacity | Field medic | Middling: carrying capacity is situational (so 25-35%), and the effect helps only a doctor tending away from a bed |
| Edge of the Last Foundry | Blade | Damage | Bleeding wounds | Strong |
| Hullbreaker Cadence | Blunt | Damage | EMP on hit | Strong: one opening per machine per fight |
| Windwright's Draw | Bow | Range | Hunted animals rarely turn on you | Strong: range on every shot, and a safe hunt in any colony |
| Quiet Sidearm Pattern | Pistol | Accuracy | Stagger | Middling: short-range accuracy only helps up close |
| Duellist's Measure | Blade | Attack speed | Melee dodge | Strong: dodging matters in every melee, most to a mid-skill fighter |
| Hunter-Killer Doctrine | Rifle | Accuracy | Mechanoid damage | Strong |
| Breacher's Spread | Shotgun | Damage | Shots never hit allies | Strong: a breaching team fires past its own point man, with a damage trait on top |
| Siege-Gun Lattice | Heavy | Armour penetration | Mechanoid damage | Strong |
| Slagwalker Plate | Armour | Heat armour | Fireproof | Middling: heat armour is situational, so the range is 25–35%; fire is still a common colony killer |
| Fallout Warden's Hood | Headgear | Blunt armour | Gas immunity | Strong: toxic fallout and rot stink need no DLC; Biotech's tox gas adds more |
| Overwatch Geometry | Rifle | Range | Ignores cover | Strong: a ranged fight is often against targets behind cover |
| Interrogator's Load | Pistol | Fire rate | Wounds hurt more | Strong: targets drop to pain sooner and more live |
| Close Support Discipline | Heavy | Damage | Shots never hit allies | Strong: safe to fire into a melee, with a damage trait on top |
| Hivecleaner Charge | Shotgun | Fire rate | Insectoid damage | Middling: insectoids are only some fights, but fire rate always helps |
| Megafauna Bore | Rifle | Aim time | Big game damage | Middling: big animals are only some fights, but aim time always helps |
| Marksman's First Draw | Bow | Aim time | Opening shot | Strong: every fight opens on an unhurt target |
| Desert Hospital Linen | Clothing | Heat insulation | Faster healing | Middling: the trait is situational, so its range is 25–35%; wounds heal half again as fast and immunity builds 10% faster |
| Envoy's Mantle | Clothing | Cold insulation | Better trade and recruiting | Middling: the trait is situational, so its range is 25–35%; helps with every trader, recruit and talk, least to a top negotiator |
| Glancing Facet Standard | Armour | Sharp armour | Deflects shots | Strong: 15% fewer bullet hits on top of the sharp armour bonus; lower the chance first if it plays too well |
| Stormwatch Visor | Headgear | Sharp armour | Clear sight | Middling: rain and smoke are only some fights, and darkness rarely matters |
| Gaoler's Mercy | Blunt | Armour penetration | Merciful | Strong: downed raiders can always be captured, and penetration helps every melee fight |

### Runic (Ideology only)

No effect: the tag starts at 10% and grows to 30% with the item's deeds, then the item is fully awakened and earns a generated name. Defs live in
`1.7/Ideology/Defs/LostTraditions/RunicTraditionDefs.xml`.

| Tradition | Category | Trait | Rating |
|---|---|---|---|
| Vow-Steel | Blade | Damage | Strong once grown |
| Saga-Whetting | Blade | Armour penetration | Strong once grown |
| Stonesinger's Maul | Blunt | Damage | Strong once grown |
| Farshot Yew | Bow | Range | Strong once grown |
| Helm of the Carved Brow | Headgear | Blunt armour | Middling |
| Shield-Wall War-Coat | Armour | Sharp armour | Strong once grown |

### Void (Anomaly only)

Nine defs in `1.7/Anomaly/Defs/LostTraditions/VoidTraditionDefs.xml`, drawn 1-2 per world only when the Anomaly playstyle enables
Anomaly content. Their first fragment never comes from loot or a terminal. It turns up while studying an anomaly, on a roll per point of study knowledge.

A Void chain's quest site is guarded by Anomaly's `Entities` faction, not an item stash threat. The quest picks its guard by the
flavour's `LostFlavourRules.GuardTag` (`QuestNode_GetLostSiteParts`); Void's is `MakersMarkVoidGuard`, carried by the site part
`MakersMark_VoidGuard` (`1.7/Anomaly/Defs/LostTraditions/VoidGuardDefs.xml`, `Source/LostGuard.cs`). One of shamblers, fleshbeasts,
sightstealers, noctols or gorehulks is picked per site, scaled by the site's threat points. Later sites a fragment moves to are unguarded, as for Ancient.

| Tradition | Category | Trait | Effect | Rating |
|---|---|---|---|---|
| Hungering Edge | Blade | Attack speed | Lifedrain | Strong: attack speed always helps; the hunger toll needs a kill every 10 days |
| Maul of the Hollow Choir | Blunt | Armour penetration | Lifedrain | Strong: penetration always helps; the same hunger toll |
| Whispering Sidearm | Pistol | Damage | Agony | Strong: damage, and pain that drops targets sooner; the Unease toll is always paid |
| Weeping Sight | Rifle | Range | Agony | Strong: range on every shot, and pain that drops targets sooner; the Unease toll is always paid |
| Augur's Scattergun | Shotgun | Accuracy | Marked | Strong: 15% more damage from the whole team on every target hit, with accuracy on top; the hunger toll needs a kill every 10 days |
| Veinwork Plate | Armour | Heat armour | Regrowth | Middling: heat armour is situational, but wounds heal three times as fast in every colony; the Pull toll bites only once attached and then lost |
| Robe of the Closing Hand | Clothing | Heat insulation | Regrowth | Middling: heat insulation is situational, but the healing is not; the same Pull toll |
| Unlidded Cowl | Headgear | Sharp armour | Unblinking | Middling: sharp armour on a hat is always useful, but the effect only matters against sightstealers and revenants; the Unease toll is always paid |
| Blindwalker's Harness | Utility | Move speed | Shroud | Middling: move speed always helps, and the effect decides a sightstealer or revenant fight but does nothing against anything else; its Pull toll is paid after long wear |

### Archotech (no DLC)

Eight defs in `1.7/Defs/LostTraditions/ArchotechTraditionDefs.xml`, 4 fragments each and a size rolled in 25-30%. A world draws exactly
one, on top of its other flavours, and a save draws it on its next load. Their first fragment never comes from loot or a terminal. It drops when an archotech device is destroyed on a home map, a crashed ship part or, with Royalty, a mech cluster's condition causer, defoliator or auto-mortar. An Archotech def needs at least 3 fragments (`MinFragments`), so its chain always has a
guarded site between the first and last fragment to hold a persona core.

| Tradition | Category | Trait | Effect | Rating |
|---|---|---|---|---|
| Haloed Marksman Pattern | Rifle | Accuracy | Psychic daze | Strong: a core combat stat and a hit effect on a weapon that hits often |
| Dread Monoedge | Blade | Attack speed | Psychic panic | Strong: a core stat, and panic ends fights without kills |
| Resonant Circlet | Headgear | Sharp armour | Psychic attunement | Middling: the effect shines in psycaster colonies and raises drones for the rest |
| Stillwater Crown | Headgear | Blunt armour | Calm mind | Strong: fewer mental breaks in every colony |
| Warded Carapace | Armour | Sharp armour | Psychic ward | Middling: the ward rarely matters, but sharp armour does |
| Lullwalker Harness | Utility | Move speed | Soothe aura | Strong: a core stat, and a mood lift for the colonists around it |
| Mindseeker Rifle | Rifle | Aim time | Mindsight | Strong against raiders and animals, which is most fights, and plain against mechanoids and psychically deaf pawns |
| Hushed Sidearm | Pistol | Accuracy | Psychic panic | Strong: a core combat stat and a panic that ends fights; its 5% chance is lower than the Monoedge's because a pistol hits often |

### Adding a flavour

A flavour is a `LostFlavour` value plus one row in `LostFlavours.All` (`Source/LostFlavour.cs`): whether it is active (a DLC
check), how many a world draws, whether its defs have a bespoke effect, whether their size is rolled, whether loot may drop its
first fragment and the fewest fragments a def may have. Its defs set
`<flavour>` and, for a DLC flavour, sit in a load folder gated on that DLC in `LoadFolders.xml` (as `1.7/Ideology` is). A
world draws each active flavour separately and once, so a save that gains the DLC draws it on its next load.
