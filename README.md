# Ship Painter

**Work in progress, not released.** A Lethal Company (v81) mod to paint the ship: its own colour for the inside walls, floor,
ceiling, outside and lights, and later patterns and your own pictures as wallpaper. The host's paint job is shown to everyone in the
lobby. Based on [ShipColors](https://github.com/darmuh/ShipColors) by darmuh (MIT, see [CREDITS.md](CREDITS.md)), without its
OpenLib dependency.

## What works now (0.1.0 in progress)
**The painter:** pause menu > **Paint ship** opens a panel on the left: pick Inside walls, Floor, Ceiling, Outside, Lights (all six
or one) or one of the ship's parts (doors, door buttons, desk, control panel, monitors, terminal, charger, storage closet, bunk beds
and file cabinet, beams, railings, thrusters), then a colour (square + hue bar, hex box, Random). **Game's colour** puts the game's own back; **Back** returns to the pause
menu. The menu's dark background is hidden while it's open, so the ship itself is the preview. The choices are saved to the settings
file when the panel closes. **Copy code** puts the whole paint job on the clipboard as a share code (`SP1-...`); **Paste code** makes
a code from the clipboard your paint job.

**The host's paint job for everyone:** in someone else's lobby you see the host's paint job (unless you switch `Lobby /
ShowHostsPaintJob` off, then you see your own, and only you). While a guest has the painter open they see their own paint job,
which is what everyone sees when they host. If the host doesn't have Ship Painter, guests see their own.

The same colours are settings too (the settings file or LethalConfig (each a hex code like `#FF88CC`; empty keeps the game's own; changes show at once):

| Section | Settings |
|---|---|
| Colours | `Walls` (inside walls), `Floor`, `Ceiling`, `Outside` |
| Lights | `Light1` to `Light6`: the six ceiling lights (ShipColors' order) |
| Parts | `Doors`, `DoorPanel`, `Desk`, `ControlPanel`, `Monitors`, `Terminal`, `Charger`, `Closet`, `Bunkbeds`, `Beams`, `Railings`, `Thrusters` |
| Lobby | `ShowHostsPaintJob` (on): show the host's paint job in someone else's lobby |

Only the ship itself is painted, inside and out: not furniture bought from the store, and nothing is hidden (ShipColors' generated
mode and visibility settings are left out on purpose). Next: patterns and pictures.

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

**Parts** (`Ship/Parts.cs`, the list follows ShipColors' "shared textures"): each part is some objects under
`Environment/HangarShip` (by path) and which of their materials are painted. The game shares those materials with other places (the
facility uses `BlackRubber`, `DarkSteel`...), and ShipColors' shared mode recolours them everywhere; Ship Painter gives each part its
own copy of each material instead, used by every renderer of that part (so renderers that shared a material still share one and the
ship draws as before). A part another ship mod has removed is skipped and logged. Finding the ship's surfaces and parts takes about
30 ms, once per lobby.

**Sharing:** a paint job is a share code: `SP1-` + base64url of version (1), a 32-bit mask of the painted slots (4 surfaces, 6
lights, then the parts in order; new parts only ever go at the end), then r, g, b per painted slot. Later versions add fields after these, so older versions still read the colours. Two Netcode
named messages: `ShipPainter.Ask` (a guest, when the lobby loads, asks the host) and `ShipPainter.Job` (the host's code, to that
guest, and to everyone each time the host's paint job changes: when the painter closes, or a setting changes outside it).
Nothing is sent if the code hasn't changed.

### Game methods it patches
| Method | Patch | Why |
|---|---|---|
| `StartOfRound::Start` | Postfix | The ship has loaded: set up the paint job messages, split the ship once, then paint |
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

2026-12-03, sharing: **41/41** ([selftest.txt](test-logs/2026-12-03-host-paint-job/selftest.txt)): codes read back the same,
an empty job has a code, junk isn't taken, a newer version's code still gives its colours, Copy/Paste code, and as a guest (the
host's code fed in as if received): the host's paint job shows, unpainted parts show the game's own, the guest's own shows while
painting and with the setting off. [Painter](test-logs/2026-12-03-host-paint-job/painter.png). Sending between two real players
is not tested yet (needs the 2-client test).

2026-12-03, parts: **48/48** ([selftest.txt](test-logs/2026-12-03-parts/selftest.txt)): every part is found, the doors and door
buttons take their colours, the charger's `BlackRubber` and the game's own `BlackRubber` material don't change, parts are in the
share code, Game's colour puts them back. Pictures: [every part painted](test-logs/2026-12-03-parts/parts.png),
[painter](test-logs/2026-12-03-parts/painter.png).

2026-12-03, everything so far with LethalConfig 1.4.6 installed: **48/48**
([selftest.txt](test-logs/2026-12-03-full-with-lethalconfig/selftest.txt)). Both pause-menu buttons fit
([picture](test-logs/2026-12-03-full-with-lethalconfig/pause-menu-with-lethalconfig.png)). Landed on Experimentation, the outside
green and the railings yellow, from four sides ([picture](test-logs/2026-12-03-full-with-lethalconfig/outside.png); taken by a copy
of the player's camera with the same HDRP settings). The thrusters were painted blue but are hidden under the ship in these shots.
The log's errors are the game's own (`IngamePlayerSettings.waitToLoadSettings` at the menu, `MeteorShowers.MeteorUpdate` while the
moon unloads).

Earlier probes: HDRP decals were tried first and dropped (they also paint the floor and furniture in front of a wall).

## Building
`dotnet build -c Debug` in `src/ShipPainter` (Debug includes the game probe; Release has no test code). It builds against the
game's DLLs and a profile's BepInEx; the build copies itself into a test profile only.

## Licence
GPL-3.0 ([LICENSE](LICENSE)); parts based on ShipColors are MIT ([CREDITS.md](CREDITS.md)).
