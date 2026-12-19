# Changelog

<!-- Agent read route: read only the newest relevant release; locate older versions by searching `^## ` headings. -->

## Unreleased

### Fixed

- Fixed the last fragment of a legendary tradition moving from base to base when you raid its holder. Settlements built by another mod's base generator, such as those of Vanilla Expanded factions, never had the fragment inside, so taking one sent it on to the faction's next base. The fragment now lies inside those bases, and so do the seals a specialist faction keeps there.

## 0.4.2 - 2026-12-13

### Changed

- Seals stack to 1,000, so each faction's seals fit in one stack.
- Faction seals can be sold to any trader, so seals of a speciality your colony doesn't know no longer pile up.

## 0.4.1 - 2026-12-10

### Changed

- The colony speciality's founding window shows the traits the chosen category offers and says a master can change the speciality a year later. It picks your best crafter by default, and Start waits until both a category and a crafter are chosen. The change quest's window lists the traits too.
- Reduced the work the mod does during play, with no change to how anything plays. Each item now remembers which legendary effects it carries, so stat checks, weapon hits and the periodic self-repair pass no longer re-read its tags each time.
- The game again caches Flammability and toxic resistance. The mod had turned that cache off to read fireproof and gas-immune gear, which made every fire check on every item do the full calculation. A pawn's value is now refreshed when its gear changes.
- The Melee dodge bonus runs only when melee dodge chance is worked out. It used to check every stat the game calculated.

## 0.4.0 - 2026-12-05

### Added

- A mod settings page, in the game's Mod Settings under Maker's Mark. Every default plays like the previous version. A Reset to defaults button restores them, and the page marks the settings that wait for a new world.
  - Specialities: the chance a faction specialises (60%), which applies to new worlds only, and trait strength (100%), which scales the stat bonus of every trait on gear at once but not trait effects.
  - Masters: the fewest and most masters per faction (1 and 3), which apply to new worlds only, days to train a replacement (60), and how often wandering masters turn up (100%).
  - Seals and licenses: how often seals and licenses appear (100% each), and whether reforging needs a seal.
  - Reforging: material cost as a share of item value (25%) and work time (100%). Orders already placed keep their cost.
  - Legendary traditions: an on/off switch and the hours to study a fragment (60). Turning them off stops new fragments and chains and leaves what you have working.
  - Void tolls: an on/off switch for Unease, Pull and Otherworldly hunger.
  - Colony speciality: items a candidate must craft (12), items for a Self-made candidate (8) and the Crafting level needed (14). Quests in progress follow the new numbers.
- Auto Mod Config support, so a modlist curator can ship settings. An example preset is in `Extras/Makers-Mark-AutoConfig`.
- Legendary traditions are crafts no faction teaches any more. Each is split into two to four fragments. The first lies in an ancient danger or comes from a hacked ancient terminal. Picking it up sends a letter and starts a quest. Each fragment between the first and the last lies in its own ancient site with a guarding threat, and each one you bring home points to the next. The fragment before the last shows which settlement holds the last. Its trader sells it for 1,500 silver, or you can raid the settlement. If the holder is lost, the fragment moves to another settlement of its faction or to a new site, and the quest follows it.
- With all of a tradition's fragments on your map, any colonist can study them at a research bench. The better the bench, the shorter the study, and progress is kept if the work stops. Finishing teaches the tradition to your colony.
- Reforging a legendary tradition onto gear costs an ancient relic part in place of a seal. Parts turn up in ancient dangers and in the ancient sites the quest sends you to.
- Fragments and relic parts still drop in ancient dangers when a loot mod such as [FSF] Better Exploration Loot replaces their loot, in any load order. The drop chances are in `LostChainDefs.xml`.
- Each legendary tradition gives gear an effect besides its trait. Apparel gets slower wear (30% less damage taken and less deterioration), self-repair (1% of hit points an hour) or 50% more carrying, both per hauling trip and in the inventory and on caravans. Weapons get 25% more damage to mechanoids, wounds that bleed 50% more, hits that stagger the target for 3 seconds, shots that never hit allies, or a hunt where wounded animals rarely turn on you. One sets off an EMP burst on a hit that wounds, which stuns a mechanoid or turret for 2 seconds, once per machine per fight. The stagger also lands on targets too big for a bullet to stagger. A creature bigger than a person recovers sooner, and a thrumbo is staggered for under a second. Effects show on the item's info card.
- Added item art for legendary tradition fragments, a torn piece of an old diagram, and for ancient relic parts, a worn blue-green hinge.
- There are 27 Ancient legendary traditions, so two worlds rarely match, and a world draws two to four. Among the weapon traditions:
  - Overwatch Geometry (rifle range) ignores cover when aiming.
  - Duellist's Measure (blade attack speed) adds 12 points to the wielder's melee dodge chance, the same for every fighter.
  - Close Support Discipline (heavy damage) never hits allies.
  - Gaoler's Mercy (blunt armour penetration) never kills an enemy it downs, so you can capture them. It shows "Spared".
  - Hivecleaner Charge (shotgun fire rate) does 25% more damage to insectoids.
  - Megafauna Bore (rifle aim time) does 35% more damage to big animals such as bears, muffalo and thrumbos.
  - Marksman's First Draw (bow aim time) does 30% more damage to an unhurt target and shows "Opening shot".
  - Interrogator's Load (pistol fire rate) makes its wounds hurt 50% more, so targets drop to pain sooner.
