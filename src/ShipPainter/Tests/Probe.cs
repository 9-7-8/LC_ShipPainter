using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using BepInEx;
using UnityEngine;

namespace ShipPainter.Tests
{
    /// <summary>Debug only, with --sp-probe (driven by the Modpack Builder smoke test, which makes a save, waits in orbit, then
    /// lands): checks the flat colours and takes pictures. Writes BepInEx/ShipPainter-probe.txt and ShipPainter-*.png.</summary>
    internal class Probe : MonoBehaviour
    {
        static readonly StringBuilder log = new StringBuilder();
        static int passed, failed;
        static string Dir => Paths.BepInExRootPath;

        internal static void StartIfAsked(BaseUnityPlugin plugin)
        {
            if (!Environment.GetCommandLineArgs().Contains("--sp-probe")) return;
            var go = new GameObject("SP-Probe") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            go.AddComponent<Probe>();
        }

        static void Write(string state) => File.WriteAllText(Path.Combine(Dir, "ShipPainter-probe.txt"), $"{state}\n{passed} passed, {failed} failed\n" + log);
        static void Note(string s) { log.AppendLine(s); Plugin.Log.LogInfo("[SP test] " + s); Write("RUNNING"); }
        static void Check(string what, bool ok, string detail = "") { if (ok) passed++; else failed++; Note($"{(ok ? "PASS" : "FAIL")} {what}{(detail != "" ? " (" + detail + ")" : "")}"); }

        static void Set(Surface s, string hex) => Settings.Colours[s].Value = hex;

        IEnumerator Start()
        {
            foreach (var f in Directory.GetFiles(Dir, "ShipPainter-*.png")) File.Delete(f);
            StartOfRound sor = null;
            while ((sor = StartOfRound.Instance) == null || sor.localPlayerController == null) yield return new WaitForSecondsRealtime(0.5f);
            yield return new WaitForSecondsRealtime(2f);
            try { InOrbit(); } catch (Exception e) { Check("orbit part ran", false, e.ToString()); }
            yield return Painter_();
            for (float t = 0; t < 300 && !sor.shipHasLanded; t += 1f) yield return new WaitForSecondsRealtime(1f);
            yield return new WaitForSecondsRealtime(4f);
            yield return Landed();
            foreach (var s in Surfaces.All) Set(s, "");
            foreach (var l in Settings.Lights) l.Value = "";
            Write("DONE");
        }

        static Bounds Room() => GameObject.Find(Painter.Ship + "/ShipInnerRoomBoundsTrigger").GetComponent<Collider>().bounds;
        static Material[] Mats(string path) => GameObject.Find(Painter.Ship + "/" + path)?.GetComponent<Renderer>()?.sharedMaterials ?? new Material[0];

