using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;

namespace ShipPainter
{
    /// <summary>One paint job for the whole lobby: everyone with Ship Painter sees the same ship. The host keeps the lobby's paint
    /// job, starting with its own. Whoever changes their paint job (the painter closed with changes, or a setting changed outside it)
    /// makes it the lobby's: a guest sends it to the host, the host shows it and sends it on to every other guest; the last change
    /// wins. A guest who joins later asks the host for it. The lobby's paint job is never saved into anyone's own settings. A guest
    /// who has switched "Show the lobby's paint job" off sees their own and sends nothing. If the host doesn't have Ship Painter,
    /// nobody answers and everyone sees their own. Players without it just see the game's ship.</summary>
    internal static class HostPaint
    {
        const string MAsk = "ShipPainter.Ask", MJob = "ShipPainter.Job", MMine = "ShipPainter.Mine";
        static NetworkManager NM => NetworkManager.Singleton;
        internal static bool IsHost => NM != null && NM.IsServer
#if DEBUG
            && !PretendGuest
#endif
            ;

        /// <summary>The lobby's paint job: on the host from the start of the lobby, on a guest once the host has sent it (null before
        /// that, or if the host has no Ship Painter).</summary>
        internal static PaintJob Lobby { get; private set; }
        static string lobbyCode;
        internal static string LobbyCode => lobbyCode;
        /// <summary>On the host: the player whose paint job the lobby shows (asked for its pictures).</summary>
        internal static ulong Author { get; private set; }
        /// <summary>On the host: the code each guest last got, so a change goes to every guest whose copy is out of date.</summary>
        static readonly Dictionary<ulong, string> sentTo = new Dictionary<ulong, string>();

#if DEBUG
        /// <summary>Tests only: act as a guest (in a one-player lobby, which is a host).</summary>
        internal static bool PretendGuest;
        /// <summary>Tests only: act as a guest who got this code from the host.</summary>
        internal static void PretendReceived(string code) => Received(code);
        internal static void Forget() { Lobby = null; lobbyCode = null; }
        /// <summary>Tests only: the code a guest's change would send to the host (null if it sends nothing).</summary>
        internal static string LastMine;
#endif

        /// <summary>A new lobby (StartOfRound.Start): hook up the messages; the host starts the lobby with its own paint job, a guest
        /// asks the host for the lobby's.</summary>
        internal static void Init()
        {
            Lobby = null; lobbyCode = null; sentTo.Clear(); Author = NetworkManager.ServerClientId;
            var cm = NM?.CustomMessagingManager;
            if (cm == null) return;
            cm.UnregisterNamedMessageHandler(MAsk);
            cm.UnregisterNamedMessageHandler(MJob);
            cm.UnregisterNamedMessageHandler(MMine);
            cm.RegisterNamedMessageHandler(MAsk, (sender, r) => { if (IsHost && lobbyCode != null) SendJob(sender, lobbyCode); });
            cm.RegisterNamedMessageHandler(MJob, (sender, r) =>
            {
                if (IsHost || sender != NetworkManager.ServerClientId) return;
                r.ReadValueSafe(out string code);
                Received(code);
            });
            cm.RegisterNamedMessageHandler(MMine, (sender, r) =>
            {
                if (!IsHost || sender == NM.LocalClientId) return;
                r.ReadValueSafe(out string code);
                if (!PaintJob.TryParse(code, out var job)) { Plugin.Log.LogWarning($"Player {sender} sent a paint job this version can't read; the ship stays as it is"); return; }
                Plugin.Log.LogInfo($"Player {sender} repainted the ship: showing it to everyone");
                sentTo[sender] = code;
                SetLobby(job, code, sender);
            });
            if (IsHost) { SaveBound.LoadIntoSettings(); var own = PaintJob.FromSettings(); Lobby = own; lobbyCode = own.ToCode(); }
            else Send(MAsk, NetworkManager.ServerClientId, "");
        }

        static void Received(string code)
        {
            if (!PaintJob.TryParse(code, out var job)) { Plugin.Log.LogWarning("The host sent a paint job this version can't read; showing your own"); return; }
            bool first = Lobby == null;
            Lobby = job; lobbyCode = code;
            if (first) Plugin.Log.LogInfo(Settings.ShowHosts.Value ? "Showing the lobby's paint job" : "Got the lobby's paint job (not shown: Show the lobby's paint job is off)");
            Painter.ApplyAll();
        }

        /// <summary>The lobby shows this job now (host only): paint, and send it to every guest whose copy differs.</summary>
        static void SetLobby(PaintJob job, string code, ulong author)
        {
            Lobby = job; lobbyCode = code; Author = author;
            Painter.ApplyAll();
            if (!NM.IsListening) return;
            foreach (var c in NM.ConnectedClientsIds)
                if (c != NM.LocalClientId && sentTo.TryGetValue(c, out var had) && had != code) SendJob(c, code);
        }

        /// <summary>This player changed their paint job: it becomes the lobby's (a guest sends it to the host).</summary>
        internal static void Changed()
        {
            if (NM == null || !NM.IsListening && !NM.IsConnectedClient) return;
            var job = PaintJob.FromSettings();
            var code = job.ToCode();
            if (IsHost) { SetLobby(job, code, NM.LocalClientId); return; }
            if (Lobby == null || !Settings.ShowHosts.Value || code == lobbyCode) return;   // no Ship Painter on the host, or opted out
            Lobby = job; lobbyCode = code;   // shown straight away; the host sends it on to the others
#if DEBUG
            LastMine = code;
            if (PretendGuest) return;
#endif
            Send(MMine, NetworkManager.ServerClientId, code);
            Plugin.Log.LogInfo("Sent your paint job to the host for everyone");
        }

        static void SendJob(ulong to, string code) { sentTo[to] = code; Send(MJob, to, code); }

        static void Send(string message, ulong to, string payload)
        {
            try
            {
                using (var w = new FastBufferWriter(FastBufferWriter.GetWriteSize(payload) + 16, Allocator.Temp))
                {
                    w.WriteValueSafe(payload);
                    NM.CustomMessagingManager.SendNamedMessage(message, to, w, NetworkDelivery.ReliableSequenced);
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("Couldn't send the paint job: " + e.Message); }
        }
    }
}
