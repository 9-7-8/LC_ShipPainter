# Ship Painter

**Work in progress, not released.** A Lethal Company (v81) mod to paint the ship: its own colour for the inside walls, floor,
ceiling, outside and lights, and later patterns and your own pictures as wallpaper. The host's paint job is shown to everyone in the
lobby. Based on [ShipColors](https://github.com/darmuh/ShipColors) by darmuh (MIT, see [CREDITS.md](CREDITS.md)), without its
OpenLib dependency.

## What works now (0.1.0 in progress)
**The painter:** pause menu > **Paint ship** opens a panel on the left: pick Inside walls, Floor, Ceiling, Outside or Lights (all six
or one), then a colour (square + hue bar, hex box, Random). **Game's colour** puts the game's own back; **Back** returns to the pause
menu. The menu's dark background is hidden while it's open, so the ship itself is the preview. The choices are saved to the settings
file when the panel closes.

The same colours are settings too (the settings file or LethalConfig (each a hex code like `#FF88CC`; empty keeps the game's own; changes show at once):

| Section | Settings |
|---|---|
| Colours | `Walls` (inside walls), `Floor`, `Ceiling`, `Outside` |
| Lights | `Light1` to `Light6`: the six ceiling lights (ShipColors' order) |

For now these are each player's own. Next: the host's paint job for everyone, the rest of ShipColors'
parts (doors, desk, lockers...), then patterns and pictures.

## How it works
The ship's walls can't simply be recoloured: one mesh (`Environment/HangarShip/ShipInside`) is both the inside and the outside,
and its materials (`HangarShipRoomMetal`, `HangarShipFloor`, `HangarShipHull`) are shared with other parts of the ship. So once
each time the ship loads (`StartOfRound.Start`, postfix), Ship Painter makes a copy of `ShipInside`'s and `ShipHull`'s meshes with
the triangles of those materials split into one piece per surface, each with its own copy of the game's material:
- **inside** = the triangle's middle is in the ship's inner room (`ShipInnerRoomBoundsTrigger`'s bounds, grown 0.4 m) and it
  faces the room's centre; then **floor** (facing up), **ceiling** (facing down) or **walls**;
- everything else is the **outside**.

The copy replaces the mesh in the renderer's `MeshFilter` (colliders keep the game's mesh). Nothing is drawn twice or on top of
anything, so it costs no more to draw than the game's own ship. A colour change only sets a material's colour (the game's
texture stays, tinted). Lights: `Light.color` of `ShipElectricLights/Area Light (3,4,5,9,8,7)`, as in ShipColors.

The painter's button is a copy of the pause menu's Quit button put just above it, with the buttons above moved up one place (the
same way LethalConfig adds its button, so both fit). While it's open, `BepInEx`'s `SaveOnConfigSet` is off, so dragging the colour
doesn't write the file many times a second; closing saves once.

### Game methods it patches
| Method | Patch | Why |
|---|---|---|
| `StartOfRound::Start` | Postfix | The ship has loaded: split it once, then paint |
| `QuickMenuManager::Start` | Postfix | Add the Paint ship button and build the painter panel |
| `QuickMenuManager::CloseQuickMenuPanels` | Postfix | The pause menu went back to its main page or closed: close the painter (and save) |

## Testing
Debug build, `--sp-probe`, driven by the Modpack Builder smoke test (new save, orbit, land). 2026-12-03: **14/14 checks passed**
([selftest.txt](test-logs/2026-12-03-flat-colours/selftest.txt)): every surface gets a piece, colours apply, empty and wrong values
give the game's colour back, a hex code works without `#`, the support beams (same game material, not ours) keep their colour,
light colours apply, still painted after landing. Pictures: [the game's look](test-logs/2026-12-03-flat-colours/inside-game.png),
[painted](test-logs/2026-12-03-flat-colours/inside-painted.png), [outside](test-logs/2026-12-03-flat-colours/outside-green.png).
Painting again takes 0.2 ms; the split happens once per lobby. Not tested yet: two players, other ship mods (ShipWindows, Wider
Ship, 2 Story Ship), people playing.

2026-12-03, the painter: **27/27** ([selftest.txt](test-logs/2026-12-03-painter-screen/selftest.txt)): the button is in the pause
menu above Quit with no two buttons in one place, opens the painter and hides the menu's buttons, colours apply, the file isn't
written while painting and is on closing, Lights / All and one light, Back and closing the menu close it. 30 colour changes (a drag)
took 0.8 ms. Pictures: [pause menu](test-logs/2026-12-03-painter-screen/pause-menu.png),
[painter](test-logs/2026-12-03-painter-screen/painter.png).

Earlier probes: HDRP decals were tried first and dropped (they also paint the floor and furniture in front of a wall).

## Building
`dotnet build -c Debug` in `src/ShipPainter` (Debug includes the game probe; Release has no test code). It builds against the
game's DLLs and a profile's BepInEx; the build copies itself into a test profile only.

## Licence
GPL-3.0 ([LICENSE](LICENSE)); parts based on ShipColors are MIT ([CREDITS.md](CREDITS.md)).
