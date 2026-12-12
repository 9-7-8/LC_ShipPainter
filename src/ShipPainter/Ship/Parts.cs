using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ShipPainter
{
    /// <summary>The ship's other parts, each painted as a whole (the list follows ShipColors' "shared textures"). A part is some
    /// objects in the ship (paths under Environment/HangarShip) and which of their materials are painted. The game shares these
    /// materials with other places (the facility uses DarkSteel, BlackRubber...), so each part gets its own copies and nothing
    /// outside the ship changes colour. Renderers that share a material share our copy too, so the ship draws as before.</summary>
    internal static class Parts
    {
        internal class Part
        {
            public string Key, Label;
            public string[] Paths, Materials;
        }

        /// <summary>In share-code order: only ever add to the end.</summary>
        internal static readonly Part[] All =
        {
            P("Doors", "Doors", new[] { "AnimatedShipDoor/HangarDoorLeft", "AnimatedShipDoor/HangarDoorRight", "HangarDoorLeft", "HangarDoorRight" }, "HangarShipDoor1", "HangarShipDoor2"),
            P("DoorPanel", "Door buttons", new[] { "AnimatedShipDoor/HangarDoorButtonPanel" }, "BlackRubber", "WindowFrame"),
            P("Desk", "Desk", new[] { "ControlDesk" }, "HangarDeskBottom"),
            P("ControlPanel", "Control panel", new[] { "ControlPanelWTexture" }, "ControlPanel"),
            P("Monitors", "Monitors", new[] { "ShipModels2b/MonitorWall" }, "TerminalTex", "BlackRubber"),
            P("Terminal", "Terminal", new[] { "Terminal" }, "TerminalTex"),
            P("Charger", "Charger", new[] { "ShipModels2b/ChargeStation" }, "ChargeStationColor"),
            P("Closet", "Storage closet", new[] { "StorageCloset" }, "ClosetRedDoor", "ClosetRedFrame"),
            P("Bunkbeds", "Bunk beds", new[] { "Bunkbeds", "FileCabinet" }, "BunkbedsTex"),
            P("Beams", "Beams", new[] { "ShipSupportBeams" }, "HangarShipRoomMetal"),
            P("Railings", "Railings", new[] { "ShipRails", "ShipRailPosts", "CatwalkRailLining" }, "CatwalkRail", "CatwalkRailB", "CatwalkRailBase"),
            P("Thrusters", "Thrusters", new[] { "ThrusterBackLeft", "ThrusterBackRight", "ThrusterFrontLeft", "ThrusterFrontRight" }, "ThrusterOutside", "ThrusterRedSmooth", "ThrusterDarkMetal"),
            // ShipInventory's chute (her ask 2026-12-11, QUEUE 5im): not part of the ship's model, painted by ChutePaint when it appears
            P("ShipInventoryChute", "ShipInventory chute", new string[0]),
        };

        /// <summary>Parts in the code's first colour block (version 2): Parts.All up to here. Later parts go in an extension block
        /// after the patterns, so older versions still read every code.</summary>
        internal const int CodeBaseParts = 12;
        internal static int ChuteIndex => All.Length - 1;

        static Part P(string key, string label, string[] paths, params string[] mats) => new Part { Key = key, Label = label, Paths = paths, Materials = mats };

        /// <summary>A material's own name ("BlackRubber (Instance)" is "BlackRubber").</summary>
        internal static string BaseName(Material m)
        {
            var n = m.name;
            int i = n.IndexOf(" (", StringComparison.Ordinal);
            return i >= 0 ? n.Substring(0, i) : n;
        }

        /// <summary>The object at <paramref name="path"/> (relative to the ship) is <paramref name="prefix"/> or inside it; also
        /// "ControlDesk.001" and "HangarDoorLeft (1)", the game's copies.</summary>
        internal static bool Under(string path, string prefix)
        {
            if (!path.StartsWith(prefix, StringComparison.Ordinal)) return false;
            if (path.Length == prefix.Length) return true;
            char c = path[prefix.Length];
            return c == '/' || c == ' ' || c == '.';
        }
    }

    /// <summary>The parts' material copies in one ship, and the renderers' own materials to put back.</summary>
    internal class PartPainter
    {
        internal class Painted { public int Part; public Material Material; public Color Original; }

        internal readonly List<Painted> Copies = new List<Painted>();
        readonly List<(Renderer r, Material[] mats)> originals = new List<(Renderer, Material[])>();

        internal static PartPainter Make(GameObject ship)
        {
            var pp = new PartPainter();
            var root = ship.transform;
            var made = new Dictionary<(int, Material), Material>();
            foreach (var r in ship.GetComponentsInChildren<Renderer>(true))
            {
                if (!(r is MeshRenderer || r is SkinnedMeshRenderer)) continue;
                var path = Path(r.transform, root);
                for (int p = 0; p < Parts.All.Length; p++)
                {
                    var part = Parts.All[p];
                    if (!part.Paths.Any(x => Parts.Under(path, x))) continue;
                    var mats = r.sharedMaterials;
                    bool changed = false;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        var m = mats[i];
                        if (m == null || !part.Materials.Contains(Parts.BaseName(m))) continue;
                        if (!made.TryGetValue((p, m), out var copy))
                        {
                            copy = new Material(m) { name = $"{Parts.BaseName(m)} ({part.Label}, Ship Painter)" };
                            made[(p, m)] = copy;
                            pp.Copies.Add(new Painted { Part = p, Material = copy, Original = m.color });
                        }
                        if (!changed) pp.originals.Add((r, r.sharedMaterials));
                        mats[i] = copy; changed = true;
                    }
                    if (changed) r.sharedMaterials = mats;
                    break;   // one part per renderer
                }
            }
            var missing = Parts.All.Where((x, i) => x.Paths.Length > 0 && !pp.Copies.Any(c => c.Part == i)).Select(x => x.Label).ToList();
            Plugin.Log.LogInfo($"Parts: {pp.Copies.Count} materials in {pp.originals.Count} renderers" + (missing.Count > 0 ? "; not found (another ship mod?): " + string.Join(", ", missing) : ""));
            return pp;
        }

        static string Path(Transform t, Transform root)
        {
            var parts = new List<string>();
            for (; t != null && t != root; t = t.parent) parts.Add(t.name);
            parts.Reverse();
            return string.Join("/", parts);
        }

        internal void Paint(int part, Color? colour)
        {
            foreach (var c in Copies) if (c.Part == part) c.Material.color = colour ?? c.Original;
        }

        internal Color? Shown(int part) => Copies.FirstOrDefault(c => c.Part == part)?.Material.color;

        internal void Undo()
        {
            foreach (var (r, mats) in originals) if (r != null) r.sharedMaterials = mats;
            originals.Clear();
            foreach (var c in Copies) UnityEngine.Object.Destroy(c.Material);
            Copies.Clear();
        }
    }
}