        void InOrbit()
        {
            Check("the ship was split into painted pieces", Painter.Pieces > 0, $"{Painter.Pieces} pieces");
            var names = Mats("ShipInside").Concat(Mats("ShipHull")).Select(m => m?.name ?? "").ToList();
            foreach (var s in Surfaces.All)
                Check($"there is a piece for {Surfaces.Label(s)}", names.Any(n => n.Contains("(" + Surfaces.Label(s) + ",")));
            // how long the split takes (once per lobby)
            var sw = Stopwatch.StartNew();
            Painter.OnShipLoaded(); // same ship: only paints again
            Note($"painting again took {sw.Elapsed.TotalMilliseconds:0.00} ms");

            var b = Room();
            var eye = new Vector3(b.center.x, b.min.y + 1.6f, b.center.z);
            var dirs = new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
            Shoot("0-game", eye, dirs);

            var beams = GameObject.Find(Painter.Ship + "/ShipSupportBeams")?.GetComponent<Renderer>()?.sharedMaterial;
            var beamsBefore = beams != null ? beams.color : Color.clear;
            sw.Restart();
            Set(Surface.Walls, "#FF8CC8"); Set(Surface.Floor, "#7FB2FF"); Set(Surface.Ceiling, "#FFE680"); Set(Surface.Outside, "#5CE070");
            Settings.Lights[0].Value = "#FF6060"; Settings.Lights[3].Value = "#6060FF";
            Note($"setting 6 colours (each repaints) took {sw.Elapsed.TotalMilliseconds:0.00} ms");
            var mats = Mats("ShipInside").Concat(Mats("ShipHull")).ToList();
            Color Of(Surface s) => mats.First(m => m.name.Contains("(" + Surfaces.Label(s) + ",")).color;
            Check("inside walls are pink", Close(Of(Surface.Walls), "#FF8CC8"), Of(Surface.Walls).ToString());
            Check("floor is blue", Close(Of(Surface.Floor), "#7FB2FF"), Of(Surface.Floor).ToString());
            Check("outside is green", Close(Of(Surface.Outside), "#5CE070"), Of(Surface.Outside).ToString());
            Check("the support beams (same game material, not ours) keep their colour", beams == null || beams.color == beamsBefore, beams?.color.ToString());
            var l1 = GameObject.Find(Painter.LightPaths[0])?.GetComponent<Light>();
            Check("light 1 is red", l1 != null && Close(l1.color, "#FF6060"), l1?.color.ToString());
            Shoot("1-painted", eye, dirs);

            Set(Surface.Walls, "");
            Check("empty puts the game's colour back", !Close(Of(Surface.Walls), "#FF8CC8"), Of(Surface.Walls).ToString());
            Set(Surface.Walls, "not a colour");
            Check("a wrong value keeps the game's colour", !Close(Of(Surface.Walls), "#FF8CC8"));
            Set(Surface.Walls, "FF8CC8");
            Check("a hex code without # works", Close(Of(Surface.Walls), "#FF8CC8"));
        }

        /// <summary>The in-game painter, driven as a player would: pause menu, Paint ship, pick a row, pick a colour, Back.</summary>
        IEnumerator Painter_()
        {
            var qm = StartOfRound.Instance.localPlayerController.quickMenuManager;
            var b = PaintScreen.Button;
            Check("there is a Paint ship button in the pause menu", b != null);
            if (b == null) yield break;
            var label = b.GetComponentInChildren<TMPro.TextMeshProUGUI>(true)?.text;
            Check("it reads \"> Paint ship\"", label == "> Paint ship", label);
            var ys = qm.mainButtonsPanel.GetComponentsInChildren<UnityEngine.UI.Button>(true).Select(x => ((RectTransform)x.transform).anchoredPosition.y).ToList();
            Check("no two pause-menu buttons are in the same place", ys.Distinct().Count() == ys.Count, string.Join(", ", ys.Select(y => y.ToString("0"))));
            var quit = qm.mainButtonsPanel.transform.Find("Quit");
            Check("it sits just above Quit", quit != null && ((RectTransform)b.transform).anchoredPosition.y > ((RectTransform)quit.transform).anchoredPosition.y);

            // look at a wall first, as the hint says
            var cam = StartOfRound.Instance.localPlayerController.gameplayCamera;
            var room = Room();
            cam.transform.LookAt(new Vector3(room.max.x, room.center.y, room.center.z));
            qm.OpenQuickMenu();
            yield return null;
            yield return Screen("3-pause-menu");
            b.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return null;
            Check("the button opens the painter", PaintScreen.IsOpen);
            Check("the pause menu's buttons hide while it's open", !qm.mainButtonsPanel.activeSelf);
            var cfg = Settings.File.ConfigFilePath;
            PaintScreen.Select(0);
            var sw = Stopwatch.StartNew();
            for (int i = 0; i < 30; i++) PaintScreen.SetColour("#" + ColorUtility.ToHtmlStringRGB(Color.HSVToRGB(i / 30f, 0.6f, 1f)));
            Note($"30 colour changes (like a drag) took {sw.Elapsed.TotalMilliseconds:0.00} ms");
            PaintScreen.SetColour("#C080FF");
            Check("the inside walls take the picked colour", Close(Painter.Shown(Surface.Walls), "#C080FF"));
            Check("the settings file isn't written while painting", !File.ReadAllText(cfg).Contains("C080FF"));
            PaintScreen.Select(4); PaintScreen.SelectLight(0);
            PaintScreen.SetColour("#80FFC0");
            Check("Lights / All paints all six lights", Enumerable.Range(0, 6).All(i => Close(Painter.LightShown(i), "#80FFC0")));
            PaintScreen.SelectLight(2);
            PaintScreen.SetColour("");
            Check("Game's colour on light 2 only resets that one", !Close(Painter.LightShown(1), "#80FFC0") && Close(Painter.LightShown(0), "#80FFC0"));
            PaintScreen.Select(0);
            yield return null;
            yield return Screen("4-painter");
            var back = GameObject.Find("ShipPainterScreen/Panel/Back") ?? FindIn(qm.menuContainer.transform, "Back");
            back?.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return null;
            Check("Back closes the painter and shows the pause menu again", !PaintScreen.IsOpen && qm.mainButtonsPanel.activeSelf);
            Check("closing saves the paint job to the settings file", File.ReadAllText(cfg).Contains("C080FF"));
            PaintScreen.Button.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return null;
            qm.CloseQuickMenu();
            Check("closing the pause menu closes the painter too", !PaintScreen.IsOpen);
            foreach (var s in Surfaces.All) Set(s, "");
            foreach (var l in Settings.Lights) l.Value = "";
        }

