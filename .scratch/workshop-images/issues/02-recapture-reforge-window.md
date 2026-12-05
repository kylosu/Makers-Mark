# 02: Recapture the Reforge window image

**Status:** done

**Blocked by:** none

**Recommended model:** sonnet

**Spec:** [Maker's Mark spec](https://github.com/KyleMHB/mod-ideas/blob/main/specs/makers-mark.md).

**What to build:** `docs/images/workshop/reforge-window.png` is an in-game capture, so the script does not rebuild it. It still shows the old gem seal as the seal icon in the trait list and the requirements row. Capture it again with the wax seal.

- Keep what the current image shows: a masterwork steel longsword with one trait filled and two being added, the list grouped by stat, and the result and requirements.
- Earlier captures are in `work/showcase/reforge-window-v3` (local only).
- Read the Templates repo's RimWorld agent read route for recording, and take the RimWorld install lease through `tools/mm_test.py` before running the game.
- Check at the captured size that the seal icon reads as a seal. If it does not, tell the user before changing the art.

## Acceptance criteria

- [x] The new capture shows the wax seal everywhere a seal icon appears.
- [x] It shows the same window states as the current image.
- [x] Nothing is pushed or published without the user's approval.

## Comments

Recaptured in game (masterwork steel longsword, one trait filled, two being added, grouped by stat, result and requirements). The seal icon reads as a wax seal with ribbon tails at 1272 px wide. Slot 3 is the selected slot where the old image had slot 2; every other window state matches.
