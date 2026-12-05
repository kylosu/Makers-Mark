# 05: A Workshop image of the Void traditions

**Status:** ready-for-agent

**Blocked by:** void-traditions 12 (the Void traditions are finished), 03 (the layout it follows)

**Recommended model:** sonnet

**Spec:** [Void lost traditions spec](https://github.com/KyleMHB/mod-ideas/blob/main/specs/makers-mark-anomaly-traditions.md) and this repo's `docs/lost-traditions.md`.

**What to build:** A panel in `scripts/workshop_images.py` for the Void traditions: a strong effect, each with its fixed toll.

- Show every effect with its toll next to it, so the cost reads as clearly as the benefit.
- Say that Void traditions need Anomaly, where their first fragments come from and what reforging one uses up.
- Take names, numbers and wording from the shipped defs and English strings.
- Add it to `steam-description.md`. Follow `Steam/workshop-page-guide.md` and `writing-copy.md` in the Templates repo.

## Acceptance criteria

- [ ] The panel is built by the script and matches the shipped defs.
- [ ] Each effect shown has its toll, and the Anomaly requirement is named.
- [ ] `steam-description.md` shows it.
- [ ] Nothing is pushed or published without the user's approval.
