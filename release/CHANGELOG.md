# Changelog

## 0.3.2 (2026-12-25, not released)
- Code clean-up; no change in behaviour.

## 0.3.1 (2026-12-24, not released)
- Starts a little faster in big modpacks: ShipInventory's chute is looked up in ShipInventory itself, not by searching every
  installed mod. Ship Painter now always loads after ShipInventory when both are installed, so the chute is found whatever
  the mods' load order. Nothing looks different.

## 0.3.0 (2026-12-12, GitHub pre-release)
- Each save has its own paint job: a new save starts with the game's own look, a save you painted is painted again when you host it,
  and getting fired puts the game's look back. Saves from before keep your current paint.
- A public API (`ShipPainter.Api`): read or apply the paint job as a share code, read a surface's colour, hear repaints.
- ShipInventory's chute can be painted (a new part, when ShipInventory is installed). Share codes with it still read in 0.2.0.

## 0.2.0 (2026-12-06, GitHub pre-release)
- One paint job for the whole lobby: anyone, host or guest, can repaint the ship for everyone (the last change wins), pictures
  included. A guest's pictures go to the host and on to the others.
- The painter opens on what the lobby shows now, so a small change only changes that one thing. Painting makes that look your own
  (pictures someone else sent are kept in your Pictures folder); closing without painting keeps your own settings.
- A guest who joined while the host had the painter open now always gets the host's finished paint job.
- The painter screen follows the game's look: terminal font in capitals, orange on an opaque black panel (the HUD no longer
  shows through it); the pattern size box is hidden when there's no pattern.

## 0.1.0 (2026-12-03, GitHub pre-release)
- Paint the ship from the pause menu (Paint ship): inside walls, floor, ceiling, outside, the six ceiling lights, and the ship's
  parts (doors, door buttons, desk, control panel, monitors, terminal, charger, storage closet, bunk beds, beams, railings,
  thrusters).
- Patterns on the walls, floor, ceiling and outside, tinted by the colour: Stripes, Pinstripes, Checks, Dots, Hearts, Stars,
  Wainscot, Crown moulding, Wood planks, Square tiles, Diamonds; four sizes.
- Your own PNG or JPG pictures as wallpaper (BepInEx/config/ShipPainter/Pictures).
- The host's paint job, pictures included, is shown to everyone (can be switched off per player).
- Share codes: Copy code and Paste code.
- Works with ShipWindows, Wider Ship and 2 Story Ship. Settings in LethalConfig.
