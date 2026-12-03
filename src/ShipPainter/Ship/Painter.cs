using System;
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
        /// <summary>The renderers whose walls, floors and ceilings are split up (found by path, as in ShipColors).</summary>
        static readonly string[] Meshes = { Ship + "/ShipInside", Ship + "/ShipHull" };
        /// <summary>The six ceiling lights, in ShipColors' order (front to back, left then right).</summary>
        internal static readonly string[] LightPaths =
        {
            Ship + "/ShipElectricLights/Area Light (3)", Ship + "/ShipElectricLights/Area Light (4)", Ship + "/ShipElectricLights/Area Light (5)",
            Ship + "/ShipElectricLights/Area Light (9)", Ship + "/ShipElectricLights/Area Light (8)", Ship + "/ShipElectricLights/Area Light (7)",
        };

        static readonly List<Splitter> split = new List<Splitter>();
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
            var room = roomCollider != null ? roomCollider.bounds : new Bounds(ship.transform.position + Vector3.up * 1000f, Vector3.zero);
            foreach (var path in Meshes)
            {
                var r = GameObject.Find(path)?.GetComponent<Renderer>();
                if (r == null) { Plugin.Log.LogWarning($"{path} wasn't found, so it isn't painted"); continue; }
                try { var s = Splitter.Make(r, room, ship.transform); if (s != null) split.Add(s); }
                catch (Exception e) { Plugin.Log.LogError($"Couldn't split {path}, so it isn't painted: {e}"); }
            }
            try { parts = PartPainter.Make(ship); }
            catch (Exception e) { Plugin.Log.LogError("Couldn't find the ship's parts, so they aren't painted: " + e); }
            foreach (var path in LightPaths)
            {
                var l = GameObject.Find(path)?.GetComponent<Light>();
                if (l != null) lights.Add((l, l.color)); else lights.Add((null, Color.white));
            }
            ApplyAll();
            Plugin.Log.LogInfo($"The ship is ready to paint ({sw.Elapsed.TotalMilliseconds:0} ms, once per lobby)");
        }

        static void Forget()
        {
            foreach (var s in split) { try { s.Undo(); } catch { } }
            split.Clear();
            try { parts?.Undo(); } catch { }
            parts = null;
            lights.Clear();
            shipNow = null;
        }

        /// <summary>Which paint job the ship shows: the host's (on a guest who hasn't switched that off), except while this player
        /// has the painter open, when they see their own.</summary>
        internal static PaintJob Active() => ShowingHosts ? HostPaint.Hosts : PaintJob.FromSettings();
        internal static bool ShowingHosts => HostPaint.Hosts != null && Settings.ShowHosts.Value && !PaintScreen.IsOpen;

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
            float wallH = split.Count > 0 ? split[0].WallHeight : 3.5f;
            var inUse = new HashSet<string>();
            foreach (var s in Surfaces.All)
            {
                var look = job.Looks[(int)s];
                Texture tex = null; float aspect = 1; bool whole = false;
                if (look.IsPicture)
                {
                    var e = Pictures.ByHash(look.Hash);
                    if (e != null) { tex = e.Texture; aspect = e.Aspect; inUse.Add(e.Hash); }
                    else if (ShowingHosts) PictureShare.Want(look.Hash);   // shown when it arrives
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
            for (int i = 0; i < lights.Count && i < job.Lights.Length; i++)
                if (lights[i].light != null) lights[i].light.color = job.Light(i) ?? lights[i].original;
        }
    }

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
