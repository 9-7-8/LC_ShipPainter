# Ship Painter

Paint your ship in Lethal Company (v81), inside and out: colours, patterns and your own pictures as wallpaper. Everyone in the lobby sees the same ship.

![Pink walls with hearts and a wood plank floor](docs/screenshots/hearts-planks.jpg)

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

![The painter in the pause menu](docs/screenshots/painter.jpg)

## What it needs
- Lethal Company v81 with BepInEx. Nothing else is required.
- **Everyone who wants to see the paint needs the mod.** Players without it see the game's ship. If the host doesn't have it, everyone sees their own paint job.
- Works with **ShipWindows**, **Wider Ship** and **2 Story Ship** (their ships are painted too), **LethalConfig**, and **ShipInventory Updated** (its chute can be painted).

## Settings
Everything the painter does is also a setting, in the BepInEx config file or in LethalConfig in game. One more matters:
- `ShowHostsPaintJob` (on): in someone else's lobby, show the lobby's paint job. Turn it off to see your own. Your changes are then not sent.

## Install
Download the zip from [Releases](https://github.com/9-7-8/LC_ShipPainter/releases) and import it into your mod manager, or unzip it into your profile folder. It is not on Thunderstore.

## Known limits
- Only the ship itself is painted. Furniture bought from the store keeps its look, and nothing is hidden.
- Patterns and pictures go on the four big surfaces, not on the parts.
- A share code names a picture by a fingerprint, so a friend who pastes your code sees the picture only if they have the same file. In a lobby, pictures are sent for you.
- Pictures are shrunk to at most 1024 pixels on the longer side.
- A few of 2 Story Ship's own walls keep their look.

## Testing
Tested with its own automated in-game self-test with one player, and with two copies of the game over LAN on one PC. The paint job kept in the save has only been tested with one player. Not yet played with a second player. Want to help? Download [how to test](test-logs/HOW-TO-TEST.html) and open it in a browser.

## Licence and credits
GPL-3.0 ([LICENSE](LICENSE)); parts based on ShipColors are MIT ([CREDITS.md](CREDITS.md)). Based on [ShipColors](https://github.com/darmuh/ShipColors) by darmuh (MIT, see [CREDITS.md](CREDITS.md)), without its OpenLib dependency.

Developers: how it works, the patched game methods, the API and the test runs are in [DEVELOPERS.md](DEVELOPERS.md).
