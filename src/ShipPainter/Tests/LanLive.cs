using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using BepInEx;
using Unity.Netcode;
using UnityEngine;

namespace ShipPainter.Tests
{
    /// <summary>Debug only, with --sp-lan (on both copies of a Modpack Builder lan.py run): one paint job for the whole lobby.
    /// 1. The guest gets the lobby's paint job on joining. 2. The host paints its walls: the guest sees them. 3. The guest paints its
    /// walls with a picture only it has: the host sees them, picture included (asked from the guest), and the host's own settings
    /// stay as they were. 4. The host opens the painter: it starts from the lobby's look (the guest's picture kept in the host's
    /// folder); closed without painting, the host's own settings come back. 5. The host opens it again and paints the floor: everyone
    /// sees the guest's walls and picture with the host's floor.
    /// Writes BepInEx/ShipPainter-lan.txt.</summary>
    internal class LanLive : MonoBehaviour
    {
        const string HostWalls = "#3060FF", HostFloor = "#20C060", GuestWalls = "#FF2020", GuestPicture = "sp-lan-guest.png";
        readonly StringBuilder log = new StringBuilder();
        int passed, failed;

        internal static void StartIfAsked()
        {
            if (!Environment.GetCommandLineArgs().Contains("--sp-lan")) return;
            var go = new GameObject("SP-LanLive") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            go.AddComponent<LanLive>();
        }

        void Write(string state) => File.WriteAllText(Path.Combine(Paths.BepInExRootPath, "ShipPainter-lan.txt"), $"{state}\n{passed} passed, {failed} failed\n" + log);
        void Note(string s) { log.AppendLine(s); Plugin.Log.LogInfo("[SP lan] " + s); Write("RUNNING"); }
        void Check(string what, bool ok, string detail = "") { if (ok) passed++; else failed++; Note($"{(ok ? "PASS" : "FAIL")} {what}{(detail != "" ? " (" + detail + ")" : "")}"); }

        static NetworkManager NM => NetworkManager.Singleton;
        static string Hex(Color? c) => c.HasValue ? "#" + ColorUtility.ToHtmlStringRGB(c.Value) : "none";
        static bool Close(Color? a, string hex)
        {
            if (!a.HasValue) return false;
            ColorUtility.TryParseHtmlString(hex, out var b);
            return Mathf.Abs(a.Value.r - b.r) + Mathf.Abs(a.Value.g - b.g) + Mathf.Abs(a.Value.b - b.b) < 0.02f;
        }
        static Color? LobbyWalls => HostPaint.Lobby?.Surface(Surface.Walls);
        static Color? LobbyFloor => HostPaint.Lobby?.Surface(Surface.Floor);
        static bool LobbyHasPicture => HostPaint.Lobby != null && HostPaint.Lobby.Looks[(int)Surface.Walls].IsPicture;

        IEnumerator Start()
        {
            StartOfRound sor = null;
            while ((sor = StartOfRound.Instance) == null || sor.localPlayerController == null || NM == null || !NM.IsListening && !NM.IsConnectedClient)
                yield return new WaitForSecondsRealtime(0.5f);
            yield return NM.IsServer ? HostSide() : GuestSide();
            Write("DONE");
        }

