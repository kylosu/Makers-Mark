# 01: Regenerate the Workshop panels with the new item art

**Status:** done

**Blocked by:** none

**Recommended model:** sonnet

**Spec:** [Maker's Mark spec](https://github.com/KyleMHB/mod-ideas/blob/main/specs/makers-mark.md) and [Lost traditions spec](https://github.com/KyleMHB/mod-ideas/blob/main/specs/makers-mark-lost-traditions.md).

**What to build:** The panels from `scripts/workshop_images.py` show the mod's current art and match the shipped defs.

- Re-run the script for every description panel. `reforge.png` picks up the wax seal (commit 6387496) from `Textures/Things/Item/MakersMark_Seal.png`.
- `lost()` and `lost_reach()` draw the vanilla `TechprintUltratech` sprite for a lost tradition. Use the mod's own `MakersMark_LostFragment` art. Where the reforge cost is shown, show `MakersMark_RelicPart`.
- `lost()` says the Ironclad Protocol "Self-repairs over time". `docs/lost-traditions.md` lists its effect as Slower wear. The def (`SlowerWear`, 20–25% sharp armour, 4 fragments) settles it. Fix the panel text, and the "FRAGMENT 1 OF 3" labels, which should count four fragments or use a tradition that has three.
- The module docstring lists the vanilla sprites to extract into `work/art`. Keep that list in step with what the script uses.
- Follow `Steam/workshop-page-guide.md` in the Templates repo.
- `About/Preview.png` uses no mod item art; leave it unless the re-run shows it is out of date.

## Acceptance criteria

- [x] `reforge.png` shows the wax seal.
- [x] `lost-tradition.png` and `lost-tradition-reach.png` use the mod's fragment art, and their text matches the defs.
- [x] Every other regenerated panel was looked at and has no unintended change.
- [x] Nothing is pushed or published without the user's approval: `steam-description.md` loads these images from GitHub `main`.

## Comments

- Nothing was pushed. Speciality, traits, masters, license and founding re-rendered byte-identical, so they are unchanged. The lost-tradition panel now reads "Fragments 2 and 3" for the two ancient sites, since the Ironclad def has four fragments.
