# 03: A Workshop image of the Ancient lost traditions

**Status:** ready-for-agent

**Blocked by:** ancient-traditions 12 and ancient-rebalance 04 (the roster and effects it shows)

**Recommended model:** sonnet

**Spec:** [Lost traditions spec](https://github.com/KyleMHB/mod-ideas/blob/main/specs/makers-mark-lost-traditions.md) and this repo's `docs/lost-traditions.md`.

**What to build:** A new panel in `scripts/workshop_images.py` that shows what there is to find: Ancient traditions across the gear categories, each with its name, trait and effect. The existing two lost panels explain the quest and reforging; this one shows the rewards.

- Pick a spread of categories that reads at Steam's 636-pixel column width. Do not shrink text to fit every tradition.
- Take names, traits, ranges and effects from the shipped defs and English strings.
- Add the lost tradition panels, this one included, to `steam-description.md` with a short section if the page has none.
- Follow `Steam/workshop-page-guide.md` and `writing-copy.md` in the Templates repo.

## Acceptance criteria

- [ ] The panel is built by the script and matches the shipped defs.
- [ ] It is readable at 636 pixels wide.
- [ ] `steam-description.md` shows it with the other lost tradition panels.
- [ ] Nothing is pushed or published without the user's approval.
