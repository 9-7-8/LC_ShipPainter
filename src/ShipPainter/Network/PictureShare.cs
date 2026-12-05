using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;

namespace ShipPainter
{
    /// <summary>The pictures the lobby's paint job uses, for everyone. A paint job names a picture by its hash. A guest who doesn't
    /// have it asks the host, once; the host sends it if it has it (its own, or one it got), and if it doesn't (a guest's paint job),
    /// it first asks the guest who painted it, then passes it on. A picture goes as its JPG (already shrunk, a few hundred KB) in
    /// small pieces, a few per frame, so nothing stalls. Whoever gets it checks the hash before showing it. Pictures are kept until
    /// the game closes. A guest only ever sends its own pictures, and only to the host.</summary>
    internal static class PictureShare
    {
        const string MWant = "ShipPainter.PicWant", MPic = "ShipPainter.Pic";
        const int Piece = 4000, PiecesPerFrame = 4, Biggest = 3 * 1024 * 1024;
        static NetworkManager NM => NetworkManager.Singleton;
        static bool IsHost => HostPaint.IsHost;

        static readonly HashSet<string> asked = new HashSet<string>();
        static readonly Dictionary<string, (byte[] buf, int got)> coming = new Dictionary<string, (byte[], int)>();
        /// <summary>On the host: guests waiting for a picture the host is still getting from its painter.</summary>
        static readonly Dictionary<string, HashSet<ulong>> waiting = new Dictionary<string, HashSet<ulong>>();

        internal static void Init()
        {
            asked.Clear(); coming.Clear(); waiting.Clear();
            var cm = NM?.CustomMessagingManager;
            if (cm == null) return;
            cm.UnregisterNamedMessageHandler(MWant);
            cm.UnregisterNamedMessageHandler(MPic);
            cm.RegisterNamedMessageHandler(MWant, (sender, r) =>
            {
                r.ReadValueSafe(out string hash);
                if (IsHost)
                {
                    var e = Pictures.ByHash(hash) ?? Pictures.OwnByHash(hash);
                    if (e?.Jpg != null) { StartSend(sender, e); return; }
                    if (!waiting.TryGetValue(hash ?? "", out var who)) waiting[hash ?? ""] = who = new HashSet<ulong>();
                    who.Add(sender);
                    Want(hash);   // from the guest who painted it
                }
                else if (sender == NetworkManager.ServerClientId)
                {
                    var e = Pictures.OwnByHash(hash);   // a guest sends only its own pictures
                    if (e?.Jpg != null) StartSend(sender, e);
                }
            });
            cm.RegisterNamedMessageHandler(MPic, (sender, r) =>
            {
                if (IsHost ? sender == NM.LocalClientId : sender != NetworkManager.ServerClientId) return;
                OnPiece(r);
            });
        }

        /// <summary>Asks for a picture the lobby's paint job names and this player doesn't have (once per lobby): a guest asks the
        /// host, the host asks the guest who painted it.</summary>
        internal static void Want(string hash)
        {
            if (NM == null || hash == null || asked.Contains(hash)) return;
            if (!IsHost && NM.IsServer) return;   // tests acting as a guest in a one-player lobby
            ulong from;
            if (IsHost)
            {
                if (!NM.IsListening || HostPaint.Author == NM.LocalClientId || !NM.ConnectedClients.ContainsKey(HostPaint.Author)) return;
                from = HostPaint.Author;
            }
            else
            {
                if (!NM.IsConnectedClient) return;
                from = NetworkManager.ServerClientId;
            }
            asked.Add(hash);
            try
            {
                using (var w = new FastBufferWriter(FastBufferWriter.GetWriteSize(hash) + 16, Allocator.Temp))
                {
                    w.WriteValueSafe(hash);
                    NM.CustomMessagingManager.SendNamedMessage(MWant, from, w, NetworkDelivery.ReliableSequenced);
                }
                Plugin.Log.LogInfo($"Asked {(IsHost ? "player " + from : "the host")} for the picture {hash}");
            }
            catch (Exception e) { Plugin.Log.LogWarning("Couldn't ask for a picture: " + e.Message); }
        }

        static void StartSend(ulong to, Pictures.Entry e)
        {
            var sor = StartOfRound.Instance;
            if (sor != null) sor.StartCoroutine(Send(to, e));
        }

        static IEnumerator Send(ulong to, Pictures.Entry e)
        {
            var data = e.Jpg;
            int n = 0;
            for (int at = 0; at < data.Length; at += Piece)
            {
                if (NM == null || !NM.IsListening) yield break;
                if (NM.IsServer && !NM.ConnectedClients.ContainsKey(to)) yield break;   // that guest left
                try
                {
                    using (var w = Write(e.Hash, data, at))
                        NM.CustomMessagingManager.SendNamedMessage(MPic, to, w, NetworkDelivery.ReliableFragmentedSequenced);
                }
                catch (Exception ex) { Plugin.Log.LogWarning("Couldn't send a picture: " + ex.Message); yield break; }
                if (++n % PiecesPerFrame == 0) yield return null;
            }
            Plugin.Log.LogInfo($"Sent the picture {e.File ?? e.Hash} to {(to == NetworkManager.ServerClientId && !NM.IsServer ? "the host" : "player " + to)} ({data.Length / 1024} KB)");
        }

        static FastBufferWriter Write(string hash, byte[] data, int at)
        {
            int len = Math.Min(Piece, data.Length - at);
            var piece = new byte[len];
            Buffer.BlockCopy(data, at, piece, 0, len);
            var w = new FastBufferWriter(len + 256, Allocator.Temp);
            w.WriteValueSafe(hash);
            w.WriteValueSafe(data.Length);
            w.WriteValueSafe(at);
            w.WriteValueSafe(piece);
            return w;
        }

        static void OnPiece(FastBufferReader r)
        {
            r.ReadValueSafe(out string hash);
            r.ReadValueSafe(out int total);
            r.ReadValueSafe(out int at);
            r.ReadValueSafe(out byte[] piece);
            if (hash == null || !asked.Contains(hash) || total <= 0 || total > Biggest || at < 0 || piece == null || at + piece.Length > total) return;
            if (!coming.TryGetValue(hash, out var c) || c.buf.Length != total) c = (new byte[total], 0);
            Buffer.BlockCopy(piece, 0, c.buf, at, piece.Length);
            c.got += piece.Length;
            if (c.got < total) { coming[hash] = c; return; }
            coming.Remove(hash);
            var e = Pictures.AddReceived(hash, c.buf);
            if (e == null) { Plugin.Log.LogWarning("A picture didn't arrive whole, so it isn't shown"); return; }
            Plugin.Log.LogInfo($"Got the picture {hash} ({total / 1024} KB)");
            if (waiting.TryGetValue(hash, out var who))
            {
                waiting.Remove(hash);
                foreach (var g in who) StartSend(g, e);
            }
            Painter.ApplyAll();
        }

#if DEBUG
        /// <summary>Tests only: a picture goes through the same pieces a guest would get, without a second player.</summary>
        internal static int Loopback(Pictures.Entry e)
        {
            asked.Add(e.Hash);
            int n = 0;
            for (int at = 0; at < e.Jpg.Length; at += Piece, n++)
                using (var w = Write(e.Hash, e.Jpg, at))
                using (var r = new FastBufferReader(w, Allocator.Temp))
                    OnPiece(r);
            return n;
        }
#endif
    }
}