- Among the apparel traditions:
  - Stormwatch Visor (headgear sharp armour) removes the aim penalty from weather and smoke.
  - Stretcher-Bearer's Rig (utility carrying capacity) lets a doctor tend a patient away from a bed as well as in a hospital bed.
  - Desert Hospital Linen (clothing heat insulation) heals wounds 50% faster and builds immunity 10% faster.
  - Slagwalker Plate (armour heat armour) keeps the wearer from catching fire.
  - Envoy's Mantle (clothing cold insulation) raises negotiation and trade prices by 25%.
  - Fallout Warden's Hood (headgear blunt armour) gives immunity to toxic fallout, rot stink and tox gas.
  - Glancing Facet Standard (armour sharp armour) makes 15% of ranged hits do nothing and shows "Deflected".
- A hit that lands an effect shows a short floating word over the target: "Staggered" for Stagger, "Dazed" and "Panic" for the psychic effects, and "Spared", "Deflected", "Opening shot" and "Agony" for the others.
- Traditions whose trait is situational roll 25-35%, where the others roll 20-25%. That covers Weave of the Long Night, Slagwalker Plate, Envoy's Mantle, Desert Hospital Linen and Stretcher-Bearer's Rig.
- Void legendary traditions need Anomaly with its content enabled. A world draws one or two of the nine, and a save gains them on its first load with Anomaly content. Their first fragment turns up while you study an anomaly, and the more knowledge a study gives the likelier it is. The quest sites are guarded by entities such as shamblers, fleshbeasts and sightstealers. Reforging uses up an anomaly shard in place of a relic part. Each effect has a toll that never grows worse and sends no alert:
  - Hungering Edge and Maul of the Hollow Choir (Lifedrain) heal the wielder for 20% of the damage they deal. Toll, Otherworldly hunger: feed the weapon a kill, animals included, every 10 days, or Lifedrain stops and the wielder loses 3 mood.
  - Whispering Sidearm and Weeping Sight (Agony) add psychic pain to the target, up to +30%, that fades in about an hour. Toll, Unease: whoever holds it loses 3 mood.
  - Augur's Scattergun (Marked) makes a target take 15% more damage from everyone for 5 seconds. Toll, Otherworldly hunger.
  - Veinwork Plate and Robe of the Closing Hand (Regrowth) heal wounds three times as fast and fade a scar every 10 days of wear. Toll, Pull: after 15 days of wear the wearer is attached, and losing it for more than a day costs 5 mood for 3 days.
  - Unlidded Cowl (Unblinking) reveals hostile invisible pawns within 12 cells. Toll, Unease.
  - Blindwalker's Harness (Shroud) removes the mood penalty, the speed penalty and the harm of darkness. Toll, Pull.
- Archotech legendary traditions need no DLC. Every world draws one of the eight, and a save without one draws it on its next load. Its first fragment drops when you destroy an archotech device on your home map, such as a crashed ship part or, with Royalty, a mech cluster's condition causer, defoliator or auto-mortar. The later sites are guarded by mechanoids, and the one before the last holds a persona core, which reforging uses up. The effects are:
  - Haloed Marksman Pattern (Psychic daze) may daze a target for about 20 seconds, cutting its consciousness by 25%.
  - Dread Monoedge and Hushed Sidearm (Psychic panic) may send a target fleeing in panic, with a lower chance on the pistol.
  - Resonant Circlet (Psychic attunement) adds 25 points of psychic sensitivity.
  - Stillwater Crown (Calm mind) lowers the mental break threshold by 10 points.
  - Warded Carapace (Psychic ward) shields the wearer from psychic drones and dazes and shortens psychic shock.
  - Lullwalker Harness (Soothe aura) lifts the mood of colonists within 6 cells by 4.
  - Mindseeker Rifle (Mindsight) ignores cover, weather, smoke and darkness against targets with a mind.
  Mechanoids and pawns deaf to the psychic are immune to the daze and the panic, and the chance of both scales with psychic sensitivity.
