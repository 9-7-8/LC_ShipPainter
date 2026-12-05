using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;

namespace ShipPainter
{
    /// <summary>The host's paint job for everyone. A guest asks the host for it when the lobby loads, and the host sends it again
    /// to everyone whenever it changes. A guest who has switched "Show the host's paint job" off keeps their own colours. If the
    /// host doesn't have Ship Painter, nobody answers and guests see their own. Guests without it just see the game's ship.</summary>
    internal static class HostPaint
    {
        const string MAsk = "ShipPainter.Ask", MJob = "ShipPainter.Job";
        static NetworkManager NM => NetworkManager.Singleton;
        static bool IsHost => NM != null && NM.IsServer;
        /// <summary>The code each guest last got from this host, so a change goes to everyone whose copy is out of date (a guest
        /// who joined while the host had the painter open got the unfinished job, even if the host then put it back as it was).</summary>
        static readonly Dictionary<ulong, string> sentTo = new Dictionary<ulong, string>();

        /// <summary>The host's paint job, on a guest (null on the host, before it arrives, or if the host has no Ship Painter).</summary>
        internal static PaintJob Hosts { get; private set; }

#if DEBUG
        /// <summary>Tests only: act as a guest who got this code from the host.</summary>
        internal static void PretendReceived(string code) => Received(code);
        internal static void Forget() => Hosts = null;
#endif

        /// <summary>A new lobby (StartOfRound.Start): hook up the messages; a guest asks for the host's paint job.</summary>
        internal static void Init()
        {
            Hosts = null; sentTo.Clear();
            var cm = NM?.CustomMessagingManager;
            if (cm == null) return;
            cm.UnregisterNamedMessageHandler(MAsk);
            cm.UnregisterNamedMessageHandler(MJob);
            cm.RegisterNamedMessageHandler(MAsk, (sender, r) => { if (IsHost) SendJob(sender, PaintJob.FromSettings().ToCode()); });
            cm.RegisterNamedMessageHandler(MJob, (sender, r) =>
            {
                if (IsHost || sender != NetworkManager.ServerClientId) return;
                r.ReadValueSafe(out string code);
                Received(code);
            });
            if (!IsHost) Send(NetworkManager.ServerClientId, "");
        }

        static void Received(string code)
        {
            if (!PaintJob.TryParse(code, out var job)) { Plugin.Log.LogWarning("The host sent a paint job this version can't read; showing your own"); return; }
            bool first = Hosts == null;
            Hosts = job;
            if (first) Plugin.Log.LogInfo(Settings.ShowHosts.Value ? "Showing the host's paint job" : "Got the host's paint job (not shown: Show the host's paint job is off)");
            Painter.ApplyAll();
        }

        /// <summary>The host's paint job changed: send it to every guest whose copy is different. A guest who hasn't asked yet
        /// (still loading) gets it when it asks.</summary>
        internal static void HostChanged()
        {
            if (!IsHost || !NM.IsListening) return;
            var code = PaintJob.FromSettings().ToCode();
            foreach (var c in NM.ConnectedClientsIds)
                if (c != NM.LocalClientId && sentTo.TryGetValue(c, out var had) && had != code) SendJob(c, code);
        }

        static void SendJob(ulong to, string code) { sentTo[to] = code; Send(to, code); }

        static void Send(ulong to, string payload)
        {
            try
            {
                using (var w = new FastBufferWriter(FastBufferWriter.GetWriteSize(payload) + 16, Allocator.Temp))
                {
                    w.WriteValueSafe(payload);
                    NM.CustomMessagingManager.SendNamedMessage(payload.Length == 0 ? MAsk : MJob, to, w, NetworkDelivery.ReliableSequenced);
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("Couldn't send the paint job: " + e.Message); }
        }
    }
}
