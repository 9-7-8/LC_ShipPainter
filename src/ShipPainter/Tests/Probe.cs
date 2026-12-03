using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using BepInEx;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace ShipPainter.Tests
{
    /// <summary>Debug only, with --sp-probe (driven by the Modpack Builder smoke test, which makes a save, waits in orbit, then
    /// lands): can a tinted picture go on the ship's walls as an HDRP decal, and can the inside and outside be coloured apart?
    /// Writes BepInEx/ShipPainter-probe.txt and pictures ShipPainter-*.png.</summary>
    internal class Probe : MonoBehaviour
    {
        static readonly StringBuilder log = new StringBuilder();
        static string Dir => Paths.BepInExRootPath;

        internal static void StartIfAsked(BaseUnityPlugin plugin)
        {
            if (!Environment.GetCommandLineArgs().Contains("--sp-probe")) return;
            var go = new GameObject("SP-Probe") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            go.AddComponent<Probe>();
        }

        static void Note(string s) { log.AppendLine(s); Plugin.Log.LogInfo("[SP probe] " + s); File.WriteAllText(Path.Combine(Dir, "ShipPainter-probe.txt"), "RUNNING\n" + log); }

        IEnumerator Start()
        {
            StartOfRound sor = null;
            while ((sor = StartOfRound.Instance) == null || sor.localPlayerController == null) yield return new WaitForSecondsRealtime(0.5f);
            yield return new WaitForSecondsRealtime(3f);
            try { InOrbit(sor); } catch (Exception e) { Note("orbit failed: " + e); }
            for (float t = 0; t < 300 && !sor.shipHasLanded; t += 1f) yield return new WaitForSecondsRealtime(1f);
            yield return new WaitForSecondsRealtime(4f);
            try { Landed(sor); } catch (Exception e) { Note("landed failed: " + e); }
            File.WriteAllText(Path.Combine(Dir, "ShipPainter-probe.txt"), "DONE\n" + log);
        }

        static Renderer Find(string path) => GameObject.Find(path)?.GetComponent<Renderer>();

        void InOrbit(StartOfRound sor)
        {
            var ship = GameObject.Find("Environment/HangarShip");
            Note($"ship found: {ship != null}; renderers under it: {ship?.GetComponentsInChildren<Renderer>(true).Length}");
            var inside = Find("Environment/HangarShip/ShipInside");
            var hull = Find("Environment/HangarShip/ShipHull");
            Note($"ShipInside: {inside?.bounds} mats {string.Join(", ", inside?.sharedMaterials.Select(m => m?.name) ?? new string[0])}");
            Note($"ShipHull: {hull?.bounds} mats {string.Join(", ", hull?.sharedMaterials.Select(m => m?.name) ?? new string[0])}");
            var room = GameObject.Find("Environment/HangarShip/ShipInnerRoomBoundsTrigger")?.GetComponent<Collider>()?.bounds;
            Note($"inner room bounds: {room}");
            var b = room ?? inside.bounds;
            var c = b.center;
            var eye = new Vector3(c.x, b.min.y + 1.6f, c.z);

            // the four walls, from the middle of the room
            var dirs = new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
            Shoot("0-before", eye, dirs);

            // overlays: the ship's own triangles, sorted into inside walls / floor / ceiling / outside, each with our material
            foreach (var r in new[] { inside, hull })
            {
                var mf = r?.GetComponent<MeshFilter>();
                Note($"{r?.name}: mesh {mf?.sharedMesh?.name} readable={mf?.sharedMesh?.isReadable} submeshes={mf?.sharedMesh?.subMeshCount}");
            }
            var room2 = new Bounds(b.center, b.size + Vector3.one * 0.8f);
            var tex = TestPicture();
            var kinds = new[] { "wall", "floor", "ceiling", "outside" };
            var tints = new[] { new Color(1f, 0.6f, 0.8f), new Color(0.6f, 0.8f, 1f), new Color(1f, 0.9f, 0.5f), new Color(0.4f, 1f, 0.5f) };
            var parts = new System.Collections.Generic.Dictionary<string, (System.Collections.Generic.List<Vector3> v, System.Collections.Generic.List<Vector3> n, System.Collections.Generic.List<Vector2> uv, System.Collections.Generic.List<int> t)>();
            foreach (var k in kinds) parts[k] = (new System.Collections.Generic.List<Vector3>(), new System.Collections.Generic.List<Vector3>(), new System.Collections.Generic.List<Vector2>(), new System.Collections.Generic.List<int>());
            foreach (var r in new[] { inside, hull })
            {
                var mesh = r?.GetComponent<MeshFilter>()?.sharedMesh;
                if (mesh == null || !mesh.isReadable) continue;
                var verts = mesh.vertices; var tr = r.transform;
                for (int sm = 0; sm < mesh.subMeshCount; sm++)
                {
                    string matName = r.sharedMaterials[sm]?.name ?? "";
                    if (!matName.StartsWith("HangarShipRoomMetal") && !matName.StartsWith("HangarShipFloor") && !matName.StartsWith("HangarShipHull")) continue;
                    var tris = mesh.GetTriangles(sm);
                    for (int i = 0; i < tris.Length; i += 3)
                    {
                        var p0 = tr.TransformPoint(verts[tris[i]]); var p1 = tr.TransformPoint(verts[tris[i + 1]]); var p2 = tr.TransformPoint(verts[tris[i + 2]]);
                        var nrm = Vector3.Cross(p1 - p0, p2 - p0).normalized;
                        var mid = (p0 + p1 + p2) / 3f;
                        bool inRoom = room2.Contains(mid) && Vector3.Dot(nrm, b.center - mid) > 0;
                        string k = !inRoom ? "outside" : nrm.y > 0.7f ? "floor" : nrm.y < -0.7f ? "ceiling" : "wall";
                        var part = parts[k];
                        int start = part.v.Count;
                        foreach (var p in new[] { p0, p1, p2 })
                        {
                            part.v.Add(p + nrm * 0.004f); part.n.Add(nrm);
                            // planar, in metres: floors and ceilings by x,z; walls by their own horizontal direction and height
                            Vector2 uv = Mathf.Abs(nrm.y) > 0.7f ? new Vector2(p.x, p.z) : new Vector2(Mathf.Abs(nrm.x) > Mathf.Abs(nrm.z) ? p.z : p.x, p.y);
                            part.uv.Add(uv / 1.5f);
                        }
                        part.t.Add(start); part.t.Add(start + 1); part.t.Add(start + 2);
                    }
                }
            }
            var baseMat = inside.sharedMaterials.FirstOrDefault(m => m != null && m.name.StartsWith("HangarShipRoomMetal"));
            for (int i = 0; i < kinds.Length; i++)
            {
                var part = parts[kinds[i]];
                Note($"overlay {kinds[i]}: {part.t.Count / 3} triangles");
                if (part.t.Count == 0) continue;
                var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                m.SetVertices(part.v); m.SetNormals(part.n); m.SetUVs(0, part.uv); m.SetTriangles(part.t, 0); m.RecalculateBounds(); m.RecalculateTangents();
                var go = new GameObject("SP-Overlay-" + kinds[i]);
                go.transform.SetParent(ship.transform, false);
                go.transform.position = Vector3.zero; go.transform.rotation = Quaternion.identity; go.transform.localScale = Vector3.one;
                go.transform.SetParent(ship.transform, true);
                go.AddComponent<MeshFilter>().sharedMesh = m;
                var mr = go.AddComponent<MeshRenderer>();
                var mat = new Material(baseMat);
                mat.SetTexture("_BaseColorMap", tex); mat.SetTextureScale("_BaseColorMap", Vector2.one);
                mat.SetTexture("_NormalMap", null);
                mat.color = tints[i];
                mr.sharedMaterial = mat;
                go.layer = inside.gameObject.layer;
            }
            Shoot("1-overlay", eye, dirs);
            var hc = (hull ?? inside).bounds.center;
            Shoot("2-outside-orbit", hc, null, new[] { hc + new Vector3(0, 2f, 18f), hc + new Vector3(0, 2f, -18f), hc + new Vector3(24f, 3f, 0), hc + new Vector3(-24f, 3f, 0) });
        }

        void Landed(StartOfRound sor)
        {
            var hull = Find("Environment/HangarShip/ShipHull");
            var c = hull.bounds.center;
            Shoot("3-outside-landed", c, null, new[] { c + new Vector3(0, 2f, 18f), c + new Vector3(0, 2f, -18f), c + new Vector3(24f, 3f, 0), c + new Vector3(-24f, 3f, 0) });
            Note("landed: outside pictures taken");
        }

        /// <summary>Greys only, so the tint shows: a checkerboard with a big ring and a gradient band.</summary>
        static Texture2D TestPicture()
        {
            const int S = 512;
            var t = new Texture2D(S, S, TextureFormat.RGBA32, true);
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    bool check = ((x / 64) + (y / 64)) % 2 == 0;
                    float r = Mathf.Sqrt((x - S / 2f) * (x - S / 2f) + (y - S / 2f) * (y - S / 2f));
                    byte g = (byte)(check ? 235 : 150);
                    if (r > 150 && r < 190) g = 40;
                    if (y < 40) g = (byte)(x * 255 / S);
                    px[y * S + x] = new Color32(g, g, g, 255);
                }
            t.SetPixels32(px);
            t.Apply(true);
            t.wrapMode = TextureWrapMode.Repeat;
            return t;
        }

        /// <summary>Pictures from one spot looking each way, or from several spots looking at one point.</summary>
        static void Shoot(string name, Vector3 at, Vector3[] dirs, Vector3[] froms = null)
        {
            int n = froms?.Length ?? dirs.Length;
            foreach (var f in System.IO.Directory.GetFiles(Dir, $"ShipPainter-{name}-*.png")) File.Delete(f);
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject("SP-TestCam");
                var cam = go.AddComponent<Camera>();
                cam.fieldOfView = 75f; cam.nearClipPlane = 0.05f;
                var rt = new RenderTexture(960, 540, 24);
                cam.targetTexture = rt;
                if (froms != null) { go.transform.position = froms[i]; go.transform.LookAt(at); }
                else { go.transform.position = at; go.transform.rotation = Quaternion.LookRotation(dirs[i], Vector3.up); }
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(Dir, $"ShipPainter-{name}-{i}.png"), tex.EncodeToPNG());
                cam.targetTexture = null;
                Destroy(tex); Destroy(go); Destroy(rt);
            }
            Note($"pictures: {name} ({n})");
        }
    }
}