- Runic legendary traditions need Ideology. A world draws one or two on top of its Ancient ones. The first stone comes from an ancient danger or a relic hunt. After that the chain works as it does for any legendary tradition, with carved stones in old cairns, a holder to raid or buy from, and a study at a research bench. Reforging one uses a relic part. The six are Vow-Steel, Saga-Whetting, Stonesinger's Maul, Farshot Yew, Helm of the Carved Brow and Shield-Wall War-Coat.
- A Runic tradition has no effect. Its trait starts at 10% and grows to 30% with what the item goes through. A weapon counts kills of hostile people and mechanoids, whoever wields it. A bow counts only kills from at least three quarters of its range. Apparel counts days worn. The war-coat counts hostile hits its armour turns aside or halves. The info card shows the bonus, the cap and the progress, and the growth stays with the item. At 30% the item is fully awakened. A letter names it and it earns a name such as "Frostkeeper", shown in its label and on the card. The name changes no numbers, and reforging the tag away removes it.

### Changed

- Chinese (Simplified) and Russian translations cover the new traditions, effects, Runic wording and awakened names.
- Redrew the faction seal as a red wax seal stamped with an anvil, with two ribbon tails, and made it slightly larger on the map.
- A colony master's craft now carries only the colony's own specialities, the current one and any former ones. Traits your colony learned from other factions are no longer added to new gear. You now add them by reforging, which uses up one of that faction's seals as before. Gear a faction makes still carries its own trait, and tags already on your gear stay.
- A trait no longer goes on gear it cannot change. A ring takes no insulation trait and a top hat takes no armour trait, from a faction's craft, a colony master's craft or a reforge. Tags already on gear stay. If you placed a reforge order before this version for a trait that would do nothing, masters skip it until you cancel it.
- New factions are less likely to specialise in a category with few items at their tech level, and a faction's trait is always one that changes some of that gear. Specialities already rolled in a save stay as they are.
- A faction from another mod now leans towards the gear its own pawns carry, as the vanilla factions lean towards theirs. Its most-carried weapon category and apparel category are up to four times likelier.
- Ranged weapons sort better across mods. Thrown weapons from before gunpowder, such as shuriken and throwing axes, count as Bow, and so does the nerve spiker. A long burst alone no longer makes a gun Heavy, so tommy guns and light assault rifles are Pistol or Rifle. Single-beam weapons such as the beam graser are sorted by weight and range, which makes the graser a Rifle. Tags already on these weapons stay, but new traits follow the new category.

## 0.3.0 - 2026-12-04

### Added

- Every colony can now earn a speciality of its own. On the first day of a new game, or the first time a save loads with this version, a letter offers the founding quest. You pick a gear category and name a crafter who isn't a master yet.
- The founding quest has three goals, met in any order: the candidate reaches Crafting 14, crafts 12 items at Excellent or better in the category, and crafts a Masterwork or Legendary in it. Progress shows in the Quests tab, such as "Blades: 7/12 items at Excellent or better". Items made before the candidate reached Crafting 14 count.
- Once the goals are met, a judge visits for three days to inspect the colony's work. The judge is a master from a non-hostile specialist faction, otherwise an elder of a non-hostile faction, or a wanderer with no faction if every faction is hostile. Host them and keep them safe. If the judge dies, is captured, turns hostile or leaves early, a new judge comes 15 days later and the goals stay met.
- When the judge leaves satisfied, the candidate becomes a master craftsman and you pick the colony's trait from the category's traits. Its size rolls once within the trait's range. The colony's speciality shows on its faction info. Gear a colony master crafts in the category carries the colony's trait, at any tech level, and colony masters reforge with it without a seal.
- The trait picker can be closed and reopened from the quest. It also lets you decline the category. Declining fails the quest, takes back the master trait and starts a new founding quest from nothing. If the new master is lost before picking, only declining is left.
- If the candidate dies, is kidnapped, banished or leaves the colony, the quest asks for a successor, and you can switch candidate at any time from the Quests tab. The item count carries over. Crafting 14 and the masterpiece must be the successor's own. A rescued candidate can be named again.
- After the founding, while the colony has fewer than three masters, a journeyman quest offers to train another. It has the same goals in any category you pick, with no visit, and the colony keeps its speciality. Recruited masters from other factions count towards the three.
- A year after the founding, a letter says the speciality can be changed. A change quest, started from the Quests tab or the known specialities window, asks a colony master for 12 Excellent-or-better items and a masterpiece in any category, the current one included, followed by a judge's visit. You then pick a new trait. The old speciality stays usable as a former speciality at two thirds of its size, rounded down, and gear already made keeps the trait it has. Failing or declining keeps the current speciality.
- With Makers and Takers, a candidate whose ideoligion has the Self-made meme needs 8 items instead of 12.
- With Makers and Takers and a primary ideoligion that loves Self-made gear, the candidate can hold a proving ritual in place of the judge's visit. The better the ritual, the likelier it succeeds: about 30% at the lowest quality and 80% at the highest. A failed ritual reopens the stage after 15 days. The ritual is added to the ideoligion automatically and is absent without Makers and Takers.
- Chinese (Simplified) and Russian translations cover all the new text.

