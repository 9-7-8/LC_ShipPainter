# Ship Painter

**Work in progress, not released.** A Lethal Company (v81) mod to paint the ship: its own colour for the inside walls, floor,
ceiling, outside and lights, and later patterns and your own pictures as wallpaper. The host's paint job is shown to everyone in the
lobby. Based on [ShipColors](https://github.com/darmuh/ShipColors) by darmuh (MIT, see [CREDITS.md](CREDITS.md)), without its
OpenLib dependency.

## What works now (0.1.0 in progress)
Colours, set in the settings file or LethalConfig (each a hex code like `#FF88CC`; empty keeps the game's own; changes show at once):

| Section | Settings |
|---|---|
| Colours | `Walls` (inside walls), `Floor`, `Ceiling`, `Outside` |
| Lights | `Light1` to `Light6`: the six ceiling lights (ShipColors' order) |

For now these are each player's own. Next: the in-game painter, the host's paint job for everyone, the rest of ShipColors'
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

### Game methods it patches
| Method | Patch | Why |
|---|---|---|
| `StartOfRound::Start` | Postfix | The ship has loaded: split it once, then paint |

## Testing
Debug build, `--sp-probe`, driven by the Modpack Builder smoke test (new save, orbit, land). 2026-12-03: **14/14 checks passed**
([selftest.txt](test-logs/2026-12-03-flat-colours/selftest.txt)): every surface gets a piece, colours apply, empty and wrong values
give the game's colour back, a hex code works without `#`, the support beams (same game material, not ours) keep their colour,
light colours apply, still painted after landing. Pictures: [the game's look](test-logs/2026-12-03-flat-colours/inside-game.png),
[painted](test-logs/2026-12-03-flat-colours/inside-painted.png), [outside](test-logs/2026-12-03-flat-colours/outside-green.png).
Painting again takes 0.2 ms; the split happens once per lobby. Not tested yet: two players, other ship mods (ShipWindows, Wider
Ship, 2 Story Ship), people playing.

Earlier probes: HDRP decals were tried first and dropped (they also paint the floor and furniture in front of a wall).

## Building
`dotnet build -c Debug` in `src/ShipPainter` (Debug includes the game probe; Release has no test code). It builds against the
game's DLLs and a profile's BepInEx; the build copies itself into a test profile only.

## Licence
GPL-3.0 ([LICENSE](LICENSE)); parts based on ShipColors are MIT ([CREDITS.md](CREDITS.md)).
