# Ship Painter: paint your Lethal Company ship, inside and out, with colours, wallpaper and your own pictures

![Lethal Company: tested on v81](https://img.shields.io/badge/Lethal%20Company-tested%20on%20v81-d6409f?style=flat-square&labelColor=1d1f24)
[![needs: BepInEx 5](https://img.shields.io/badge/needs-BepInEx%205-d6409f?style=flat-square&labelColor=1d1f24)](https://thunderstore.io/c/lethal-company/p/BepInEx/BepInExPack/)
[![works with: ShipWindows](https://img.shields.io/badge/works%20with-ShipWindows-d6409f?style=flat-square&labelColor=1d1f24)](https://thunderstore.io/c/lethal-company/p/TestAccount666/ShipWindows/)
[![works with: Wider Ship](https://img.shields.io/badge/works%20with-Wider%20Ship-d6409f?style=flat-square&labelColor=1d1f24)](https://thunderstore.io/c/lethal-company/p/mborsh/Wider_Ship_Mod/)
[![works with: 2 Story Ship](https://img.shields.io/badge/works%20with-2%20Story%20Ship-d6409f?style=flat-square&labelColor=1d1f24)](https://thunderstore.io/c/lethal-company/p/MelanieMelicious/MelanieMelicious_2_sToRy_ShIp__works_w_Wider_Ship_Mod/)
![who needs it: everyone who wants to see it](https://img.shields.io/badge/who%20needs%20it-everyone%20who%20wants%20to%20see%20it-d6409f?style=flat-square&labelColor=1d1f24)
[![licence: GPL-3.0](https://img.shields.io/badge/licence-GPL--3.0-d6409f?style=flat-square&labelColor=1d1f24)](https://github.com/9-7-8/LC_ShipPainter/blob/HEAD/LICENSE)

**Your crew lives in that ship. Make it look like home.** Ship Painter lets you repaint the Lethal Company ship in the game: pink walls with hearts, a wood plank floor, a starry ceiling, wainscot panels, a green hull outside, or **your own picture as wallpaper**. Open the pause menu, click **Paint ship**, and every change shows on the ship around you as you drag the colour. The whole crew sees the same ship, and anyone can repaint it.

![Pink walls with hearts and a wood plank floor](https://raw.githubusercontent.com/9-7-8/LC_ShipPainter/main/docs/screenshots/hearts-planks.jpg)

## Problems this solves
- "How do I change the colour of my ship in Lethal Company?" without a texture pack or editing files
- The ship's inside walls look the same in every game, every lobby, every video
- Wanting a custom ship interior or wallpaper (anime, a logo, a meme) on the ship walls
- Wanting matching crew colours on the ship for a stream or a friend group
- Ship colour mods that need a web page or extra libraries to pick a colour

## What you get
- **Paint from the pause menu.** Click **Paint ship**, pick a surface, drag the colour. The ship around you is the preview.
- **Inside walls, floor, ceiling and the outside hull**, each in its own colour.
- **The six ceiling lights**, all at once or one by one.
- **The ship's parts**: doors, door buttons, desk, control panel, monitors, terminal, charger, storage closet, bunk beds, beams, railings and thrusters.
- **Patterns** on the walls, floor, ceiling and hull, tinted by the colour: Stripes, Pinstripes, Checks, Dots, Hearts, Stars, Wainscot, Crown moulding, Wood planks, Square tiles, Diamonds. Four sizes.
- **Your own pictures as wallpaper.** Click **Pictures folder**, drop PNG or JPG files in it, and they appear in the pattern list.
- **Everyone sees the same ship**, pictures included. Whoever paints last repaints it for the whole lobby.
- **Each save has its own paint job.** A new save starts with the game's own look. Getting fired puts the game's look back.
- **Share codes**: **Copy code** gives a short code (`SP1-...`), and a friend's **Paste code** gives them your ship.
- **Game's colour** puts anything back to the game's own look.

![Every part of the ship in its own colour](https://raw.githubusercontent.com/9-7-8/LC_ShipPainter/main/docs/screenshots/parts.jpg)

![Wainscot walls and a checked floor](https://raw.githubusercontent.com/9-7-8/LC_ShipPainter/main/docs/screenshots/wainscot.jpg)

![A picture as wallpaper on the walls](https://raw.githubusercontent.com/9-7-8/LC_ShipPainter/main/docs/screenshots/picture.jpg)

![The ship landed, painted green with stripes and yellow railings](https://raw.githubusercontent.com/9-7-8/LC_ShipPainter/main/docs/screenshots/outside.jpg)

## What it needs
- Lethal Company v81 and BepInEx. Nothing else is required.
- **Everyone who wants to see the paint needs the mod.** Players without it see the game's ship. If the host doesn't have it, everyone sees their own paint job.
- Works with **ShipWindows**, **Wider Ship** and **2 Story Ship** (their ships are painted too), **LethalConfig**, and **ShipInventory Updated** (its chute can be painted).

## Settings
Everything the painter does is also a setting, in the BepInEx config file or in LethalConfig in game. Rather keep your own colours in other people's lobbies? Switch off `ShowHostsPaintJob`: you see your own, and your changes aren't sent.

## Known limits
- Only the ship itself is painted. Furniture bought from the store keeps its look, and nothing is hidden.
- Patterns and pictures go on the four big surfaces, not on the parts.
- A share code names a picture by a fingerprint, so a friend who pastes your code sees the picture only if they have the same file. In a lobby, pictures are sent for you.
- Pictures are shrunk to at most 1024 pixels on the longer side.
- A few of 2 Story Ship's own walls keep their look.

## Links
- Source code and developer notes: [LC_ShipPainter on GitHub](https://github.com/9-7-8/LC_ShipPainter)
- Bugs and ideas: [GitHub issues](https://github.com/9-7-8/LC_ShipPainter/issues)
- Based on [ShipColors](https://thunderstore.io/c/lethal-company/p/darmuh/ShipColors/) by darmuh (MIT), without OpenLib.

## Making a video?
**We'd love to see our mods in YouTube videos.** If you use one, please [open an issue on GitHub](https://github.com/9-7-8/LC_ShipPainter/issues/new) and leave us a comment with the link, so we can watch it.

## Testing
Tested on Lethal Company v81 with its own automated self-test with one player, and with two copies of the game over LAN on one PC: each side's paint job and picture reached the other. The paint job kept in the save has only been tested with one player. Not yet played with a second player: if you try it, please tell us how it went.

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

## Licence and credits
GPL-3.0. Based on [ShipColors](https://github.com/darmuh/ShipColors) 0.3.4 by darmuh, under the MIT licence; the notice is in CREDITS.md.