### Changed

- A trait your colony learns from a faction now reaches your colony's era. Colony masters can craft or reforge it onto gear up to the most advanced tech level your colony has researched, not only up to the faction's own. A medieval faction's armour trait goes on marine armour once you research spacer tech. Factions' own gear still carries their trait only at or below their tech level.

## 0.2.1 - 2026-12-04

### Fixed

- Gear is reforged only at a bench or spot that can craft it, so a rifle needs a machining table and no longer goes to a smithy. Loot-only gear can still be reforged at a smithy, machining table or tailoring bench. With no suitable bench, the Reforge window names the benches the gear needs.
- In the Reforge window, a repeat note such as "(counts 50%)" no longer runs into the seal count, and a slot being replaced shows its old and new trait in full.
- The Reforge window shows attack speed and fire rate as the change, such as "none → +12%". Before, it showed the cooldown going down, as in "100% → 88%", which read as slower.

## 0.2.0 - 2026-12-04

### Changed

- The Reforge button opens a window in place of a menu. Every trait slot is listed on the left, free and filled, and each can be given a speciality from the list on the right: a free slot gets a new trait and a filled one has its trait replaced. Picking a speciality moves on to the next empty slot, and a cross clears a slot's pick. One order covers all the picks, and a master reforges them one job at a time, each at full cost. A pick still waiting for its seal doesn't hold up the others. Specialities are grouped by the stat they change, with the strongest shown on each group's line, a search box, a "Can reforge now" filter and sorting by stat or strength. Each row shows its faction's seals in the colony, and rows that can't be reforged now are greyed out with the reason in a tooltip. A speciality picked for one slot is not offered for another, as gear takes one trait from each faction. A repeat of a stat the gear already has is marked with how much of it counts.
- The window shows the item's icon and traits, each slot as a card with its faction's icon in the faction's colour, and the item's current values for the stats on offer. Each row has the faction's icon, a bar for where the trait falls in its range, the seal count and a short reason when it can't be reforged now. The strongest speciality that can be reforged now is marked, and goes in the first free slot when the window opens. Filter and sort are remembered between openings.
- The window previews all the picks together in the item's real values, such as "Range 34.6 → 36.3 (+12% → +17.6%)", in green for a gain and red for a loss, counting how repeats on one stat shrink. Hovering over a row previews it in the selected slot without picking it. Beside the buttons, one Requirements list shows a master craftsman, the nearest ready bench (such as "Fueled smithy"), the material and the seals with what the colony has, each with a green tick or a red cross, and the total work as time. Rows that can be reforged now say "Available".
- Hovering a speciality the colony has no seal for says where that faction's seals come from: its traders and quests, gifts once allied, or its masters, raid leaders and settlements while hostile. A coloured mark on each faction's icon shows whether it is hostile, neutral or an ally.
- Under "Current values" each stat has a bar split by the traits that make it up, in their factions' colours and sized by how much each counts. While a choice is previewed the bar shows the result, with the new trait in gold and a tick where the stat stands now, and a trait a pick would overwrite is struck through in red on its slot.
- Gear with a reforge order keeps its Reforge button. The window opens with the order's picks in their slots, shows the order in a banner with a Cancel order button, and its main button becomes Change order. Orders in saves from 0.1.0 load as one pick. Enter places or changes the order.
- When no other known speciality fits the gear, the window says how the colony learns more: craft licenses, captured masters a warden talks to, and masters who join.