        IEnumerator HostSide()
        {
            Note("host: waiting for a guest");
            for (float t = 0; t < 400 && NM.ConnectedClientsIds.Count < 2; t += 1f) yield return new WaitForSecondsRealtime(1f);
            if (NM.ConnectedClientsIds.Count < 2) { Check("a guest joined", false); yield break; }
            yield return new WaitForSecondsRealtime(8f);   // the guest has asked and got the paint job it joined with
            Note($"host: walls were {Settings.Colours[Surface.Walls].Value}; painting them {HostWalls}");
            Settings.Colours[Surface.Walls].Value = HostWalls;   // as LethalConfig would; the painter sends the same way when it closes

            // the guest paints now
            for (float t = 0; t < 60 && !(Close(Painter.Shown(Surface.Walls), GuestWalls) && Painter.PatternShown(Surface.Walls) != null); t += 0.5f)
                yield return new WaitForSecondsRealtime(0.5f);
            Check("the host sees the guest's walls", Close(Painter.Shown(Surface.Walls), GuestWalls), Hex(Painter.Shown(Surface.Walls)));
            Check("and the guest's picture on them (sent by the guest)", Painter.PatternShown(Surface.Walls) != null && LobbyHasPicture);
            Check("the host's own settings stay as they were", Settings.Colours[Surface.Walls].Value == HostWalls && Settings.PatternOf[Surface.Walls].Value == "",
                Settings.Colours[Surface.Walls].Value + " " + Settings.PatternOf[Surface.Walls].Value);
            yield return new WaitForSecondsRealtime(3f);

            var qm = StartOfRound.Instance.localPlayerController.quickMenuManager;
            Note("host: opening the painter, then closing it without painting");
            qm.OpenQuickMenu();
            PaintScreen.Open();
            var pattern = Settings.PatternOf[Surface.Walls].Value;
            Check("the painter opens on the lobby's look (the guest's walls and picture)", PaintScreen.IsOpen && Close(Settings.Parse(Settings.Colours[Surface.Walls].Value), GuestWalls)
                && pattern.StartsWith(Settings.PicturePrefix + "lobby-") && File.Exists(Path.Combine(Pictures.Folder, pattern.Substring(Settings.PicturePrefix.Length))), Settings.Colours[Surface.Walls].Value + " " + pattern);
            yield return new WaitForSecondsRealtime(1f);
            PaintScreen.Close();
            qm.CloseQuickMenu();
            Check("closed without painting: the host's own settings are back, the lobby unchanged", Settings.Colours[Surface.Walls].Value == HostWalls && Settings.PatternOf[Surface.Walls].Value == ""
                && Close(Painter.Shown(Surface.Walls), GuestWalls) && Painter.PatternShown(Surface.Walls) != null, Settings.Colours[Surface.Walls].Value + " " + Settings.PatternOf[Surface.Walls].Value);
            yield return new WaitForSecondsRealtime(2f);

            Note($"host: opening the painter and painting the floor {HostFloor}");
            qm.OpenQuickMenu();
            PaintScreen.Open();
            Settings.Colours[Surface.Floor].Value = HostFloor;
            yield return new WaitForSecondsRealtime(1f);
            PaintScreen.Close();
            qm.CloseQuickMenu();
            Check("the host shows the guest's walls and picture with its new floor", Close(Painter.Shown(Surface.Walls), GuestWalls) && Painter.PatternShown(Surface.Walls) != null && Close(Painter.Shown(Surface.Floor), HostFloor),
                $"walls {Hex(Painter.Shown(Surface.Walls))}, floor {Hex(Painter.Shown(Surface.Floor))}");
            Check("and that is now the host's own paint job", Close(Settings.Parse(Settings.Colours[Surface.Walls].Value), GuestWalls) && Settings.Colours[Surface.Floor].Value == HostFloor);
            yield return new WaitForSecondsRealtime(10f);
        }

        IEnumerator GuestSide()
        {
            for (float t = 0; t < 30 && HostPaint.Lobby == null; t += 0.5f) yield return new WaitForSecondsRealtime(0.5f);
            Check("the guest got the lobby's paint job on joining", HostPaint.Lobby != null);
            if (HostPaint.Lobby == null) yield break;
            Note($"guest: lobby's walls on joining {Hex(LobbyWalls)}");
            for (float t = 0; t < 60 && !Close(LobbyWalls, HostWalls); t += 0.5f) yield return new WaitForSecondsRealtime(0.5f);
            Check("the guest got the host's new walls", Close(LobbyWalls, HostWalls), Hex(LobbyWalls));
            Check("the guest's ship shows them", Close(Painter.Shown(Surface.Walls), HostWalls), Hex(Painter.Shown(Surface.Walls)));

            // a picture only the guest has
            var tex = new Texture2D(256, 128, TextureFormat.RGB24, false);
            for (int y = 0; y < 128; y++) for (int x = 0; x < 256; x++) tex.SetPixel(x, y, ((x / 32 + y / 32) & 1) == 0 ? Color.white : new Color(0.6f, 0.6f, 0.6f));
            Pictures.MakeFolder();
            File.WriteAllBytes(Path.Combine(Pictures.Folder, GuestPicture), tex.EncodeToPNG());
            Destroy(tex);
            Note($"guest: painting its walls {GuestWalls} with {GuestPicture}");
            Settings.PatternOf[Surface.Walls].Value = Settings.PicturePrefix + GuestPicture;
            Settings.Colours[Surface.Walls].Value = GuestWalls;
            Check("the guest shows its own walls straight away", Close(Painter.Shown(Surface.Walls), GuestWalls) && Painter.PatternShown(Surface.Walls) != null, Hex(Painter.Shown(Surface.Walls)));

            for (float t = 0; t < 60 && !Close(LobbyFloor, HostFloor); t += 0.5f) yield return new WaitForSecondsRealtime(0.5f);
            Check("after the host paints from the lobby's look, the guest sees its own walls and picture with the host's floor", Close(LobbyFloor, HostFloor) && Close(Painter.Shown(Surface.Floor), HostFloor)
                && Close(Painter.Shown(Surface.Walls), GuestWalls) && Painter.PatternShown(Surface.Walls) != null, $"walls {Hex(Painter.Shown(Surface.Walls))}, floor {Hex(Painter.Shown(Surface.Floor))}");
            try { File.Delete(Path.Combine(Pictures.Folder, GuestPicture)); } catch { }
        }
    }
}
