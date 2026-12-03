using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ShipPainter
{
    /// <summary>The ship's wall meshes are the inside and the outside at once, and their materials are shared with other parts of
    /// the ship. So a copy of each mesh is made once when the ship loads, with the paintable parts split into one piece per
    /// surface, each with its own copy of the game's material. Nothing is drawn twice and nothing sits on top of anything,
    /// so it costs no more to draw than the game's own ship. A colour change only sets a material's colour.</summary>
    internal class Splitter
    {
        /// <summary>One of our material copies, the surface it paints, and the game's own colour to go back to.</summary>
        internal class Painted { public Surface Surface; public Material Material; public Color Original; }

        internal readonly List<Painted> Parts = new List<Painted>();
        internal Renderer Renderer;
        Mesh original, copy;
        Material[] originalMaterials;

        /// <summary>The game's materials that are walls, floors and ceilings.</summary>
        static bool Paintable(Material m) => m != null && (m.name.StartsWith("HangarShipRoomMetal") || m.name.StartsWith("HangarShipFloor") || m.name.StartsWith("HangarShipHull"));

        /// <summary>Null if the renderer has no readable mesh, or nothing paintable.</summary>
        internal static Splitter Make(Renderer r, Bounds room)
        {
            var mf = r != null ? r.GetComponent<MeshFilter>() : null;
            var mesh = mf != null ? mf.sharedMesh : null;
            if (mesh == null || !mesh.isReadable) { Plugin.Log.LogWarning($"{r?.name}: its mesh can't be read, so it can't be painted"); return null; }
            var mats = r.sharedMaterials;
            if (!mats.Take(mesh.subMeshCount).Any(Paintable)) return null;

            var grown = new Bounds(room.center, room.size + Vector3.one * 0.8f);
            var verts = mesh.vertices;
            var tr = r.transform;
            var groups = new List<(int sub, Surface? surface, List<int> tris)>();
            for (int sm = 0; sm < mesh.subMeshCount; sm++)
            {
                var tris = mesh.GetTriangles(sm);
                if (sm >= mats.Length || !Paintable(mats[sm])) { groups.Add((sm, null, new List<int>(tris))); continue; }
                var bySurface = new Dictionary<Surface, List<int>>();
                for (int i = 0; i + 2 < tris.Length; i += 3)
                {
                    var p0 = tr.TransformPoint(verts[tris[i]]);
                    var p1 = tr.TransformPoint(verts[tris[i + 1]]);
                    var p2 = tr.TransformPoint(verts[tris[i + 2]]);
                    var s = Surfaces.Classify((p0 + p1 + p2) / 3f, Vector3.Cross(p1 - p0, p2 - p0).normalized, room, grown);
                    if (!bySurface.TryGetValue(s, out var list)) bySurface[s] = list = new List<int>();
                    list.Add(tris[i]); list.Add(tris[i + 1]); list.Add(tris[i + 2]);
                }
                foreach (var kv in bySurface.OrderBy(k => k.Key)) groups.Add((sm, kv.Key, kv.Value));
            }

            var sp = new Splitter { Renderer = r, original = mesh, originalMaterials = mats };
            sp.copy = Object.Instantiate(mesh);
            sp.copy.name = mesh.name + " (Ship Painter)";
            sp.copy.subMeshCount = groups.Count;
            var newMats = new Material[groups.Count];
            for (int g = 0; g < groups.Count; g++)
            {
                var (sub, surface, tris) = groups[g];
                sp.copy.SetTriangles(tris, g, false);
                if (surface == null) { newMats[g] = mats[sub]; continue; }
                var m = new Material(mats[sub]) { name = $"{mats[sub].name} ({Surfaces.Label(surface.Value)}, Ship Painter)" };
                newMats[g] = m;
                sp.Parts.Add(new Painted { Surface = surface.Value, Material = m, Original = mats[sub].color });
            }
            sp.copy.RecalculateBounds();
            mf.sharedMesh = sp.copy;
            r.sharedMaterials = newMats;
            Plugin.Log.LogInfo($"{r.name}: split into {groups.Count} pieces (" + string.Join(", ", sp.Parts.GroupBy(p => p.Surface).Select(x => $"{Surfaces.Label(x.Key)} {x.Count()}")) + ")");
            return sp;
        }

        /// <summary>Sets one surface's colour; null is the game's own.</summary>
        internal void Paint(Surface s, Color? colour)
        {
            foreach (var p in Parts)
                if (p.Surface == s) p.Material.color = colour ?? p.Original;
        }

        /// <summary>Puts the game's own mesh and materials back, and frees our copies.</summary>
        internal void Undo()
        {
            if (Renderer != null)
            {
                var mf = Renderer.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh == copy) mf.sharedMesh = original;
                Renderer.sharedMaterials = originalMaterials;
            }
            foreach (var p in Parts) Object.Destroy(p.Material);
            Parts.Clear();
            if (copy != null) Object.Destroy(copy);
        }
    }
}
