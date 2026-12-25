using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace ShipPainter
{
    /// <summary>Finds the ship's surfaces once each time the ship loads, and paints them.</summary>
    internal static class Painter
    {
        internal const string Ship = "Environment/HangarShip";
        /// <summary>The renderers whose walls, floors and ceilings are split up (found by path, as in ShipColors), and every model
        /// other mods put inside ShipInside: ShipWindows hides ShipInside and puts its own ship with holes for windows there
        /// ("DecapitatedShip", same material names), and adds each window's frame under it when bought.</summary>
        const string Inside = Ship + "/ShipInside", Hull = Ship + "/ShipHull";
        /// <summary>The six ceiling lights, in ShipColors' order (front to back, left then right).</summary>
        internal static readonly string[] LightPaths =
        {
            Ship + "/ShipElectricLights/Area Light (3)", Ship + "/ShipElectricLights/Area Light (4)", Ship + "/ShipElectricLights/Area Light (5)",
            Ship + "/ShipElectricLights/Area Light (9)", Ship + "/ShipElectricLights/Area Light (8)", Ship + "/ShipElectricLights/Area Light (7)",
        };

        static readonly List<Splitter> split = new List<Splitter>();
        /// <summary>Every renderer already looked at (split or not paintable), so a re-check only splits new ones.</summary>
        static readonly HashSet<Renderer> seen = new HashSet<Renderer>();
        static Bounds room;
        static Coroutine watching;
        static PartPainter parts;
        static readonly List<(Light light, Color original)> lights = new List<(Light, Color)>();
        static GameObject shipNow;

        internal static int Pieces => split.Sum(s => s.Parts.Count);

        /// <summary>Once per ship (the scene's ship is new for each lobby).</summary>
        internal static void OnShipLoaded()
        {
            var ship = GameObject.Find(Ship);
            if (ship == null) { Plugin.Log.LogWarning("The ship wasn't found, so nothing is painted"); return; }
            if (ship == shipNow) { ApplyAll(); return; }
            var sw = System.Diagnostics.Stopwatch.StartNew();
            Forget();
            shipNow = ship;
            var roomCollider = GameObject.Find(Ship + "/ShipInnerRoomBoundsTrigger")?.GetComponent<Collider>();
            if (roomCollider == null) Plugin.Log.LogWarning("The ship's inner room wasn't found: everything counts as the outside");
            room = roomCollider != null ? roomCollider.bounds : new Bounds(ship.transform.position + Vector3.up * 1000f, Vector3.zero);
            foreach (var path in new[] { Inside, Hull })
                if (GameObject.Find(path)?.GetComponent<Renderer>() == null) Plugin.Log.LogWarning($"{path} wasn't found, so it isn't painted");
            SplitNew();
            try { parts = PartPainter.Make(ship); }
            catch (Exception e) { Plugin.Log.LogError("Couldn't find the ship's parts, so they aren't painted: " + e); }
            foreach (var path in LightPaths)
            {
                var l = GameObject.Find(path)?.GetComponent<Light>();
                if (l != null) lights.Add((l, l.color)); else lights.Add((null, Color.white));
            }
            ApplyAll();
            Plugin.Log.LogInfo($"The ship is ready to paint ({sw.Elapsed.TotalMilliseconds:0} ms, once per lobby)");
            var sor = StartOfRound.Instance;
            if (sor != null) watching = sor.StartCoroutine(Watch());
        }

        /// <summary>The renderers to split: ShipInside, ShipHull, every mesh inside ShipInside, and other mods' ships.</summary>
        internal static IEnumerable<Renderer> Candidates()
        {
            var inside = GameObject.Find(Inside);
            if (inside != null)
                foreach (var r in inside.GetComponentsInChildren<MeshRenderer>(true)) yield return r;
            var hull = GameObject.Find(Hull)?.GetComponent<Renderer>();
            if (hull != null) yield return hull;
            var ship = shipNow != null ? shipNow : GameObject.Find(Ship);
            if (ship == null) yield break;
            foreach (Transform child in ship.transform)
                if (OtherShips.Contains(child.name))
                    foreach (var r in child.GetComponentsInChildren<MeshRenderer>(true)) yield return r;
        }

        /// <summary>Ships other mods build next to ShipInside (and hide ShipInside): Wider Ship's wider ship ("ShipLeft", "ShipRight"
        /// or "ShipBoth") and its inner walls, and 2 Story Ship's ("MelanieShip"). They use the game's own wall, floor and hull
        /// materials, so they are split the same way.</summary>
        internal static readonly HashSet<string> OtherShips = new HashSet<string> { "ShipLeft", "ShipRight", "ShipBoth", "wall_left", "wall_right", "MelanieShip" };

        /// <summary>The floor's height and the walls' height every piece uses, so patterns line up across pieces: ShipInside's as
        /// measured, if they look like the game's own ship; else the game's own ship's (mods that make the room bigger, like 2 Story
        /// Ship, also move the room's bounds, and then ShipInside measures wrong).</summary>
        static (float floorY, float wallH) Levels()
        {
            var first = split.FirstOrDefault(sp => sp.Renderer != null && sp.Renderer.name == "ShipInside");
            return first != null && first.WallHeight >= MinWallH && first.WallHeight <= MaxWallH ? (first.FloorY, first.WallHeight) : (GameFloorY, GameWallH);
        }

        /// <summary>The game's own ship, measured (v81): the floor 0.304 m up in the ship, the walls 3.93 m high.</summary>
        const float GameFloorY = 0.304f, GameWallH = 3.93f;
        /// <summary>Wall heights a measured ShipInside may have and still count as the game's own ship.</summary>
        const float MinWallH = 3f, MaxWallH = 5f;
        /// <summary>How often the ship is checked for models other mods added.</summary>
        const float WatchSeconds = 1f;

        /// <summary>Splits the renderers not looked at yet; drops the ones another mod has destroyed. True if anything changed.</summary>
        static bool SplitNew()
        {
            bool changed = split.RemoveAll(sp => { if (sp.Renderer != null) return false; sp.Undo(); return true; }) > 0;
            seen.RemoveWhere(r => r == null);
            foreach (var r in Candidates())
            {
                if (!seen.Add(r)) continue;
                (float, float)? levels = r.name == "ShipInside" ? ((float, float)?)null : Levels();
                try { var s = Splitter.Make(r, room, shipNow.transform, levels); if (s != null) { split.Add(s); changed = true; } }
                catch (Exception e) { Plugin.Log.LogError($"Couldn't split {r.name}, so it isn't painted: {e}"); }
            }
            return changed;
        }

        /// <summary>Once a second, a quick look for models other mods add to the ship later (a window bought, the ship reset).</summary>
        static IEnumerator Watch()
        {
            var wait = new WaitForSeconds(WatchSeconds);
            while (shipNow != null)
            {
                yield return wait;
                if (shipNow == null) yield break;
                bool any = split.Any(sp => sp.Renderer == null);
                if (!any) any = Candidates().Any(r => !seen.Contains(r));
                if (!any) continue;
                try { if (SplitNew()) { ApplyAll(); Plugin.Log.LogInfo($"The ship changed (another mod), {Pieces} pieces now"); } }
                catch (Exception e) { Plugin.Log.LogError("Couldn't paint the ship's new parts: " + e); }
            }
        }

        static void Forget()
        {
            // the old ship is usually already destroyed with its scene: whatever can't be put back there is gone anyway
            foreach (var s in split) { try { s.Undo(); } catch { } }
            split.Clear();
            seen.Clear();
            try { if (watching != null) StartOfRound.Instance?.StopCoroutine(watching); } catch { }
            watching = null;
            try { parts?.Undo(); } catch { }
            parts = null;
            lights.Clear();
            shipNow = null;
        }

        /// <summary>Which paint job the ship shows: the lobby's (everyone's; a guest can switch that off), except while this player
        /// has the painter open, when they see their own.</summary>
        internal static PaintJob Active() => ShowingLobby ? HostPaint.Lobby : PaintJob.FromSettings();
        internal static bool ShowingLobby => HostPaint.Lobby != null && !PaintScreen.IsOpen && (HostPaint.IsHost || Settings.ShowHosts.Value);

        /// <summary>The colour a surface shows now (the game's own if it isn't painted, or grey if the ship isn't loaded).</summary>
        internal static Color Shown(Surface s)
        {
            foreach (var sp in split) foreach (var p in sp.Parts) if (p.Surface == s) return p.Material.color;
            return Settings.Parse(Settings.Colours[s].Value) ?? Color.gray;
        }

        /// <summary>The pattern or picture a surface shows now (null: the game's own texture).</summary>
        internal static Texture PatternShown(Surface s) => split.Select(sp => sp.Showing(s)).FirstOrDefault(t => t != null);

        /// <summary>The colour a part shows now (grey if it isn't in this ship).</summary>
        internal static Color PartShown(int i) => parts?.Shown(i) ?? Settings.Parse(Settings.PartColours[i].Value) ?? Color.gray;
        internal static int PartMaterials => parts?.Copies.Count ?? 0;
        internal static bool PartFound(int i) => parts != null && parts.Copies.Any(c => c.Part == i);

        /// <summary>The colour a ceiling light shows now.</summary>
        internal static Color LightShown(int i)
        {
            if (i < lights.Count && lights[i].light != null) return lights[i].light.color;
            return Settings.Parse(Settings.Lights[i].Value) ?? Color.white;
        }

        /// <summary>Paints everything from the settings. Cheap: only colours change.</summary>
        internal static void ApplyAll()
        {
            if (shipNow == null) return;
            var job = Active();
            foreach (var s in Surfaces.All)
            {
                var c = job.Surface(s);
                foreach (var sp in split) sp.Paint(s, c);
            }
            float wallH = Levels().wallH;
            var inUse = new HashSet<string>();
            foreach (var s in Surfaces.All)
            {
                var look = job.Looks[(int)s];
                Texture tex = null; float aspect = 1; bool whole = false;
                if (look.IsPicture)
                {
                    var e = Pictures.ByHash(look.Hash);
                    if (e != null) { tex = e.Texture; aspect = e.Aspect; inUse.Add(e.Hash); }
                    else if (ShowingLobby) PictureShare.Want(look.Hash);   // shown when it arrives
                }
                else if (look.Kind != 0)
                {
                    tex = Patterns.Texture(look.Pattern);
                    aspect = Patterns.Aspect(look.Pattern);
                    whole = Patterns.WholeWall(look.Pattern) && (s == Surface.Walls || s == Surface.Outside);
                }
                float tileH = whole ? wallH : wallH / Settings.SizeRepeats[Mathf.Clamp(look.Size, 0, Settings.SizeRepeats.Length - 1)];
                var scale = new Vector2(1f / (tileH * aspect), 1f / tileH);
                foreach (var sp in split) sp.Pattern(s, tex, scale);
            }
            Pictures.UnloadAllBut(inUse);
            if (parts != null) for (int i = 0; i < job.Parts.Length; i++) parts.Paint(i, job.Part(i));
            ChutePaint.Apply(job.Part(Parts.ChuteIndex));
            for (int i = 0; i < lights.Count && i < job.Lights.Length; i++)
                if (lights[i].light != null) lights[i].light.color = job.Light(i) ?? lights[i].original;
            Api.RaiseRepainted();
        }
    }

    /// <summary>A lobby's ship has loaded: set up the paint job messages, split the ship once, then paint.</summary>
    [HarmonyPatch(typeof(StartOfRound), nameof(StartOfRound.Start))]
    internal static class ShipLoadedPatch
    {
        static void Postfix()
        {
            try { PictureShare.Init(); HostPaint.Init(); } catch (Exception e) { Plugin.Log.LogError("Couldn't set up sharing the host's paint job: " + e); }
            try { Painter.OnShipLoaded(); }
            catch (Exception e) { Plugin.Log.LogError("Painting the ship failed, so it keeps the game's look: " + e); }
        }
    }
}
