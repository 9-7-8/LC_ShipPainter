using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShipPainter
{
    /// <summary>The ship's wall meshes are the inside and the outside at once, and their materials are shared with other parts of
    /// the ship. So a copy of each mesh is made once when the ship loads, with the paintable parts split into one piece per
    /// surface, each with its own copy of the game's material. Nothing is drawn twice and nothing sits on top of anything,
    /// so it costs no more to draw than the game's own ship. A colour change only sets a material's colour.
    ///
    /// Patterns and pictures: the game's wall UVs are packed and tiled, so a picture can't be laid on them. Each painted triangle
    /// gets its own three vertices in the copy, and with them a second set of UVs worked out once: flat, in metres, walls measured
    /// up from the floor. A surface with a pattern swaps to those UVs (one upload of the UV list) and its material shows the
    /// pattern; without one it keeps the game's own UVs and texture.</summary>
    internal class Splitter
    {
        /// <summary>One of our material copies, the surface it paints, the game's own colour to go back to, and its vertices.</summary>
        internal class Painted
        {
            public Surface Surface; public Material Material; public Color Original;
            public int Start, Count;
            public Saved Game;
            public Texture Showing;
            public Vector2 Scale;
        }

        internal readonly List<Painted> Parts = new List<Painted>();
        internal Renderer Renderer;
        Mesh original, copy;
        Material[] originalMaterials;
        List<Vector2> uvs;
        Vector2[] gameUv, flatUv;
        /// <summary>Ship-relative heights of the floor and the ceiling, in metres.</summary>
        internal float FloorY, WallHeight;

        /// <summary>The walls sit on the edge of the ship's inner room: the room grown by this much (metres, both sides together) holds them.</summary>
        const float RoomMargin = 0.8f;
        /// <summary>A mesh with more vertices than this needs 32-bit indices.</summary>
        const int Max16BitVertices = 65000;

        /// <summary>The game's materials that are walls, floors and ceilings.</summary>
        static bool Paintable(Material m) => m != null && (m.name.StartsWith("HangarShipRoomMetal") || m.name.StartsWith("HangarShipFloor") || m.name.StartsWith("HangarShipHull"));

        /// <summary>Null if the renderer has no readable mesh, or nothing paintable. <paramref name="levels"/>: the floor's height
        /// and the walls' height to use (the game's own ship's, so patterns line up across other mods' pieces); null: measure them.</summary>
        internal static Splitter Make(Renderer r, Bounds room, Transform ship, (float floorY, float wallH)? levels = null)
        {
            var mf = r != null ? r.GetComponent<MeshFilter>() : null;
            var gameMesh = mf != null ? mf.sharedMesh : null;
            if (gameMesh == null) return null;
            var mats = r.sharedMaterials;
            if (!mats.Take(gameMesh.subMeshCount).Any(Paintable)) return null;
            // other mods' meshes may be GPU-only (not readable): read them back from the graphics card once
            var mesh = gameMesh.isReadable ? gameMesh : MeshReader.Copy(gameMesh);
            if (mesh == null) { Plugin.Log.LogWarning($"{r.name}: its mesh can't be read, so it can't be painted"); return null; }
            try { return Build(r, mf, gameMesh, mesh, mats, room, ship, levels); }
            finally { if (mesh != gameMesh) Object.Destroy(mesh); }
        }

        static Splitter Build(Renderer r, MeshFilter mf, Mesh gameMesh, Mesh mesh, Material[] mats, Bounds room, Transform ship, (float floorY, float wallH)? levels)
        {
            var grown = new Bounds(room.center, room.size + Vector3.one * RoomMargin);
            var verts = mesh.vertices;
            var tr = r.transform;
            var toShip = Quaternion.Inverse(ship.rotation);
            Vector3 Local(Vector3 world) => toShip * (world - ship.position);   // metres, whatever the ship's scale
            var groups = new List<(int sub, Surface? surface, List<int> tris)>();
            float floorSum = 0, ceilSum = 0; int floorN = 0, ceilN = 0;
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
                    var mid = (p0 + p1 + p2) / 3f;
                    var s = Surfaces.Classify(mid, Vector3.Cross(p1 - p0, p2 - p0).normalized, room, grown);
                    if (s == Surface.Floor) { floorSum += Local(mid).y; floorN++; }
                    if (s == Surface.Ceiling) { ceilSum += Local(mid).y; ceilN++; }
                    if (!bySurface.TryGetValue(s, out var list)) bySurface[s] = list = new List<int>();
                    list.Add(tris[i]); list.Add(tris[i + 1]); list.Add(tris[i + 2]);
                }
                foreach (var kv in bySurface.OrderBy(k => k.Key)) groups.Add((sm, kv.Key, kv.Value));
            }

            var sp = new Splitter { Renderer = r, original = gameMesh, originalMaterials = mats };
            sp.FloorY = floorN > 0 ? floorSum / floorN : Local(room.min).y;
            float ceil = ceilN > 0 ? ceilSum / ceilN : Local(room.max).y;
            sp.WallHeight = Mathf.Max(1f, ceil - sp.FloorY);
            if (levels is (float f, float h)) { sp.FloorY = f; sp.WallHeight = h; }

            // vertex lists: the game's own first (unpainted pieces keep using them), then three of our own per painted triangle
            var pos = new List<Vector3>(verts);
            var nrm = new List<Vector3>(); mesh.GetNormals(nrm);
            var tan = new List<Vector4>(); mesh.GetTangents(tan);
            var col = new List<Color32>(); mesh.GetColors(col);
            var uv0 = new List<Vector2>(); mesh.GetUVs(0, uv0);
            var more = new List<Vector4>[4];
            for (int ch = 1; ch < 4; ch++)
                if (mesh.HasVertexAttribute((VertexAttribute)((int)VertexAttribute.TexCoord0 + ch))) { more[ch] = new List<Vector4>(); mesh.GetUVs(ch, more[ch]); }
            if (uv0.Count != verts.Length) { uv0.Clear(); uv0.AddRange(new Vector2[verts.Length]); }
            var flat = new List<Vector2>(new Vector2[verts.Length]);

            sp.copy = Object.Instantiate(mesh);
            sp.copy.name = gameMesh.name + " (Ship Painter)";
            var newTris = new List<List<int>>();
            var newMats = new Material[groups.Count];
            for (int g = 0; g < groups.Count; g++)
            {
                var (sub, surface, tris) = groups[g];
                if (surface == null) { newTris.Add(tris); newMats[g] = mats[sub]; continue; }
                int start = pos.Count;
                var own = new List<int>(tris.Count);
                for (int i = 0; i + 2 < tris.Count; i += 3)
                {
                    var l0 = Local(tr.TransformPoint(verts[tris[i]]));
                    var l1 = Local(tr.TransformPoint(verts[tris[i + 1]]));
                    var l2 = Local(tr.TransformPoint(verts[tris[i + 2]]));
                    var n = Vector3.Cross(l1 - l0, l2 - l0).normalized;
                    for (int k = 0; k < 3; k++)
                    {
                        int v = tris[i + k];
                        own.Add(pos.Count);
                        pos.Add(verts[v]);
                        if (nrm.Count > 0) nrm.Add(nrm[v]);
                        if (tan.Count > 0) tan.Add(tan[v]);
                        if (col.Count > 0) col.Add(col[v]);
                        uv0.Add(uv0[v]);
                        for (int ch = 1; ch < 4; ch++) if (more[ch] != null) more[ch].Add(more[ch][v]);
                        flat.Add(Flat(k == 0 ? l0 : k == 1 ? l1 : l2, n, sp.FloorY));
                    }
                }
                newTris.Add(own);
                var m = new Material(mats[sub]) { name = $"{mats[sub].name} ({Surfaces.Label(surface.Value)}, Ship Painter)" };
                newMats[g] = m;
                sp.Parts.Add(new Painted { Surface = surface.Value, Material = m, Original = mats[sub].color, Start = start, Count = pos.Count - start, Game = Saved.From(m) });
            }
            if (pos.Count > Max16BitVertices) sp.copy.indexFormat = IndexFormat.UInt32;
            sp.copy.SetVertices(pos);
            if (nrm.Count == pos.Count) sp.copy.SetNormals(nrm);
            if (tan.Count == pos.Count) sp.copy.SetTangents(tan);
            if (col.Count == pos.Count) sp.copy.SetColors(col);
            sp.copy.SetUVs(0, uv0);
            for (int ch = 1; ch < 4; ch++) if (more[ch] != null) sp.copy.SetUVs(ch, more[ch]);
            sp.copy.subMeshCount = groups.Count;
            for (int g = 0; g < groups.Count; g++) sp.copy.SetTriangles(newTris[g], g, false);
            sp.copy.RecalculateBounds();
            sp.uvs = uv0;
            sp.gameUv = uv0.ToArray();
            sp.flatUv = flat.ToArray();
            mf.sharedMesh = sp.copy;
            r.sharedMaterials = newMats;
            Plugin.Log.LogInfo($"{r.name}: split into {groups.Count} pieces (" + string.Join(", ", sp.Parts.GroupBy(p => p.Surface).Select(x => $"{Surfaces.Label(x.Key)} {x.Count()}"))
                + $"), {pos.Count} vertices, floor at {sp.FloorY:0.000} m, walls {sp.WallHeight:0.00} m high");
            return sp;
        }

        /// <summary>Flat UVs in metres for a point of a triangle facing <paramref name="n"/> (both relative to the ship). Walls: across
        /// to the viewer's right, and up from the floor, so a wall pattern's bottom sits on the floor. Floors and ceilings: from above.</summary>
        static Vector2 Flat(Vector3 p, Vector3 n, float floorY)
        {
            if (n.y > Surfaces.FacingUp) return new Vector2(p.x, p.z);
            if (n.y < -Surfaces.FacingUp) return new Vector2(p.x, -p.z);
            var right = Mathf.Abs(n.x) >= Mathf.Abs(n.z) ? new Vector3(0, 0, Mathf.Sign(n.x)) : new Vector3(-Mathf.Sign(n.z), 0, 0);
            return new Vector2(Vector3.Dot(p, right), p.y - floorY);
        }

        /// <summary>Sets one surface's colour; null is the game's own.</summary>
        internal void Paint(Surface s, Color? colour)
        {
            foreach (var p in Parts)
                if (p.Surface == s) p.Material.color = colour ?? p.Original;
        }

        /// <summary>Puts a pattern or picture on a surface (null: the game's own texture). <paramref name="scale"/> is repeats per
        /// metre across and up. Does nothing if that's already showing, so it's cheap to call on every repaint.</summary>
        internal void Pattern(Surface s, Texture tex, Vector2 scale)
        {
            bool uvChanged = false;
            foreach (var p in Parts)
            {
                if (p.Surface != s || (p.Showing == tex && p.Scale == scale)) continue;
                if ((p.Showing == null) != (tex == null))
                {
                    var src = tex != null ? flatUv : gameUv;
                    for (int i = p.Start; i < p.Start + p.Count; i++) uvs[i] = src[i];
                    uvChanged = true;
                }
                if (tex == null) p.Game.Restore(p.Material);
                else Saved.Wallpaper(p.Material, tex, scale);
                p.Showing = tex; p.Scale = scale;
            }
            if (uvChanged) copy.SetUVs(0, uvs);
        }

        /// <summary>Whether a surface shows a pattern or picture now (and which).</summary>
        internal Texture Showing(Surface s) => Parts.FirstOrDefault(p => p.Surface == s)?.Showing;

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

    /// <summary>The game's texture settings on one of our material copies (HDRP/Lit), to put back when a pattern comes off; and
    /// how a pattern goes on: the pattern as the base map, no metal bumps or shine from the game's maps, a matt finish.</summary>
    internal class Saved
    {
        const string Base = "_BaseColorMap";
        static readonly string[] Maps = { "_NormalMap", "_MaskMap", "_DetailMap" };
        static readonly (string name, float wallpaper)[] Floats =
        {
            ("_Metallic", 0f), ("_Smoothness", 0.3f), ("_MetallicRemapMin", 0f), ("_MetallicRemapMax", 0f),
            ("_SmoothnessRemapMin", 0.3f), ("_SmoothnessRemapMax", 0.3f), ("_AORemapMin", 1f), ("_AORemapMax", 1f),
        };

        Texture baseMap; Vector2 scale, offset;
        readonly Dictionary<string, Texture> maps = new Dictionary<string, Texture>();
        readonly Dictionary<string, float> floats = new Dictionary<string, float>();

        internal static Saved From(Material m)
        {
            var s = new Saved();
            string b = BaseName(m);
            s.baseMap = m.GetTexture(b); s.scale = m.GetTextureScale(b); s.offset = m.GetTextureOffset(b);
            foreach (var n in Maps) if (m.HasProperty(n)) s.maps[n] = m.GetTexture(n);
            foreach (var (n, _) in Floats) if (m.HasProperty(n)) s.floats[n] = m.GetFloat(n);
            return s;
        }

        static string BaseName(Material m) => m.HasProperty(Base) ? Base : "_MainTex";

        internal void Restore(Material m)
        {
            string b = BaseName(m);
            m.SetTexture(b, baseMap); m.SetTextureScale(b, scale); m.SetTextureOffset(b, offset);
            foreach (var kv in maps) m.SetTexture(kv.Key, kv.Value);
            foreach (var kv in floats) m.SetFloat(kv.Key, kv.Value);
        }

        internal static void Wallpaper(Material m, Texture tex, Vector2 scale)
        {
            string b = BaseName(m);
            m.SetTexture(b, tex); m.SetTextureScale(b, scale); m.SetTextureOffset(b, Vector2.zero);
            foreach (var n in Maps) if (m.HasProperty(n)) m.SetTexture(n, null);
            foreach (var (n, v) in Floats) if (m.HasProperty(n)) m.SetFloat(n, v);
        }
    }
}
