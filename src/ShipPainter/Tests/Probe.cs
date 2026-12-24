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

        /// <summary>Every model on the ship that is drawn, with its path, materials, size and whether it is ours: for other ship mods.</summary>
        static void DumpRenderers()
        {
            var ship = GameObject.Find(Painter.Ship);
            if (ship == null) return;
            var sb = new System.Text.StringBuilder();
            foreach (var r in ship.GetComponentsInChildren<MeshRenderer>(false))
            {
                if (!r.enabled) continue;
                var path = r.name; for (var t = r.transform.parent; t != null && t != ship.transform; t = t.parent) path = t.name + "/" + path;
                var mf = r.GetComponent<MeshFilter>();
                sb.AppendLine($"{path} | {string.Join(", ", r.sharedMaterials.Select(m => m == null ? "null" : m.name + " [" + (m.shader != null ? m.shader.name : "") + "]"))} | size {r.bounds.size} | verts {(mf != null && mf.sharedMesh != null ? mf.sharedMesh.vertexCount : 0)} | readable {(mf != null && mf.sharedMesh != null && mf.sharedMesh.isReadable)}");
            }
            File.WriteAllText(Path.Combine(Dir, "ShipPainter-renderers.txt"), sb.ToString());
        }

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
            try { SharedJob(); } catch (Exception e) { Check("share code part ran", false, e.ToString()); }
            try { PartsTest(); } catch (Exception e) { Check("parts part ran", false, e.ToString()); }
            yield return ChuteTest();
            yield return PatternsTest();
            for (float t = 0; t < 300 && !sor.shipHasLanded; t += 1f) yield return new WaitForSecondsRealtime(1f);
            yield return new WaitForSecondsRealtime(4f);
            yield return Landed();
            try { SaveTest(); } catch (Exception e) { Check("save part ran", false, e.ToString()); }
            try { ApiTest(); } catch (Exception e) { Check("API part ran", false, e.ToString()); }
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
            DumpRenderers();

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
            // what is actually drawn: every visible model in ShipInside and other mods' ships (ShipWindows, Wider Ship, 2 Story Ship) has our pieces
            var shown = Painter.Candidates().Where(r => r != null && r.enabled && r.gameObject.activeInHierarchy && r.name != "ShipHull"
                && r.sharedMaterials.Any(m => m != null && (m.name.StartsWith("HangarShipRoomMetal") || m.name.StartsWith("HangarShipFloor") || m.name.StartsWith("HangarShipHull")))).ToList();
            var unpainted = shown.Where(r => !r.sharedMaterials.Any(m => m != null && m.name.Contains("Ship Painter"))).Select(r => r.name).ToList();
            Check("every visible wall model in the ship is painted", shown.Count > 0 && unpainted.Count == 0,
                $"{shown.Count} visible: {string.Join(", ", shown.Select(r => r.name))}" + (unpainted.Count > 0 ? "; not painted: " + string.Join(", ", unpainted) : ""));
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
            // the style book (lethal-company/STYLEBOOK.md): the game's terminal font in capitals, the one orange
            var term = UnityEngine.Object.FindObjectOfType<Terminal>()?.screenText?.textComponent?.font;
            var texts = GameObject.Find("ShipPainterScreen")?.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true) ?? new TMPro.TextMeshProUGUI[0];
            Check("the painter's text uses the terminal's font", term != null && texts.Length > 0 && texts.All(t => t.font == term),
                string.Join(", ", texts.Where(t => t.font != term).Select(t => t.font?.name).Distinct()) + " / terminal: " + term?.name);
            Check("the painter's text is in capitals with no bold or italics", texts.All(t => t.fontStyle == TMPro.FontStyles.UpperCase));
            var swatchLabels = texts.Where(t => t.transform.parent.name == "Swatch").ToList();
            var odd = texts.Except(swatchLabels).Where(t => t.color != Ui.Orange && t.color != Ui.Disabled && t.color != Color.black).ToList();
            Check("the painter's text is the orange (black on the selected row)", odd.Count == 0, string.Join(", ", odd.Select(t => t.text + " " + t.color)));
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

        /// <summary>Share codes, Copy/Paste code, and what a guest sees (the host's paint job, their own while painting, or their own
        /// with the setting off). Sending between two real players needs the 2-client test.</summary>
        void SharedJob()
        {
            Set(Surface.Walls, "#FF8CC8"); Set(Surface.Floor, ""); Set(Surface.Ceiling, "#102030"); Set(Surface.Outside, "");
            foreach (var l in Settings.Lights) l.Value = "";
            Settings.Lights[5].Value = "#ABCDEF";
            var code = PaintJob.FromSettings().ToCode();
            Note("share code: " + code);
            Check("a share code reads back the same", PaintJob.TryParse(code, out var back) && back.ToCode() == code
                && Close(back.Surface(Surface.Walls).Value, "#FF8CC8") && back.Surface(Surface.Floor) == null && Close(back.Light(5).Value, "#ABCDEF"));
            Check("an empty paint job has a code too", PaintJob.TryParse(new PaintJob().ToCode(), out var empty) && empty.Surface(Surface.Walls) == null);
            Check("junk isn't taken as a code", !PaintJob.TryParse("hello", out _) && !PaintJob.TryParse("SP1-!!", out _) && !PaintJob.TryParse("SP1-AQ", out _));
            Check("spaces around a code are fine", PaintJob.TryParse("  " + code + " \n", out _));
            // a later version that adds more after the colours still gives the colours
            var b64 = code.Substring(4).Replace('-', '+').Replace('_', '/');
            var bytes = Convert.FromBase64String(b64 + new string('=', (4 - b64.Length % 4) % 4)).ToList();
            bytes[0] = 3; bytes.AddRange(new byte[] { 0, 0, 0, 0, 9, 9, 9 });
            Check("a newer version's code still gives its colours", PaintJob.TryParse("SP1-" + Convert.ToBase64String(bytes.ToArray()).TrimEnd('=').Replace('+', '-').Replace('/', '_'), out var newer)
                && Close(newer.Surface(Surface.Walls).Value, "#FF8CC8"));

            PaintScreen.Copy();
            Check("Copy code puts the code on the clipboard", GUIUtility.systemCopyBuffer == code, GUIUtility.systemCopyBuffer);
            foreach (var su in Surfaces.All) Set(su, "");
            Settings.Lights[5].Value = "";
            PaintScreen.Paste();
            Check("Paste code makes it this player's paint job", Settings.Colours[Surface.Walls].Value == "#FF8CC8" && Settings.Lights[5].Value == "#ABCDEF"
                && Close(Painter.Shown(Surface.Walls), "#FF8CC8"));
            GUIUtility.systemCopyBuffer = "not a code";
            PaintScreen.Paste();
            Check("pasting something else changes nothing", Settings.Colours[Surface.Walls].Value == "#FF8CC8");

            // as a guest: the host's walls are blue, ours pink
            var host = new PaintJob();
            host.Surfaces[(int)Surface.Walls] = new Color32(0x30, 0x60, 0xFF, 255);
            HostPaint.PretendGuest = true;
            HostPaint.LastMine = null;
            HostPaint.PretendReceived(host.ToCode());
            Check("a guest sees the host's paint job", Close(Painter.Shown(Surface.Walls), "#3060FF"), Painter.Shown(Surface.Walls).ToString());
            Check("the host's unpainted parts show the game's own, not the guest's", !Close(Painter.Shown(Surface.Ceiling), "#102030"));
            PaintScreen.Open();
            Check("the painter opens on the lobby's look", Settings.Colours[Surface.Walls].Value.Equals("#3060FF", StringComparison.OrdinalIgnoreCase)
                && Close(Painter.Shown(Surface.Walls), "#3060FF"), Settings.Colours[Surface.Walls].Value);
            PaintScreen.Close();
            Check("closing it without painting puts the guest's own settings back", Settings.Colours[Surface.Walls].Value == "#FF8CC8", Settings.Colours[Surface.Walls].Value);
            Check("after painting, the guest sees the host's again", Close(Painter.Shown(Surface.Walls), "#3060FF"));
            Settings.ShowHosts.Value = false;
            Check("with Show the host's paint job off, a guest sees their own", Close(Painter.Shown(Surface.Walls), "#FF8CC8"));
            Settings.ShowHosts.Value = true;
            Check("and on again, the host's", Close(Painter.Shown(Surface.Walls), "#3060FF"));
            Check("opening and closing the painter, or switching Show the lobby's paint job, sends nothing", HostPaint.LastMine == null);
            PaintScreen.Open();
            Set(Surface.Floor, "#22AA44");
            Check("while painting, a guest's changes aren't sent yet", HostPaint.LastMine == null);
            PaintScreen.Close();
            Check("closing the painter with changes sends the guest's paint job to the host", HostPaint.LastMine == PaintJob.FromSettings().ToCode());
            Check("and the guest sees it as the lobby's straight away: the lobby's walls with its new floor", Close(Painter.Shown(Surface.Walls), "#3060FF") && Close(Painter.Shown(Surface.Floor), "#22AA44"));
            Check("having painted, the lobby's look is now the guest's own", Settings.Colours[Surface.Walls].Value.Equals("#3060FF", StringComparison.OrdinalIgnoreCase) && Settings.Colours[Surface.Floor].Value == "#22AA44");
            HostPaint.PretendReceived(host.ToCode());
            Check("then the host's (or another guest's) newer paint job replaces it", Close(Painter.Shown(Surface.Walls), "#3060FF") && !Close(Painter.Shown(Surface.Floor), "#22AA44"));
            HostPaint.LastMine = null;
            Set(Surface.Ceiling, "#405060");
            Check("a change made outside the painter is sent too", HostPaint.LastMine == PaintJob.FromSettings().ToCode() && Close(Painter.Shown(Surface.Ceiling), "#405060"));
            HostPaint.PretendReceived(host.ToCode());
            Settings.ShowHosts.Value = false;
            HostPaint.LastMine = null;
            Set(Surface.Ceiling, "#506070");
            Check("with Show the lobby's paint job off, a guest's changes aren't sent", HostPaint.LastMine == null);
            Settings.ShowHosts.Value = true;
            HostPaint.PretendGuest = false;
            HostPaint.Forget();
            Painter.ApplyAll();
            foreach (var su in Surfaces.All) Set(su, "");
            foreach (var l in Settings.Lights) l.Value = "";
        }

        /// <summary>The ship's other parts: each found, painted on its own (not the same game material elsewhere), reset, in codes.</summary>
        /// <summary>ShipInventory's chute (5im) and the code's extension block (0.3.0).</summary>
        IEnumerator ChuteTest()
        {
            // codes: a chute colour survives a round trip; a code without it reads as before
            var job = PaintJob.FromSettings();
            Settings.PartColours[Parts.ChuteIndex].Value = "#E040A0";
            var withChute = PaintJob.FromSettings();
            string code = withChute.ToCode();
            Check("a code with the chute's colour reads back", PaintJob.TryParse(code, out var back) && back.Part(Parts.ChuteIndex) is Color c0 && Close(c0, "#E040A0"), code);
            byte[] Bytes(string k) { var x = k.Substring(4).Replace('-', '+').Replace('_', '/'); return Convert.FromBase64String(x + new string('=', (4 - x.Length % 4) % 4)); }
            byte[] oldBytes = Bytes(job.ToCode()), newBytes = Bytes(code);
            Check("the chute's colour is after the patterns (older versions read the rest)",
                newBytes.Length > oldBytes.Length && oldBytes.Select((x, i) => newBytes[i] == x).All(x => x), $"{oldBytes.Length} -> {newBytes.Length} bytes");
            bool installed = BepInEx.Bootstrap.Chainloader.PluginInfos.TryGetValue(ChutePaint.Guid, out var shipInventory);
            var type = installed ? shipInventory.Instance.GetType().Assembly.GetType("ShipInventoryUpdated.Scripts.ChuteRetrieve") : null;
            if (installed) Check("ShipInventory is installed: its chute's class was found at start-up", ChutePaint.Found && type != null);
            if (type == null) { Note("ShipInventory isn't installed: chute painting not checked"); Settings.PartColours[Parts.ChuteIndex].Value = ""; yield break; }
            UnityEngine.Object chute = null;
            for (float t = 0; t < 20 && (chute = UnityEngine.Object.FindObjectOfType(type)) == null; t += 1f) yield return new WaitForSecondsRealtime(1f);
            if (chute == null) { Note("no chute in the ship (not unlocked): chute painting not checked"); Settings.PartColours[Parts.ChuteIndex].Value = ""; yield break; }
            Painter.ApplyAll();
            var rs = ((Component)chute).GetComponentsInChildren<Renderer>(true);
            var painted = rs.SelectMany(r => r.sharedMaterials).Where(m => m != null && m.name.Contains("ShipInventory chute")).ToList();
            Check("the chute's materials are Ship Painter's copies", painted.Count > 0, $"{painted.Count} of {rs.Sum(r => r.sharedMaterials.Length)}");
            Check("the chute takes its colour", painted.Count > 0 && painted.All(m => Close(m.color, "#E040A0")));
            var at = ((Component)chute).transform.position;
            Shoot("chute-pink", at + Vector3.up * 0.5f, new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right }, null);
            Settings.PartColours[Parts.ChuteIndex].Value = "";
            Painter.ApplyAll();
            Check("unpainted, the chute has the game's colour again", painted.Count > 0 && painted.All(m => !Close(m.color, "#E040A0")));
        }

        /// <summary>5io: the paint job is kept in the save, read back when hosting it, and removed when fired.</summary>
        void SaveTest()
        {
            string file = GameNetworkManager.Instance.currentSaveFileName;
            Set(Surface.Walls, "#30C0A0");
            SaveBound.Saved();
            Check("the paint job is in the save file", ES3.KeyExists(SaveBound.Key, file), ES3.Load(SaveBound.Key, file, ""));
            Set(Surface.Walls, "");
            HostPaint.Init();   // as at the start of a lobby: reads the save, then the lobby takes the paint job
            Painter.ApplyAll();
            Check("hosting a painted save paints the ship as saved", Settings.Colours[Surface.Walls].Value == "#30C0A0", Settings.Colours[Surface.Walls].Value);
            Check("the lobby shows it", Close(Painter.Shown(Surface.Walls), "#30C0A0"), Painter.Shown(Surface.Walls).ToString());
            SaveBound.Fired();
            Check("fired: the save's paint job is gone", !ES3.KeyExists(SaveBound.Key, file));
            Check("fired: the walls have the game's colour", Settings.Colours[Surface.Walls].Value == "", Settings.Colours[Surface.Walls].Value);
            Check("fired: the lobby shows the game's colour too", !Close(Painter.Shown(Surface.Walls), "#30C0A0"), Painter.Shown(Surface.Walls).ToString());
        }

        /// <summary>5hr: the public API.</summary>
        void ApiTest()
        {
            int heard = 0;
            System.Action listener = () => heard++;
            Api.Repainted += listener;
            Set(Surface.Floor, "#2040E0");
            string code = Api.CurrentCode;
            Check("Api.CurrentCode is a share code with the floor's colour", PaintJob.TryParse(code, out var j) && j.Surface(Surface.Floor) is Color f && Close(f, "#2040E0"), code);
            Check("Api.Repainted was raised", heard > 0, heard.ToString());
            Check("Api.ColourOf reads the floor", Close(Api.ColourOf(Api.ShipSurface.Floor), "#2040E0"));
            Set(Surface.Floor, "");
            Check("Api.Apply takes a code back", Api.Apply(code) && Settings.Colours[Surface.Floor].Value == "#2040E0" && Close(Painter.Shown(Surface.Floor), "#2040E0"));
            Check("Api.Apply refuses junk", !Api.Apply("not a code"));
            Api.Repainted -= listener;
            Set(Surface.Floor, "");
        }

        void PartsTest()
        {
            var missing = Enumerable.Range(0, Parts.All.Length).Where(i => Parts.All[i].Paths.Length > 0 && !Painter.PartFound(i)).Select(i => Parts.All[i].Label).ToList();
            Check("every part is found in the ship", missing.Count == 0, missing.Count == 0 ? $"{Painter.PartMaterials} materials" : "missing: " + string.Join(", ", missing));
            int doors = Array.FindIndex(Parts.All, p => p.Key == "Doors"), panel = Array.FindIndex(Parts.All, p => p.Key == "DoorPanel");
            var charger = GameObject.Find(Painter.Ship + "/ShipModels2b/ChargeStation")?.GetComponent<Renderer>();
            Color RubberOn(Renderer r) => r.sharedMaterials.First(m => m != null && Parts.BaseName(m) == "BlackRubber").color;
            var chargerRubber = charger != null ? RubberOn(charger) : Color.clear;
            var gameRubber = Resources.FindObjectsOfTypeAll<Material>().FirstOrDefault(m => m.name == "BlackRubber");
            var gameRubberColour = gameRubber != null ? gameRubber.color : Color.clear;
            Settings.PartColours[doors].Value = "#E040A0";
            Settings.PartColours[panel].Value = "#40E0FF";
            var door = GameObject.Find(Painter.Ship + "/AnimatedShipDoor/HangarDoorLeft (1)")?.GetComponent<Renderer>();
            Check("the doors take their colour", door != null && door.sharedMaterials.Any(m => Close(m.color, "#E040A0")));
            Check("the door buttons take theirs", Close(Painter.PartShown(panel), "#40E0FF"));
            Check("the charger's black rubber (same game material) doesn't change", charger == null || RubberOn(charger) == chargerRubber, charger == null ? "no charger" : RubberOn(charger).ToString());
            Check("the game's own BlackRubber material (used outside the ship too) doesn't change", gameRubber == null || gameRubber.color == gameRubberColour);
            for (int i = 0; i < Parts.All.Length; i++) Settings.PartColours[i].Value = "#" + ColorUtility.ToHtmlStringRGB(Color.HSVToRGB(i / (float)Parts.All.Length, 0.7f, 1f));
            var b = Room();
            Shoot("5-parts", new Vector3(b.center.x, b.min.y + 1.6f, b.center.z), new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back });
            var code = PaintJob.FromSettings().ToCode();
            Check("parts are in the share code", PaintJob.TryParse(code, out var job) && Close(job.Part(doors).Value, "#" + ColorUtility.ToHtmlStringRGB(Color.HSVToRGB(doors / (float)Parts.All.Length, 0.7f, 1f))), code);
            Settings.PartColours[doors].Value = "";
            Check("Game's colour puts the doors back", door != null && !door.sharedMaterials.Any(m => Close(m.color, "#E040A0")) && !Close(Painter.PartShown(doors), "#" + ColorUtility.ToHtmlStringRGB(Color.HSVToRGB(doors / (float)Parts.All.Length, 0.7f, 1f))));
            foreach (var p in Settings.PartColours) p.Value = "";
        }

        const string TestPicture = "sp-test-picture.png";

        /// <summary>Patterns and pictures on the big surfaces: shown, in share codes, a picture through the same pieces a guest
        /// gets, back to the game's own texture, and how long it all takes.</summary>
        IEnumerator PatternsTest()
        {
            var b = Room();
            var eye = new Vector3(b.center.x, b.min.y + 1.6f, b.center.z);
            var dirs = new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
            Material WallMat() => Mats("ShipInside").First(m => m.name.Contains("(Inside walls,"));
            var gameWallTex = WallMat().GetTexture("_BaseColorMap");
            var mf = GameObject.Find(Painter.Ship + "/ShipInside").GetComponent<MeshFilter>();
            var uvBefore = mf.sharedMesh.uv;

            Set(Surface.Walls, "#FF9CD0"); Set(Surface.Floor, "#A0703C"); Set(Surface.Ceiling, "#30406A");
            var sw = Stopwatch.StartNew();
            Settings.PatternOf[Surface.Walls].Value = "Hearts";
            Note($"first pattern (made in code, UVs swapped) took {sw.Elapsed.TotalMilliseconds:0.00} ms");
            Settings.PatternOf[Surface.Floor].Value = "Planks";
            Settings.PatternOf[Surface.Ceiling].Value = "Stars";
            Settings.SizeOf[Surface.Ceiling].Value = "Medium";
            var wallTex = WallMat().GetTexture("_BaseColorMap");
            Check("the walls show the Hearts pattern", wallTex != null && wallTex.name.Contains("Hearts") && Painter.PatternShown(Surface.Walls) == wallTex, wallTex?.name);
            Check("the floor shows wood planks", Painter.PatternShown(Surface.Floor)?.name.Contains("Planks") == true);
            Check("the walls keep their colour as a tint", Close(WallMat().color, "#FF9CD0"));
            Check("the mesh's UVs swapped to flat ones for those surfaces", !mf.sharedMesh.uv.SequenceEqual(uvBefore));
            Check("the normal map is off under a pattern", WallMat().GetTexture("_NormalMap") == null);
            Shoot("6-patterns", eye, dirs);
            Settings.PatternOf[Surface.Walls].Value = "Wainscot";
            Settings.PatternOf[Surface.Floor].Value = "Checks";
            Shoot("6-wainscot", eye, dirs);

            sw.Restart();
            foreach (var p in Patterns.All) Settings.PatternOf[Surface.Walls].Value = p.ToString();
            Note($"going through all {Patterns.All.Length} patterns on the walls took {sw.Elapsed.TotalMilliseconds:0.00} ms (each made once)");
            sw.Restart();
            foreach (var p in Patterns.All) Settings.PatternOf[Surface.Walls].Value = p.ToString();
            Note($"and again, already made: {sw.Elapsed.TotalMilliseconds:0.00} ms");

            // a picture of our own, bigger than the cap, so it gets shrunk
            var pic = new Texture2D(1600, 900, TextureFormat.RGBA32, false);
            var px = new Color32[1600 * 900];
            for (int y = 0; y < 900; y++)
                for (int x = 0; x < 1600; x++)
                {
                    float dx = x - 800, dy = y - 450;
                    bool ring = Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - 300) < 40;
                    px[y * 1600 + x] = ring ? new Color32(255, 255, 255, 255) : (Color32)Color.HSVToRGB((x + y) / 2500f % 1f, 0.5f, 1f);
                }
            pic.SetPixels32(px); pic.Apply();
            Pictures.MakeFolder();
            var picPath = Path.Combine(Pictures.Folder, TestPicture);
            File.WriteAllBytes(picPath, pic.EncodeToPNG());
            Destroy(pic);
            Check("the picture shows in the painter's choices", Pictures.Files().Contains(TestPicture));
            Set(Surface.Walls, "#FFFFFF");
            Settings.SizeOf[Surface.Walls].Value = "Huge";
            sw.Restart();
            Settings.PatternOf[Surface.Walls].Value = Settings.PicturePrefix + TestPicture;
            Note($"a 1600x900 picture, read, shrunk and shown, took {sw.Elapsed.TotalMilliseconds:0} ms (once)");
            var shown = Painter.PatternShown(Surface.Walls) as Texture2D;
            Check("the walls show the picture, shrunk to 1024 wide", shown != null && shown.width == 1024 && shown.height == 576, shown != null ? $"{shown.width}x{shown.height}" : "none");
            sw.Restart();
            for (int i = 0; i < 30; i++) Set(Surface.Walls, "#" + ColorUtility.ToHtmlStringRGB(Color.HSVToRGB(i / 30f, 0.3f, 1f)));
            Note($"30 colour changes with a picture on took {sw.Elapsed.TotalMilliseconds:0.00} ms");
            Set(Surface.Walls, "#FFFFFF");
            Shoot("7-picture", eye, dirs);

            var job = PaintJob.FromSettings();
            var code = job.ToCode();
            Note("share code with patterns and a picture: " + code);
            var hash = job.Looks[(int)Surface.Walls].Hash;
            Check("the code reads back with the patterns and the picture", PaintJob.TryParse(code, out var back) && back.ToCode() == code
                && back.Looks[(int)Surface.Walls].IsPicture && back.Looks[(int)Surface.Walls].Hash == hash
                && back.Looks[(int)Surface.Floor].Pattern == PatternId.Checks && back.Looks[(int)Surface.Ceiling].Size == 2, code);
            PaintScreen.Paste();   // clipboard is "not a code" here: nothing changes
            GUIUtility.systemCopyBuffer = code;
            foreach (var su in Surfaces.All) Settings.PatternOf[su].Value = "";
            PaintScreen.Paste();
            Check("pasting it finds the picture in the folder by its hash", Settings.PatternOf[Surface.Walls].Value == Settings.PicturePrefix + TestPicture
                && Settings.PatternOf[Surface.Floor].Value == "Checks", Settings.PatternOf[Surface.Walls].Value);

            // as a guest who doesn't have the picture: the host's job arrives, then the picture in pieces
            var entry = Pictures.ByHash(hash);
            var jpg = entry.Jpg;
            foreach (var su in Surfaces.All) Settings.PatternOf[su].Value = "";
            Pictures.Forget(hash);
            HostPaint.PretendGuest = true;
            HostPaint.PretendReceived(code);
            Check("before the picture arrives, the guest's walls have no picture", Painter.PatternShown(Surface.Walls) == null);
            Check("the floor pattern shows straight away", Painter.PatternShown(Surface.Floor) != null);
            var pieces = PictureShare.Loopback(new Pictures.Entry { Hash = hash, Jpg = jpg });
            shown = Painter.PatternShown(Surface.Walls) as Texture2D;
            Check("the picture arrives in pieces and shows", pieces > 1 && shown != null && Pictures.ByHash(hash) != null, $"{pieces} pieces of 4000 bytes, {jpg.Length / 1024} KB");
            HostPaint.PretendGuest = false;
            HostPaint.Forget();
            Painter.ApplyAll();

            // the painter's pattern row
            var qm = StartOfRound.Instance.localPlayerController.quickMenuManager;
            var cam = StartOfRound.Instance.localPlayerController.gameplayCamera;
            cam.transform.LookAt(new Vector3(b.max.x, b.center.y, b.center.z));
            Settings.PatternOf[Surface.Walls].Value = "";
            qm.OpenQuickMenu();
            PaintScreen.Open();
            PaintScreen.Select(0);
            PaintScreen.NextPattern(1);
            Check("> picks the first pattern", Settings.PatternOf[Surface.Walls].Value == Patterns.All[0].ToString(), Settings.PatternOf[Surface.Walls].Value);
            PaintScreen.NextPattern(-1); PaintScreen.NextPattern(-1);
            Check("< from no pattern goes round to the last picture", Settings.PatternOf[Surface.Walls].Value == Settings.PicturePrefix + Pictures.Files().Last(), Settings.PatternOf[Surface.Walls].Value);
            Settings.PatternOf[Surface.Walls].Value = "Stripes";
            PaintScreen.NextSize();
            Check("Size goes to the next size", Settings.SizeOf[Surface.Walls].Value == "Large", Settings.SizeOf[Surface.Walls].Value);
            PaintScreen.Select(0);
            yield return null;
            yield return Screen("8-painter-patterns");
            qm.CloseQuickMenu();

            Settings.PatternOf[Surface.Walls].Value = "";
            var after = WallMat().GetTexture("_BaseColorMap");
            Check("no pattern puts the game's own texture back", after == gameWallTex && WallMat().GetTexture("_NormalMap") != null, after?.name);
            foreach (var su in Surfaces.All) { Settings.PatternOf[su].Value = ""; Settings.SizeOf[su].Value = "Large"; }
            Check("and the game's own UVs", mf.sharedMesh.uv.SequenceEqual(uvBefore));
            foreach (var su in Surfaces.All) Set(su, "");
            try { File.Delete(picPath); } catch { }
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

        /// <summary>Outside, landed: the outside, railings and thrusters painted, seen from four sides by a copy of the player's
        /// camera (same HDRP settings, so fog and sky look as in play) standing off the ship.</summary>
        IEnumerator Landed()
        {
            Set(Surface.Outside, "#5CE070");
            Settings.PatternOf[Surface.Outside].Value = "Stripes";
            Settings.PartColours[Array.FindIndex(Parts.All, p => p.Key == "Railings")].Value = "#FFE040";
            Settings.PartColours[Array.FindIndex(Parts.All, p => p.Key == "Thrusters")].Value = "#40A0FF";
            var src = StartOfRound.Instance.localPlayerController.gameplayCamera;
            var ship = GameObject.Find(Painter.Ship).transform;
            var c = GameObject.Find(Painter.Ship + "/ShipInside").GetComponent<Renderer>().bounds.center;
            var sides = new[] { ship.forward, -ship.forward, ship.right, -ship.right };
            var go = new GameObject("SP-OutsideCam");
            var cam = go.AddComponent<Camera>();
            cam.CopyFrom(src);
            var hd = go.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
            src.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>()?.CopyTo(hd);
            var rt = new RenderTexture(960, 540, 24);
            cam.targetTexture = rt;
            cam.fieldOfView = 60f;
            cam.enabled = false;
            for (int i = 0; i < sides.Length; i++)
            {
                go.transform.position = c + sides[i] * 22f + Vector3.up * 5f;
                go.transform.LookAt(c);
                yield return null;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(Dir, $"ShipPainter-2-outside-{i}.png"), tex.EncodeToPNG());
                Destroy(tex);
            }
            cam.targetTexture = null;
            Destroy(go); Destroy(rt);
            Note("pictures: 2-outside (outside green with stripes, railings yellow, thrusters blue)");
            Check("still painted after landing", Painter.Pieces > 0 && Close(Painter.Shown(Surface.Outside), "#5CE070") && Painter.PatternShown(Surface.Outside) != null);
            Settings.PatternOf[Surface.Outside].Value = "";
            foreach (var p in Settings.PartColours) p.Value = "";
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
