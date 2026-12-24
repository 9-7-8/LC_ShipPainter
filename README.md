# Ship Painter

**[0.2.0 is a GitHub pre-release](https://github.com/9-7-8/LC_ShipPainter/releases/tag/v0.2.0)** (2026-12-06; tested by two copies of the game over LAN, not yet played by two people, not on Thunderstore). A Lethal Company (v81) mod to paint the ship: its own colour for the inside walls, floor,
ceiling, outside, lights and parts, and patterns or your own pictures as wallpaper, tinted by the colour. Everyone in the lobby
sees the same ship: whoever paints last changes it for everyone. Based on [ShipColors](https://github.com/darmuh/ShipColors) by darmuh (MIT, see [CREDITS.md](CREDITS.md)), without its
OpenLib dependency.

## What it does (0.2.0)
**The painter:** pause menu > **Paint ship** opens a panel on the left: pick Inside walls, Floor, Ceiling, Outside, Lights (all six
or one) or one of the ship's parts (doors, door buttons, desk, control panel, monitors, terminal, charger, storage closet, bunk beds
and file cabinet, beams, railings, thrusters), then a colour (square + hue bar, hex box, Random). **Game's colour** puts the game's own back; **Back** returns to the pause
menu. The menu's dark background is hidden while it's open, so the ship itself is the preview. The choices are saved to the settings
file when the panel closes. **Copy code** puts the whole paint job on the clipboard as a share code (`SP1-...`); **Paste code** makes
a code from the clipboard your paint job.

**Patterns and pictures:** for the inside walls, floor, ceiling and outside, the row under the list picks a pattern with **<** and
**>** (no pattern, Stripes, Pinstripes, Checks, Dots, Hearts, Stars, Wainscot, Crown moulding, Wood planks, Square tiles, Diamonds,
then your own pictures) and its **Size** (Huge, Large, Medium, Small: once, twice, 4 or 8 times up a wall's height; Wainscot and
Crown moulding always fit the wall's height, with the baseboard on the floor). The surface's colour tints it: white parts show the
full colour, grey parts a darker shade. **Pictures folder** opens `BepInEx/config/ShipPainter/Pictures`: any PNG or JPG put there
shows up in the list (anime wallpaper, a poster...). Pictures are shrunk to at most 1024 pixels on the longer side. **Pictures
are sent to the other players** (only the ones the lobby's paint job uses, only to players who don't have them). A share code names a
picture by a hash, so a friend pasting your code sees it only if they have the same file.

**One paint job for the whole lobby** (her call, 2026-12-04: "everyone sees the same thing"): a lobby starts with the host's
paint job. Whoever changes their paint job (closes the painter with changes, or changes a setting outside it) makes it the lobby's,
for everyone, host or guest; the last change wins. The painter opens on what the lobby shows now (her pick, 2026-12-04), so a small
change only changes that one thing; while it is open only that player sees their edits. Painting from the lobby's look makes it that
player's own paint job (a picture someone else sent is kept in their Pictures folder as `lobby-HASH.jpg`, byte for byte, so its hash
stays the same); closing the painter without painting puts their own settings back. Otherwise the lobby's paint job is never saved
into anyone's settings, and the host's lobby starts from the host's own again next time. A guest who switches `Lobby / ShowHostsPaintJob` off sees their own, and only they see it (their changes
aren't sent). If the host doesn't have Ship Painter, everyone sees their own.

The same colours are settings too (the settings file or LethalConfig (each a hex code like `#FF88CC`; empty keeps the game's own; changes show at once):

| Section | Settings |
|---|---|
| Colours | `Walls` (inside walls), `Floor`, `Ceiling`, `Outside` |
| Lights | `Light1` to `Light6`: the six ceiling lights (ShipColors' order) |
| Parts | `Doors`, `DoorPanel`, `Desk`, `ControlPanel`, `Monitors`, `Terminal`, `Charger`, `Closet`, `Bunkbeds`, `Beams`, `Railings`, `Thrusters`, `ShipInventoryChute` |
| Patterns | `Walls`, `Floor`, `Ceiling`, `Outside`: a pattern name (`Hearts`) or `picture:FILE.png`; empty: the game's own texture. `WallsSize` etc.: Huge, Large, Medium, Small |
| Lobby | `ShowHostsPaintJob` (on): in someone else's lobby, show (and paint) the lobby's paint job |

Only the ship itself is painted, inside and out: not furniture bought from the store, and nothing is hidden (ShipColors' generated
mode and visibility settings are left out on purpose). Patterns and pictures go on the four big surfaces, not on the parts.

**Each save has its own paint job** (since 0.3.0; QUEUE 5io, her ask 2026-12-11): the host's paint job is kept in the save file
(key `ShipPainter_PaintJob`) every time the game saves. Hosting a save that has one paints the ship as it was saved; a **new save
starts with the game's own look**. A save played before this version keeps the paint the host has now, which is then saved into it.
**Getting fired** (the game resets the save) puts the game's own look back, like the ship's furniture. Guests' own settings never
change; they see the lobby's paint job as before. Challenge moon saves are never written to.

**ShipInventory's chute** (since 0.3.0; QUEUE 5im): with ShipInventory (Updated) installed, the painter's last part row
**ShipInventory chute** (setting `Parts / ShipInventoryChute`) tints the chute once it's bought. Without ShipInventory the row does
nothing. A share code with a chute colour still reads in 0.2.0 (it gets everything but the chute): the chute's colour goes in a new
block after the patterns.

**Other ship mods:** works with ShipWindows, Wider Ship and 2 Story Ship (see How it works).

## How it works
The ship's walls can't simply be recoloured: one mesh (`Environment/HangarShip/ShipInside`) is both the inside and the outside,
and its materials (`HangarShipRoomMetal`, `HangarShipFloor`, `HangarShipHull`) are shared with other parts of the ship. So once
each time the ship loads (`StartOfRound.Start`, postfix), Ship Painter makes a copy of `ShipInside`'s and `ShipHull`'s meshes with
the triangles of those materials split into one piece per surface, each with its own copy of the game's material:
- **inside** = the triangle's middle is in the ship's inner room (`ShipInnerRoomBoundsTrigger`'s bounds, grown 0.4 m) and it
  faces the room's centre; then **floor** (facing up), **ceiling** (facing down) or **walls**;
- everything else is the **outside**.

The same is done for every mesh another mod puts inside `ShipInside`: [ShipWindows](https://thunderstore.io/c/lethal-company/p/TestAccount666/ShipWindows/)
hides `ShipInside` and puts its own ship with holes for the windows there (`DecapitatedShip`, with materials of the same names),
and adds each window's frame when one is bought; after a ship reset it builds them again. A quick look once a second (the
renderers under `ShipInside` and the other ships below, none of them read) splits anything new and drops what was destroyed.

Other mods build their own ship next to `ShipInside` and hide it: [Wider Ship](https://thunderstore.io/c/lethal-company/p/mborsh/Wider_Ship_Mod/)
(`ShipLeft`, `ShipRight` or `ShipBoth`, and its inner walls `wall_left` and `wall_right`) and
[2 Story Ship](https://thunderstore.io/c/lethal-company/p/MelanieMelicious/MelanieMelicious_2_sToRy_ShIp__works_w_Wider_Ship_Mod/)
(`MelanieShip`). Their models use the game's own wall, floor and hull materials, so the meshes under those names are split the same
way. Wider Ship's meshes live only on the graphics card (not readable), so `MeshReader` reads their vertex and index buffers back
once (`Mesh.GetVertexBuffer`, `GetIndexBuffer`) and splits that copy.

Every piece uses one floor height and one wall height, so wall patterns line up across them: `ShipInside`'s, measured, when they look
like the game's ship (walls 3 to 5 m high); otherwise the game's own (floor 0.304 m up, walls 3.93 m), because 2 Story Ship also
moves the room's bounds and `ShipInside` then measures wrong.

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

**Patterns and pictures** (`Ship/Splitter.cs`, `Ship/Patterns.cs`, `Ship/Pictures.cs`): the game's wall UVs are packed and tiled
14 times, so a picture can't be laid on them. When the meshes are copied, every painted triangle gets its own three vertices, and
with them a second set of UVs worked out once: flat, in metres, relative to the ship (walls: across to the viewer's right and up
from the floor; floors and ceilings: from above). A surface with a pattern swaps its vertices to those UVs (one upload of the UV
list) and its material copy gets the pattern as `_BaseColorMap`, with the tiling set from the size and the walls' height (3.93 m,
measured from the floor and ceiling triangles), `_NormalMap`, `_MaskMap` and `_DetailMap` cleared and a matt, non-metal finish
(the game's metal bumps would show through the wallpaper otherwise). Taking the pattern off puts the game's UVs, maps and values
back. Built-in patterns are grey pictures drawn in code the first time they're used (256 px, 2x2 samples per pixel, mipmapped):
the material colour tints them. Pictures are read, shrunk (a GPU blit) and stored as a JPG (quality 88) once; the GPU copy of a
picture no longer on the ship is freed (the JPG stays).

**Sharing:** a paint job is a share code: `SP1-` + base64url of version (2), a 32-bit mask of the painted slots (4 surfaces, 6
lights, then the parts in order; new parts only ever go at the end), then r, g, b per painted slot; then for each of the 4 surfaces the pattern (0 none, a pattern number, 255 a picture), and if
there is one its size, and for a picture the first 16 bytes of the SHA-256 of its JPG. Later versions add fields after these, so
older versions still read what they know. Three Netcode
named messages (`HostPaint`): the host keeps the lobby's code (its own paint job when the lobby starts) and who painted it.
`ShipPainter.Ask`: a guest, when the lobby loads, asks the host; `ShipPainter.Job`: the lobby's code, from the host to that guest,
and to every guest whose copy differs each time the lobby's paint job changes (the host remembers the code each guest last got);
`ShipPainter.Mine`: a guest's own code, to the host, when that guest changes their paint job (the painter closed with changes, or
a setting changed outside it; not when only `ShowHostsPaintJob` changes). The host makes it the lobby's and sends it on; the guest
shows it straight away. The host's own change (the same two ways) also becomes the lobby's. Pictures (`PictureShare`): a player who
doesn't have a picture the lobby's job names sends `ShipPainter.PicWant` (its hash) once: a guest to the host; the host to the guest
who painted it. The host answers with any picture it has (its own or one it got); if it doesn't have it yet it asks the painter
first and passes it on when it arrives. A guest answers only the host, and only with its own pictures. The JPG goes as
`ShipPainter.Pic` pieces of 4000 bytes, 4 per frame (`ReliableFragmentedSequenced`); the receiver puts the pieces together (at most
3 MB, only pictures it asked for) and shows it only if the hash matches.

### Public API (since 0.3.0)
`ShipPainter.Api` (static, main thread; best effort stability before 1.0):
- `string CurrentCode`: the paint job the ship shows now, as a share code (the lobby's if this player sees it, else their own).
- `bool Apply(string code)`: makes a share code this player's paint job, as Paste code does (it becomes the lobby's for everyone);
  false if the code can't be read.
- `Color ColourOf(ShipSurface surface)`: Walls, Floor, Ceiling or Outside as shown now.
- `event Action Repainted`: after each repaint (a listener that throws is logged and skipped).
Tested 2026-12-12 in the Debug self-test: all five API checks passed, 91/91 in all ([logs](test-logs/2026-12-12-api)).

### Game methods it patches
| Method | Patch | Why |
|---|---|---|
| `StartOfRound::Start` | Postfix | The ship has loaded: set up the paint job messages, split the ship once, then paint |
| `QuickMenuManager::Start` | Postfix | Add the Paint ship button and build the painter panel |
| `QuickMenuManager::CloseQuickMenuPanels` | Postfix | The pause menu went back to its main page or closed: close the painter (and save) |
| `GameNetworkManager::SaveGame` | Postfix | Host: keep the lobby's paint job in the save file |
| `GameNetworkManager::ResetSavedGameValues` | Postfix | Host, fired: remove the save's paint job and go back to the game's own look |
| `ShipInventoryUpdated.Scripts.ChuteRetrieve::Awake` (only if installed) | Postfix | The chute appeared: give it its own material copies and paint it |

The chute's class is found without `AccessTools.TypeByName` (0.3.1): ShipInventory (`org.lethalcompanymodding.shipinventoryupdated`)
is a soft `BepInDependency`, so it loads first, and `ChutePaint.Prepare` asks its plugin's own assembly
(`Chainloader.PluginInfos[guid].Instance.GetType().Assembly.GetType(...)`). `TypeByName` walks every type of every loaded mod,
which takes seconds in a big pack.

## Testing
**Help test it with two players:** [how to test](test-logs/HOW-TO-TEST.html) (download it and open it in a browser) gives the mods to install, who does what, and where to send the logs.

Debug build, `--sp-probe`, driven by the Modpack Builder smoke test (new save, orbit, land). 2026-12-03: **14/14 checks passed**
([selftest.txt](test-logs/2026-12-03-flat-colours/selftest.txt)): every surface gets a piece, colours apply, empty and wrong values
give the game's colour back, a hex code works without `#`, the support beams (same game material, not ours) keep their colour,
light colours apply, still painted after landing. Pictures: [the game's look](test-logs/2026-12-03-flat-colours/inside-game.png),
[painted](test-logs/2026-12-03-flat-colours/inside-painted.png), [outside](test-logs/2026-12-03-flat-colours/outside-green.png).
Painting again takes 0.2 ms; the split happens once per lobby. Not tested yet: two players, other ship mods (ShipWindows, Wider
Ship, 2 Story Ship), people playing. (ShipWindows: tested later, see below.)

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

2026-12-03, patterns and pictures: **66/66** ([selftest.txt](test-logs/2026-12-03-patterns-and-pictures/selftest.txt)).
Hearts on the walls, wood planks on the floor, stars on the ceiling ([picture](test-logs/2026-12-03-patterns-and-pictures/patterns-hearts-planks.png));
wainscot and checks ([picture](test-logs/2026-12-03-patterns-and-pictures/patterns-wainscot-checks.png)); a 1600x900 test picture
shrunk to 1024x576 on the walls, Huge ([picture](test-logs/2026-12-03-patterns-and-pictures/picture-on-walls.png)); stripes on the
outside after landing ([picture](test-logs/2026-12-03-patterns-and-pictures/outside-stripes.png)); the painter's pattern row
([picture](test-logs/2026-12-03-patterns-and-pictures/painter-pattern-row.png)). Also checked: the colour stays as a tint, the UVs
swap and swap back, the normal map goes off and comes back, the game's own texture comes back, codes with patterns and a picture
read back, pasting finds the picture in the folder by its hash, and as a guest: the floor pattern shows at once and the picture
after it arrives in pieces (9 pieces, 33 KB, through the same code a guest runs, fed locally). Times: the first pattern 28 ms (drawn
once), each pattern after that about 3 ms, reading and shrinking the picture 52 ms (once). Outside the painter each change also
writes the settings file (BepInEx's own saving), which is most of those times; inside the painter a colour drag stays about 1.7 ms
for 30 changes. Not tested yet: sending a picture between two real players (the 2-client test).

2026-12-03, with ShipWindows 2.11.1 (and its dependencies, copied into the test profile; all windows set to always unlocked):
**66/66** ([selftest.txt](test-logs/2026-12-03-with-shipwindows/selftest.txt), [what was split](test-logs/2026-12-03-with-shipwindows/split-log.txt)).
The first run showed the problem: the checks passed but nothing showed, because ShipWindows had hidden the painted `ShipInside`.
A new check now looks at what is actually drawn ("every visible wall model in the ship is painted": 6 of ShipWindows' models
with it, `ShipInside` alone without). Pictures: [wainscot and checks inside](test-logs/2026-12-03-with-shipwindows/inside-wainscot.png),
[picture](test-logs/2026-12-03-with-shipwindows/inside-picture.png), [outside](test-logs/2026-12-03-with-shipwindows/outside.png).
Setting up the ship takes about 110 ms once per lobby with it (11 meshes), 51 ms without. Not tested: buying a window in a game
(the once-a-second look should pick it up). Wider Ship and 2 Story Ship: tested later, see below.

2026-12-03, with [Wider Ship](https://thunderstore.io/c/lethal-company/p/mborsh/Wider_Ship_Mod/) 1.4.3 (its default: wider on
both sides; with Matty's Fixes, MonkeyInjectionLibrary and VertexLibrary), with
[2 Story Ship](https://thunderstore.io/c/lethal-company/p/MelanieMelicious/MelanieMelicious_2_sToRy_ShIp__works_w_Wider_Ship_Mod/)
2.2.17, and with both: **66/66** each ([logs and pictures](test-logs/2026-12-03-wider-ship-2-story-ship)). The first runs also
passed 65 checks but failed the "what's actually drawn" check: nothing showed, because both build their own ship next to
`ShipInside`. Fixed as described above. Then: Wider Ship's 6 visible models painted (its meshes read back from the graphics card;
setting up the ship 102 ms once per lobby), 2 Story Ship's 9 (62 ms), both together 10 (70 ms). The game's own ship again
afterwards: 66/66, 53 ms. Some of 2 Story Ship's walls use a material of its own (light grey) and keep their look.
A ship reset or buying a window with these mods wasn't tried.

2026-12-03, two copies of the game over LAN on one PC (the Modpack Builder's `lan.py`; the Release package, no test code): the
host had white walls with a 1600x900 test picture (Huge), pink hearts on the floor, a blue ceiling, a green outside and a red light;
the client had no settings and no Pictures folder of its own. Both runs: the client logged "Showing the host's paint job", asked for
the picture by its hash and got it (45 KB after shrinking); the host logged sending it. Run 2: every step passed, 0 differences
between the two sides ([run 2](test-logs/2026-12-03-automated-2client-lan/run2)). Run 1 had the same paint job and picture lines,
but two of the runner's own steps failed (the host's dropped scrap not counted as in the ship, and the client seeing the host dead
for a moment; [run 1](test-logs/2026-12-03-automated-2client-lan/run1)). Ship Painter changes only the meshes that are drawn, never
colliders or players, and run 2 with nothing changed passed, so this looks like the runner's timing. What the client's ship looked
like wasn't checked (no pictures in a Release build). Still to do: people playing it (the plan's two-player session).

2026-12-04, two copies over LAN again, Debug build with `--sp-lan` (`Tests/LanLive.cs`): changes made while the guest is already
in the lobby. The host started with purple walls; the guest got them on joining. Then the host changed its walls to blue and, 6 s
later, its floor to green (as LethalConfig would; the painter sends the same way when it closes): the guest got and showed both.
The guest then painted its own walls red: the guest still showed the host's walls (Show the host's paint job on) and the host's
ship didn't change, as designed. Host 1/1, guest 5/5 passed, the rest of the run 0 differences
([logs](test-logs/2026-12-04-lan-live-paint)).

2026-12-04, one paint job for the whole lobby (after her answer). Self-test **73/73** ([selftest.txt](test-logs/2026-12-04-one-lobby-paint-job/selftest.txt)),
new guest checks: opening and closing the painter, or switching `ShowHostsPaintJob`, sends nothing; changes aren't sent while the
painter is open; closing it with changes sends the guest's paint job and shows it at once; a newer one from the host replaces it;
a change made outside the painter is sent; with `ShowHostsPaintJob` off nothing is sent. Then two copies over LAN (`--sp-lan`):
the guest got the lobby's paint job on joining; the host painted its walls blue and the guest saw them; the guest painted its
walls red with a picture only it had: the host saw both (it asked the guest for the picture, 1 KB) and its own settings stayed as
they were; the host then painted its floor and the guest saw the host's paint job again (blue walls, green floor, no picture).
Host 4/4, guest 5/5, the rest of the run 0 differences ([logs](test-logs/2026-12-04-one-lobby-paint-job/lan)). Not tried: three
players (a guest's paint job and picture passed on to a second guest, or a late joiner after a guest painted).

2026-12-06, 0.2.0 before release, with Modpack Builder's **Core essentials** installed (LethalConfig 1.4.6, Coroner 2.4.2,
MoreCompany 1.14.0, Modpack Harmonizer 0.1.11, Lategame Upgrades 3.14.3, LethalLib 1.2.0, InputUtils 0.7.14, LethalLevelLoader
1.7.13, ReservedItemSlotCore 2.0.55, ReservedFlashlightSlot 2.0.10 and their libraries) and Blame Finder 0.1.1. Self-test
**78/78** ([logs](test-logs/2026-12-06-0.2.0-core/selftest)); the smoke test (new save, land, die, take off) passed every step.
Then two copies over LAN (`--sp-lan`), the guest with no settings of its own: the guest got the lobby's paint job on joining; the
host painted its walls blue and the guest saw them; the guest painted its walls red with a picture only it had and the host saw
both (its own settings unchanged); the host's painter opened on the lobby's look, closing it without painting changed nothing;
the host painted its floor and the guest saw its own walls and picture with the host's floor. Host 7/7, guest 5/5, the rest of
the run 0 differences ([logs](test-logs/2026-12-06-0.2.0-core/lan)). Blame Finder named no error from Ship Painter in any of the
three games (the only errors: LethalLevelLoader's start-up "Could not match 'globalTimeSpeedMultiplier'", and the game's own
settings error and ragdoll destroy message in LAN mode).

2026-12-12, save-bound paint and the ShipInventory chute (not released), Core essentials + Blame Finder 0.2.2 + ShipInventory
Updated 2.0.10 (chute unlocked from the start in the test profile). Self-test 82 of 83: the one failure was the old "every part is
found in the ship" check counting the chute, which isn't part of the ship's model (check fixed after). A new save started with the
game's own look; a code with a chute colour reads back and keeps the 0.2.0 bytes in front; the chute took its colour and lost it
again ([logs and pictures](test-logs/2026-12-12-chute-and-save)). Second run with the check fixed and new save checks: **89/89**:
a painted paint job is written into the save, hosting the save again (lobby start) paints the walls as saved, and firing removes
it from the save and the ship goes back to the game's colour. Blame Finder named no error from Ship Painter in either run. Not
yet run: two copies over LAN.

2026-12-03, with all our other non-fork mods in one profile (Company R&D, Suit Tailor, LazyMoons, Crew Expendable, Pegasus in a
Jar, Collider Fix, Modpack Harmonizer): the Modpack Builder smoke test (new save, land, die, take off) passed every step, with no
warnings or errors from Ship Painter ([logs](https://github.com/9-7-8/LC_ModpackHarmonizer/tree/main/test-logs/2026-12-03-smoke-all-our-mods)).

Earlier probes: HDRP decals were tried first and dropped (they also paint the floor and furniture in front of a wall).

<details><summary>Every test run (18)</summary>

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
| 2026-12-03 | 0.1.0 (before release) | v81 | 1 | All our other mods (Company R&D, Suit Tailor, LazyMoons, Crew Expendable, Pegasus in a Jar, Collider Fix, Modpack Harmonizer) | Start, new save, land, die, take off | Every step passed, no errors from Ship Painter |
| 2026-12-04 | 0.2.0 (before release) | v81 | 2 (two copies on one PC, LAN) | none | Host's changes made after the guest joined | Host 1 of 1, guest 5 of 5 passed |
| 2026-12-04 | 0.2.0 (before release) | v81 | 1 | none | Self-test: one paint job for the whole lobby, a guest's changes sent | 73 of 73 passed |
| 2026-12-04 | 0.2.0 (before release) | v81 | 2 (two copies on one PC, LAN) | none | Host paints, guest sees it; guest paints (with its own picture), host sees it; host paints again, guest sees the host's | 9 of 9 passed, 0 differences |
| 2026-12-04 | 0.2.0 (before release) | v81 | 1 and 2 (LAN) | none | The painter opens on the lobby's look | Self-test 75 of 75 passed; LAN run 0 differences |
| 2026-12-05 | 0.2.0 (before release) | v81 | 1 | LethalConfig, Blame Finder | Self-test: the painter in the style book look, opaque panel | 78 of 78 passed, no errors |
| 2026-12-06 | 0.2.0 (before release) | v81 | 1 | Core essentials (LethalConfig, Coroner, MoreCompany, Modpack Harmonizer, Lategame Upgrades and the rest), Blame Finder | Self-test, then new save, land, die, take off | 78 of 78 passed, every step passed, no errors from Ship Painter |
| 2026-12-06 | 0.2.0 (before release) | v81 | 2 (two copies on one PC, LAN) | Same | Guest gets the lobby's look; host paints, guest sees it; guest paints with its own picture, host sees it; host's painter opens on the lobby's look; host paints the floor, guest sees it | Host 7 of 7, guest 5 of 5 passed, 0 differences, no errors from Ship Painter |
| | | | | | **Not yet done:** two people playing it | |

</details>

## Building
The Thunderstore page is [release/README.md](release/README.md) (with [screenshots](docs/screenshots) from the self-tests);
`python -I tools/package_release.py` makes the package from a Release build and refuses it if the DLL has any test code.
0.1.0 (2026-12-03) and 0.2.0 (2026-12-06): GitHub pre-releases only (Thunderstore later).

`dotnet build -c Debug` in `src/ShipPainter` (Debug includes the game probe; Release has no test code). It builds against the
game's DLLs and a profile's BepInEx; the build copies itself into a test profile only.

## Licence
GPL-3.0 ([LICENSE](LICENSE)); parts based on ShipColors are MIT ([CREDITS.md](CREDITS.md)).
