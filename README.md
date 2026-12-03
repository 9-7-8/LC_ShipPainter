# Ship Painter

**Work in progress, not released.** A Lethal Company (v81) mod to paint the ship: its own colour for the inside walls, floor,
ceiling and outside, and later patterns and your own pictures as wallpaper. The host's paint job is shown to everyone in the
lobby. Based on [ShipColors](https://github.com/darmuh/ShipColors) by darmuh (MIT, see [CREDITS.md](CREDITS.md)), without its
OpenLib dependency.

## How it works (so far)
The ship's walls can't simply be recoloured: one mesh (`Environment/HangarShip/ShipInside`) is both the inside and the outside,
and its materials are shared with other parts of the ship. Its texture coordinates are packed and repeated, so a picture can't
be laid on them either. Instead, Ship Painter builds **overlays**: copies of the ship's own triangles (`ShipInside` and
`ShipHull`, materials HangarShipRoomMetal, HangarShipFloor and HangarShipHull), sorted into inside walls, floor, ceiling and
outside, raised 4 mm off the surface, each with its own material and its own texture coordinates in metres. Furniture and
everything else in the ship are left alone. The overlays are made once each time the ship loads; changing a colour only
changes a material's colour.

## Status
- 2026-12-03: game probes (Debug build, `--sp-probe`) showed overlays work for the inside walls, floor and ceiling. The outside
  still needs checking. HDRP decals were tried first and dropped: they also paint the floor and furniture in front of a wall.
- Next: flat colours for every surface, then the in-game painter, the host's paint job sent to everyone, then patterns and pictures.

## Building
`dotnet build -c Debug` in `src/ShipPainter` (Debug includes the game probe; Release has no test code). It builds against the
game's DLLs and a profile's BepInEx; the build copies itself into a test profile only.

## Licence
GPL-3.0 ([LICENSE](LICENSE)); parts based on ShipColors are MIT ([CREDITS.md](CREDITS.md)).
