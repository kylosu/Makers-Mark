# 04: A Workshop image of the Runic traditions

**Status:** ready-for-agent

**Blocked by:** runic-traditions 09 (the Runic traditions are finished), 03 (the layout it follows)

**Recommended model:** sonnet

**Spec:** [Runic lost traditions spec](https://github.com/KyleMHB/mod-ideas/blob/main/specs/makers-mark-runic-traditions.md) and this repo's `docs/lost-traditions.md`.

**What to build:** A panel in `scripts/workshop_images.py` for the Runic traditions: gear that grows with deeds and earns a name when fully awakened.

- Show the growth from a fresh item to a fully awakened, named one, with a few traditions and what each counts as a deed.
- Say that Runic traditions need Ideology, and where their first fragments come from.
- Take names, numbers and wording from the shipped defs and English strings.
- Add it to `steam-description.md`. Follow `Steam/workshop-page-guide.md` and `writing-copy.md` in the Templates repo.

## Acceptance criteria

- [ ] The panel is built by the script and matches the shipped defs.
- [ ] It names the Ideology requirement.
- [ ] `steam-description.md` shows it.
- [ ] Nothing is pushed or published without the user's approval.