## 0.1.0 - 2026-12-03

### Added

- Weapons and apparel sort into categories from their stats: Blade, Blunt, Bow, Pistol, Rifle, Shotgun and Heavy, and Armour, Clothing, Headgear and Utility. A def extension moves any item to another category.
- At world generation about 60% of factions become specialists in one category and roll a trait of 10-15% to one stat. A faction can only roll a category that has items at or below its tech level, so tribes never roll Rifle.
- The faction's info card shows its speciality and trait.
- Specialities are saved with the world. Factions added mid-game, or to an older save, roll the same way.
- Gear a specialist faction makes, in its speciality and at or below its tech level, carries the speciality's trait. The trait changes the item's stat and is saved with the item. The info card lists an item's traits on one line under the maker; clicking it shows which faction's speciality each came from. Unique and persona weapons take no trait.
- Each specialist faction keeps one to three named master craftsmen, with the master craftsman trait and high Crafting. The trait is never earned. Gear the faction makes in its speciality names one of its masters as the maker, and its masters can turn up in its raids and trader caravans. World-pawn cleanup keeps them.
- When a master dies, joins another faction or is taken prisoner, their faction trains a replacement about a year later, up to its usual number. A released master goes back to their faction's roster.
- A defeated faction keeps no masters. World-pawn cleanup no longer keeps its former masters, and items that name them keep their maker and traits.
- A faction added during play gets its speciality and masters right away.
- A specialist faction's traders sometimes sell a craft license (6% of stock generations by default), and its quest rewards sometimes include one (4%). Using the license teaches the colony that faction's speciality, with or without a master in the colony. A license for a speciality the colony already knows is never offered. Both rates are set in XML.
- A very rare wandering master craftsman asks to join the colony, and a specialist faction's trade caravan sometimes (3% by default) brings one of its masters to hire or buy like a slave. Either way the master teaches the colony their speciality the moment they join, and they leave their faction's roster, which then trains a replacement. Both rates are set in XML.
- A friendly specialist faction's traders sometimes sell its seals, one to three at a time (35% of stock generations by default). Seals of different factions never stack. A hostile faction's traders sell none.
- A colony master can reforge a piece of gear that takes traits at a smithy, machining table or tailoring bench. Reforging adds the trait of a speciality the colony knows to a free trait slot, or replaces a chosen trait. It costs materials, work and one seal of that faction. It is refused without a seal or a master, on unique and persona weapons, and for gear above the faction's tech level.
- Seals also come from quest rewards of a specialist faction (8%), from the gifts of a visiting allied specialist (35%), from a hostile specialist's masters and raid leaders (60% and 25%), who drop them when they fall, and from attacked specialist settlements (60%). A faction that is always hostile can only be reached through the last two. All rates are set in XML.
- A faction's type tilts what it specialises in: tribes favour bows, blades, blunt weapons and clothing, pirates and outlanders favour guns, and the Empire and Traders Guild favour blades, rifles and armour. A faction can still only roll what its tech level allows, and specialities already rolled in a save stay. A faction def can carry an affinity extension to set its own favourites.
- Reforging can overwrite a filled trait slot even when the gear has a free one. Any bench that carries the reforge bench extension can be used, so modded smithies and tailoring benches can opt in.
- Hovering over gear with traits, such as a row in a pawn's Gear tab, shows its traits on one line, as the info card does.
- The melee damage per second and armour penetration breakdowns on the info card name the traits their figures include. Before, a damage, attack speed or penetration trait changed those numbers without saying so.

### Changed

- Seals no longer come from the gifts of friendly factions that are not allies, and an attacked settlement drops seals only when its faction is hostile.
- A colony master crafting with several known specialities picks one per different stat first, so a two-slot item gets two stats instead of two repeats of one.
- A released master goes back to their roster without pushing it past its cap: if a replacement was already made, the newest replacement leaves the roster.
- A master the colony holds prisoner can still teach their speciality after their faction is defeated.
- An enslaved master rejoins their faction's roster when emancipated, and walks home to that faction instead of staying in yours. Imprisoning an enslaved master also hands them back to their faction's roster, as a held prisoner.
- Seals have new art and lie on the map at half their old size.
- The craft license and the reforge command have new art, and a license lies on the map at a little over half a cell.

### Fixed

- Gear stamped just after a faction is defeated no longer names its masters.
- A master taken for a raid or caravan group is returned to the world even if generating that group fails.