        static GameObject FindIn(Transform t, string name)
        {
            foreach (var x in t.GetComponentsInChildren<Transform>(true)) if (x.name == name && x.parent.name == "Panel") return x.gameObject;
            return null;
        }

        /// <summary>The whole screen, menus included.</summary>
        static IEnumerator Screen(string name)
        {
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(Dir, $"ShipPainter-{name}.png"), tex.EncodeToPNG());
            Destroy(tex);
            Note($"picture: {name}");
        }

        /// <summary>Outside, through the player's own camera (a bare test camera draws the ship's outside wrongly): the player is
        /// moved to the ground beside the ship, looks at it, and the camera's own picture is saved.</summary>
        IEnumerator Landed()
        {
            var player = StartOfRound.Instance.localPlayerController;
            var cam = player.gameplayCamera;
            var ship = GameObject.Find(Painter.Ship).transform;
            var c = GameObject.Find(Painter.Ship + "/ShipInside").GetComponent<Renderer>().bounds.center;
            var sides = new[] { ship.forward, -ship.forward, ship.right, -ship.right };
            for (int i = 0; i < sides.Length; i++)
            {
                var spot = c + sides[i] * 14f + Vector3.up * 20f;
                if (!Physics.Raycast(spot, Vector3.down, out var hit, 60f, StartOfRound.Instance.collidersAndRoomMaskAndDefault)) { Note($"side {i}: no ground"); continue; }
                player.TeleportPlayer(hit.point + Vector3.up * 0.2f);
                yield return new WaitForSecondsRealtime(1f);
                cam.transform.LookAt(c);
                cam.Render();
                var rt = cam.targetTexture;
                if (rt == null) { Note("the player's camera has no picture of its own"); yield break; }
                RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(Dir, $"ShipPainter-2-outside-{i}.png"), tex.EncodeToPNG());
                Destroy(tex);
            }
            Note("pictures: 2-outside, from the player's camera");
            Check("still painted after landing", Painter.Pieces > 0);
        }

        static bool Close(Color a, string hex) { ColorUtility.TryParseHtmlString(hex, out var b); return Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.02f; }

        /// <summary>Pictures from one spot looking each way, or from several spots looking at one point.</summary>
        static void Shoot(string name, Vector3 at, Vector3[] dirs, Vector3[] froms = null)
        {
            int n = froms?.Length ?? dirs.Length;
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
