using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;

namespace ShipPainter
{
    /// <summary>The host's pictures for its guests. The host's paint job names a picture by its hash; a guest who doesn't have it
    /// asks the host, once, and the host sends the picture's JPG (already shrunk, a few hundred KB) in small pieces, a few per
    /// frame, so nothing stalls. The guest checks the hash before showing it. Pictures are kept until the game closes.</summary>
    internal static class PictureShare
    {
        const string MWant = "ShipPainter.PicWant", MPic = "ShipPainter.Pic";
        const int Piece = 4000, PiecesPerFrame = 4, Biggest = 3 * 1024 * 1024;
        static NetworkManager NM => NetworkManager.Singleton;
        static bool IsHost => NM != null && NM.IsServer;

        static readonly HashSet<string> asked = new HashSet<string>();
        static readonly Dictionary<string, (byte[] buf, int got)> coming = new Dictionary<string, (byte[], int)>();

        internal static void Init()
        {
            asked.Clear(); coming.Clear();
            var cm = NM?.CustomMessagingManager;
            if (cm == null) return;
            cm.UnregisterNamedMessageHandler(MWant);
            cm.UnregisterNamedMessageHandler(MPic);
            cm.RegisterNamedMessageHandler(MWant, (sender, r) =>
            {
                if (!IsHost) return;
                r.ReadValueSafe(out string hash);
                var e = Pictures.ByHash(hash);
                if (e?.File == null) return;   // only the host's own pictures
                var sor = StartOfRound.Instance;
                if (sor != null) sor.StartCoroutine(Send(sender, e));
            });
            cm.RegisterNamedMessageHandler(MPic, (sender, r) =>
            {
                if (IsHost || sender != NetworkManager.ServerClientId) return;
                OnPiece(r);
            });
        }

        /// <summary>A guest asks the host for a picture it doesn't have (once per lobby).</summary>
        internal static void Want(string hash)
        {
            if (IsHost || NM == null || !NM.IsListening || hash == null || !asked.Add(hash)) return;
            try
            {
                using (var w = new FastBufferWriter(FastBufferWriter.GetWriteSize(hash) + 16, Allocator.Temp))
                {
                    w.WriteValueSafe(hash);
                    NM.CustomMessagingManager.SendNamedMessage(MWant, NetworkManager.ServerClientId, w, NetworkDelivery.ReliableSequenced);
                }
                Plugin.Log.LogInfo("Asked the host for its picture " + hash);
            }
            catch (Exception e) { Plugin.Log.LogWarning("Couldn't ask for the host's picture: " + e.Message); }
        }

        static IEnumerator Send(ulong to, Pictures.Entry e)
        {
            var data = e.Jpg;
            int n = 0;
            for (int at = 0; at < data.Length; at += Piece)
            {
                if (NM == null || !NM.IsListening || !NM.ConnectedClients.ContainsKey(to)) yield break;
                try
                {
                    using (var w = Write(e.Hash, data, at))
                        NM.CustomMessagingManager.SendNamedMessage(MPic, to, w, NetworkDelivery.ReliableFragmentedSequenced);
                }
                catch (Exception ex) { Plugin.Log.LogWarning("Couldn't send a picture: " + ex.Message); yield break; }
                if (++n % PiecesPerFrame == 0) yield return null;
            }
            Plugin.Log.LogInfo($"Sent the picture {e.File} to player {to} ({data.Length / 1024} KB)");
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
            if (e == null) { Plugin.Log.LogWarning("The host's picture didn't arrive whole, so it isn't shown"); return; }
            Plugin.Log.LogInfo($"Got the host's picture ({total / 1024} KB)");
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
