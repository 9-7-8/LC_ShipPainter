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
    /// <summary>Debug only, with --sp-lan (on both copies of a Modpack Builder lan.py run): the host's paint job reaching a guest
    /// that is already in the lobby. The host changes its walls (and later the floor) after the guest joined; the guest checks it gets
    /// and shows each change. The guest also paints its own walls, as a guest would, and the host notes what it shows.
    /// Writes BepInEx/ShipPainter-lan.txt.</summary>
    internal class LanLive : MonoBehaviour
    {
        const string HostWalls = "#3060FF", HostFloor = "#20C060", GuestWalls = "#FF2020";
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
            Settings.Colours[Surface.Walls].Value = HostWalls;   // as LethalConfig or the painter would: SettingChanged sends it
            yield return new WaitForSecondsRealtime(6f);
            Note($"host: painting the floor {HostFloor}");
            Settings.Colours[Surface.Floor].Value = HostFloor;
            yield return new WaitForSecondsRealtime(15f);   // the guest paints its own walls in this window
            Check("the host still shows its own walls (a guest's paint doesn't change the host's ship)", Close(Painter.Shown(Surface.Walls), HostWalls), Hex(Painter.Shown(Surface.Walls)));
        }

        IEnumerator GuestSide()
        {
            for (float t = 0; t < 30 && HostPaint.Hosts == null; t += 0.5f) yield return new WaitForSecondsRealtime(0.5f);
            Check("the guest got the host's paint job on joining", HostPaint.Hosts != null);
            if (HostPaint.Hosts == null) yield break;
            Note($"guest: host's walls on joining {Hex(HostPaint.Hosts.Surface(Surface.Walls))}");
            for (float t = 0; t < 60 && !Close(HostPaint.Hosts.Surface(Surface.Walls), HostWalls); t += 0.5f) yield return new WaitForSecondsRealtime(0.5f);
            Check("the guest got the host's new walls while in the lobby", Close(HostPaint.Hosts.Surface(Surface.Walls), HostWalls), Hex(HostPaint.Hosts.Surface(Surface.Walls)));
            Check("the guest's ship shows them", Close(Painter.Shown(Surface.Walls), HostWalls), Hex(Painter.Shown(Surface.Walls)));
            for (float t = 0; t < 30 && !Close(HostPaint.Hosts.Surface(Surface.Floor), HostFloor); t += 0.5f) yield return new WaitForSecondsRealtime(0.5f);
            Check("the guest got the host's second change (floor)", Close(HostPaint.Hosts.Surface(Surface.Floor), HostFloor) && Close(Painter.Shown(Surface.Floor), HostFloor), Hex(Painter.Shown(Surface.Floor)));
            Note($"guest: painting its own walls {GuestWalls}");
            Settings.Colours[Surface.Walls].Value = GuestWalls;
            yield return new WaitForSecondsRealtime(2f);
            Check("the guest still shows the host's walls (Show the host's paint job is on)", Close(Painter.Shown(Surface.Walls), HostWalls), Hex(Painter.Shown(Surface.Walls)));
        }
    }
}
