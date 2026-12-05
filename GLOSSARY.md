# Maker's Mark

Crafting traditions that factions, the colony and the lost past stamp onto gear, and how a colony learns and applies them.

## Legendary traditions

**Legendary tradition**:
A named tradition that no living faction practises, recovered by piecing together its fragments. Each exists once per world. Code, defNames and keys still say `Lost` (`LostTraditionDef`); the player-facing name changed on 2026-12-05.
_Avoid_: lost tradition (in player-facing text), ancient tradition (when meaning all of them)

**Flavour**:
The kind of past a legendary tradition comes from, which decides where its fragments turn up and what it does beyond its stat bonus. Ancient, Runic, Archotech and Void so far.
_Avoid_: type, family

**Effect**:
The bespoke behaviour a legendary tradition gives its item on top of its stat bonus, working only while the item is wielded or worn, or where it makes sense lying on the map. Two traditions with the same effect on one item, or on one pawn's gear, give it once.
_Avoid_: ability, power, perk

**Hit effect**:
An effect that acts when a wounding hit from the wielder's own weapon lands, such as a stagger or a mark. A thrown grenade or a turret's shot is not the wielder's own weapon.
_Avoid_: on-hit proc, trigger

**Ancient tradition**:
A legendary tradition of the Ancient flavour: a fixed stat bonus plus one bespoke effect, found through ancient terminals and dangers.

**Runic tradition**:
A legendary tradition of the Runic flavour, loaded only with Ideology: its stat bonus grows on each item, with no bespoke effect, and it is found through relic hunts and ancient dangers.
_Avoid_: relic tradition

**Archotech tradition**:
A legendary tradition of the Archotech flavour, in the base game: exactly one per world, found by destroying an archotech device that fell with the mechanoids, such as a crashed ship part.
_Avoid_: archite tradition

**Void tradition**:
A legendary tradition of the Void flavour, loaded only with Anomaly and drawn only when the playstyle enables Anomaly content: a stat bonus plus one bespoke effect that comes with a toll.
_Avoid_: void-touched tradition (vanilla's void-touched is a hediff), Anomaly tradition

**Toll**:
The ongoing drawback that comes with a Void tradition's effect, borne by the item's user or the colony. Only Void traditions have one.
_Avoid_: cost (that is what a reforge uses up), price, curse

**Unease**:
A toll: a mood penalty on whoever wields or wears the item, for as long as it is equipped.

**Pull**:
A toll: the user grows attached to the item, and suffers withdrawal when it is taken from them.
_Avoid_: addiction (vanilla's addiction is to drugs)

**Otherworldly hunger**:
A toll: the item must be fed a kill every few days, or its effect stops and its user's mood dips until it is fed.
_Avoid_: hunger (vanilla's food need), bloodthirst, upkeep

**Growth**:
A Runic tradition's stat bonus rising on one item as that item is used: kills for a weapon and days worn for apparel, unless its def names another deed, such as hits absorbed or long-range kills. It belongs to the item, not to whoever holds it.
_Avoid_: levelling, experience
