# Ship Painter: paint your Lethal Company ship, inside and out, with colours, wallpaper and your own pictures

![Lethal Company: tested on v81](https://img.shields.io/badge/Lethal%20Company-tested%20on%20v81-d6409f?style=flat-square&labelColor=1d1f24)
[![needs: BepInEx 5](https://img.shields.io/badge/needs-BepInEx%205-d6409f?style=flat-square&labelColor=1d1f24)](https://thunderstore.io/c/lethal-company/p/BepInEx/BepInExPack/)
[![works with: ShipWindows](https://img.shields.io/badge/works%20with-ShipWindows-d6409f?style=flat-square&labelColor=1d1f24)](https://thunderstore.io/c/lethal-company/p/TestAccount666/ShipWindows/)
[![works with: Wider Ship](https://img.shields.io/badge/works%20with-Wider%20Ship-d6409f?style=flat-square&labelColor=1d1f24)](https://thunderstore.io/c/lethal-company/p/mborsh/Wider_Ship_Mod/)
[![works with: 2 Story Ship](https://img.shields.io/badge/works%20with-2%20Story%20Ship-d6409f?style=flat-square&labelColor=1d1f24)](https://thunderstore.io/c/lethal-company/p/MelanieMelicious/MelanieMelicious_2_sToRy_ShIp__works_w_Wider_Ship_Mod/)
![who needs it: everyone who wants to see it](https://img.shields.io/badge/who%20needs%20it-everyone%20who%20wants%20to%20see%20it-d6409f?style=flat-square&labelColor=1d1f24)
[![licence: GPL-3.0](https://img.shields.io/badge/licence-GPL--3.0-d6409f?style=flat-square&labelColor=1d1f24)](https://github.com/9-7-8/LC_ShipPainter/blob/HEAD/LICENSE)

**Your crew lives in that ship. Make it look like home.** Ship Painter lets you repaint the Lethal Company ship right in the game:
pink walls with hearts, a wood plank floor, a starry ceiling, wainscot panels, a green hull outside, or **your own picture as
wallpaper**. Open the pause menu, click **Paint ship**, and every change shows on the ship around you as you drag the colour.
The whole crew sees the same ship, pictures included, and anyone can repaint it.

![Pink walls with hearts and a wood plank floor](https://raw.githubusercontent.com/9-7-8/LC_ShipPainter/main/docs/screenshots/hearts-planks.jpg)

## Why install it

- **Make the ship yours.** Hours of every run are spent in that grey metal box. Give it a colour scheme your crew will recognise.
- **Cute or creepy, your call.** Pastel hearts and stars, cosy wood and wainscot, or blood-red walls and dark lights.
- **Anime wallpaper, posters, memes:** drop any PNG or JPG into a folder and put it on the walls, floor, ceiling or hull.
- **Live preview.** The menu's dark background goes away while you paint, so the ship itself is the preview.
- **Everyone sees it.** One paint job for the whole lobby, pictures and all: whoever paints last repaints the ship for every player who has the mod.
- **Light on performance.** The ship is prepared once per lobby (about 50 ms); a colour change only changes a colour.

## Problems this solves

- "How do I change the colour of my ship in Lethal Company?" without a texture pack or editing files
- The ship's inside walls look the same in every game, every lobby, every video
- Wanting a custom ship interior or wallpaper (anime, a logo, a meme) on the ship walls
- Wanting matching crew colours on the ship for a stream or a friend group
- Ship colour mods that need a web page or extra libraries just to pick a colour

## What you can paint

- **Inside walls, floor, ceiling and the outside hull**, each in its own colour.
- **The six ceiling lights**, all at once or one by one.
- **The ship's parts**: doors, door buttons, desk, control panel, monitors, terminal, charger, storage closet, bunk beds, beams,
  railings and thrusters. Each part changes only on your ship: the same materials elsewhere in the game keep their colour.
- **Game's colour** puts any of them back to the game's own look.

![Every part of the ship in its own colour](https://raw.githubusercontent.com/9-7-8/LC_ShipPainter/main/docs/screenshots/parts.jpg)

## Patterns and your own pictures

On the inside walls, floor, ceiling and outside, pick a pattern with **<** and **>**, tinted by that surface's colour:
**Stripes, Pinstripes, Checks, Dots, Hearts, Stars, Wainscot, Crown moulding, Wood planks, Square tiles, Diamonds**. Choose how
big with **Size** (Huge, Large, Medium, Small). Wainscot and crown moulding always fit the wall, with the baseboard on the floor.

![Wainscot walls and a checked floor](https://raw.githubusercontent.com/9-7-8/LC_ShipPainter/main/docs/screenshots/wainscot.jpg)

**Your own wallpaper:** click **Pictures folder**, drop PNG or JPG pictures in it, and they appear in the same list. The colour
tints them too (white keeps the picture's own colours). Big pictures are shrunk to 1024 pixels so they stay quick to load and send.

![A picture as wallpaper on the walls](https://raw.githubusercontent.com/9-7-8/LC_ShipPainter/main/docs/screenshots/picture.jpg)

![The painter in the pause menu](https://raw.githubusercontent.com/9-7-8/LC_ShipPainter/main/docs/screenshots/painter.jpg)

## Outside too

Paint the hull, the railings and the thrusters, with patterns on the hull, so your ship stands out when it lands.

![The ship landed, painted green with stripes and yellow railings](https://raw.githubusercontent.com/9-7-8/LC_ShipPainter/main/docs/screenshots/outside.jpg)

## Share your paint job

**Copy code** puts your whole paint job on the clipboard as a short code (`SP1-...`); a friend clicks **Paste code** and has your
ship. Pictures travel as a fingerprint in the code, so your friend sees one only if they have the same picture file.

## Playing with friends

- **Everyone sees the same ship.** A lobby starts with the host's paint job; when anyone closes the painter with changes, their
  paint job becomes the whole lobby's, pictures included (sent to each player once, in small pieces). The last change wins.
- The painter opens on what the lobby shows now, so you change just the thing you want; only you see your edits until you
  close it. If you paint, that look becomes your own saved paint job; if you only look, your own stays as it was.
- Rather keep your own colours in other people's lobbies? Switch off `ShowHostsPaintJob` in the config (or in LethalConfig): you
  see your own, and your changes aren't sent.
- Players without the mod just see the game's ship. If the host doesn't have it, everyone sees their own.
- **Two people playing together hasn't been tested by people yet** (only by two copies of the game on one PC; see Testing). If you
  try it, please tell us how it went.

## Compatibility

- **ShipWindows**: its ship with windows is painted too, inside and out, and windows added later are picked up.
- **LethalConfig** (optional): every setting in game.
- Only the ship itself is painted: furniture bought from the store keeps its look, and nothing is hidden.
- **Wider Ship** and **2 Story Ship** (alone or together): their bigger ships are painted, patterns and pictures included. A few of
  2 Story Ship's own walls use its own material and keep their look.

## Links

- Source code: [LC_ShipPainter on GitHub](https://github.com/9-7-8/LC_ShipPainter)
- Bugs and ideas: [GitHub issues](https://github.com/9-7-8/LC_ShipPainter/issues)
- Based on [ShipColors](https://thunderstore.io/c/lethal-company/p/darmuh/ShipColors/) by darmuh (MIT), without OpenLib.

## Making a video?

**We'd love to see our mods in YouTube videos!** If you use one, please [open an issue on GitHub](https://github.com/9-7-8/LC_ShipPainter/issues/new) and leave us a comment with the link, so we can watch it.

## Testing

Tested on Lethal Company v81 by its own automated self-test with **one player** (a new save, the painter driven as a player
would, then landing on Experimentation): colours, lights, parts, patterns, pictures, share codes, and a guest's view with the
host's paint job and picture fed in locally. Then two copies of the game on one PC over LAN: the guest, with no paint job or
pictures of its own, got the host's paint job and picture; in 0.2.0, with the Core essentials mods installed, the guest's
paint job and picture reached the host and the host's reached the guest. **Not yet played by two people.**

<details><summary>Every test run (17)</summary>

| Date | Mod version | Game | Players | Other mods installed | What was done | Result |
|---|---|---|---|---|---|---|
| 2026-12-03 | 0.1.0 (before release) | v81 | 1 | none | Self-test: flat colours inside and out, lights | 14 of 14 passed |
| 2026-12-03 | 0.1.0 (before release) | v81 | 1 | none | Self-test: the painter in the pause menu | 27 of 27 passed |
| 2026-12-03 | 0.1.0 (before release) | v81 | 1 | none | Self-test: share codes, the host's paint job as a guest sees it | 41 of 41 passed |
| 2026-12-03 | 0.1.0 (before release) | v81 | 1 | none | Self-test: the ship's parts | 48 of 48 passed |
| 2026-12-03 | 0.1.0 (before release) | v81 | 1 | LethalConfig | Self-test: everything so far, outside pictures after landing | 48 of 48 passed |
| 2026-12-03 | 0.1.0 (before release) | v81 | 1 | LethalConfig | Self-test: patterns and pictures | 65 of 65 passed |
| 2026-12-03 | 0.1.0 (before release) | v81 | 1 | LethalConfig, ShipWindows and what it needs | Self-test: everything | 65 passed, but nothing showed on ShipWindows' ship (fixed; a check for it added) |
| 2026-12-03 | 0.1.0 (before release) | v81 | 1 | Same, then LethalConfig alone | Self-test: everything, with the new check | 66 of 66 passed both times |
| 2026-12-03 | 0.1.0 (before release) | v81 | 1 | LethalConfig; Wider Ship 1.4.3, then 2 Story Ship 2.2.17, then both | Self-test: everything | 65 passed, but nothing showed on their ships (fixed); then 66 of 66 with each and with both |
| 2026-12-03 | 0.1.0 (before release) | v81 | 2 (two copies on one PC, LAN) | LethalConfig | The host's paint job and picture reach a guest who has neither | Received both times; one run had two of the test runner's own steps fail (scrap drop, a moment's death), the other passed every step |
| 2026-12-04 | 0.2.0 (before release) | v81 | 1 | none | Self-test: one paint job for the whole lobby, a guest's changes sent | 73 of 73 passed |
| 2026-12-04 | 0.2.0 (before release) | v81 | 2 (two copies on one PC, LAN) | none | Host paints, guest sees it; guest paints (with its own picture), host sees it; host paints again, guest sees the host's | 9 of 9 passed, 0 differences |
| 2026-12-04 | 0.2.0 (before release) | v81 | 1 and 2 (LAN) | none | The painter opens on the lobby's look | Self-test 75 of 75 passed; LAN run 0 differences |
| 2026-12-05 | 0.2.0 (before release) | v81 | 1 | LethalConfig, Blame Finder | Self-test: the painter in the game's terminal look | 78 of 78 passed, no errors |
| 2026-12-06 | 0.2.0 (before release) | v81 | 1 | Core essentials (LethalConfig, Coroner, MoreCompany, Modpack Harmonizer, Lategame Upgrades and the rest), Blame Finder | Self-test, then new save, land, die, take off | 78 of 78 passed, every step passed, no errors from Ship Painter |
| 2026-12-06 | 0.2.0 (before release) | v81 | 2 (two copies on one PC, LAN) | Same | Guest paints with its own picture, host sees it; host paints, guest sees it | Host 7 of 7, guest 5 of 5 passed, 0 differences |
| 2026-12-03 | 0.1.0 (before release) | v81 | 1 | All our other mods (Company R&D, Suit Tailor, LazyMoons, Crew Expendable, Pegasus in a Jar, Collider Fix, Modpack Harmonizer) | Start, new save, land, die, take off | Every step passed, no errors from Ship Painter |

</details>
