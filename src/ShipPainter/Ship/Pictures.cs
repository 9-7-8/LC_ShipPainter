using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using BepInEx;
using UnityEngine;

namespace ShipPainter
{
    /// <summary>The player's own pictures (PNG or JPG files in BepInEx/config/ShipPainter/Pictures) and the host's pictures a guest
    /// has been sent. Every picture is shrunk to at most <see cref="MaxSide"/> pixels and stored as a JPG once, so the host and its
    /// guests show exactly the same thing and sending it stays small. A picture is known by a hash of that JPG.</summary>
    internal static class Pictures
    {
        internal const int MaxSide = 1024;
        /// <summary>JPG quality of the stored copy.</summary>
        const int JpgQuality = 88;
        /// <summary>Characters of a picture's hash (the first 16 bytes of its SHA-256, as hex).</summary>
        const int HashLength = 32;
        internal static string Folder => Path.Combine(Paths.ConfigPath, "ShipPainter", "Pictures");
        static readonly string[] Kinds = { ".png", ".jpg", ".jpeg" };

        internal class Entry
        {
            public string Hash, File;
            public byte[] Jpg;
            public float Aspect = 1;
            Texture2D tex;

            /// <summary>The picture for the GPU, made from the JPG when first needed (and again after <see cref="Unload"/>).</summary>
            public Texture2D Texture
            {
                get
                {
                    if (tex != null) return tex;
                    tex = Decode(Jpg, true);
                    if (tex == null) return null;
                    tex.name = "Ship Painter picture " + Hash;
                    Aspect = tex.width / (float)Mathf.Max(1, tex.height);
                    tex.Apply(true, true);   // no CPU copy kept
                    return tex;
                }
            }

            public bool Loaded => tex != null;
            public void Unload() { if (tex != null) UnityEngine.Object.Destroy(tex); tex = null; }
        }

        static readonly Dictionary<string, Entry> byHash = new Dictionary<string, Entry>();
        static readonly Dictionary<string, (DateTime when, long size, Entry e)> byFile = new Dictionary<string, (DateTime, long, Entry)>(StringComparer.OrdinalIgnoreCase);

        internal static void MakeFolder()
        {
            try { Directory.CreateDirectory(Folder); } catch (Exception e) { Plugin.Log.LogWarning("Couldn't make the Pictures folder: " + e.Message); }
        }

        /// <summary>The picture files in the folder, by name.</summary>
        internal static List<string> Files()
        {
            try
            {
                if (!Directory.Exists(Folder)) return new List<string>();
                return Directory.GetFiles(Folder).Where(f => Kinds.Contains(Path.GetExtension(f).ToLowerInvariant()))
                    .Select(Path.GetFileName).OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();
            }
            catch { return new List<string>(); }   // a folder that can't be listed shows as empty
        }

        internal static Entry ByHash(string hash) => hash != null && byHash.TryGetValue(hash, out var e) ? e : null;

        /// <summary>One of the player's own pictures by file name (null if it's missing or isn't a picture). Read and shrunk the
        /// first time, and again only if the file changes.</summary>
        internal static Entry Own(string file)
        {
            if (string.IsNullOrWhiteSpace(file)) return null;
            var path = Path.Combine(Folder, Path.GetFileName(file.Trim()));
            FileInfo fi;
            try { fi = new FileInfo(path); if (!fi.Exists) return null; } catch { return null; }   // a name that can't be a file: no such picture
            if (byFile.TryGetValue(file, out var c) && c.when == fi.LastWriteTimeUtc && c.size == fi.Length) return c.e;
            byte[] jpg;
            try { var bytes = File.ReadAllBytes(path); jpg = IsKept(Path.GetFileName(path), bytes) ? bytes : Shrink(bytes); }
            catch (Exception ex) { Plugin.Log.LogWarning($"Couldn't read the picture {file}: {ex.Message}"); jpg = null; }
            if (jpg == null) { byFile[file] = (fi.LastWriteTimeUtc, fi.Length, null); return null; }
            var e = Add(jpg);
            e.File = Path.GetFileName(path);
            byFile[file] = (fi.LastWriteTimeUtc, fi.Length, e);
            return e;
        }

        /// <summary>The player's own picture with this hash, looking through the whole folder (for a pasted share code).</summary>
        internal static Entry OwnByHash(string hash)
        {
            var e = ByHash(hash);
            if (e?.File != null) return e;
            foreach (var f in Files()) { var o = Own(f); if (o != null && o.Hash == hash) return o; }
            return null;
        }

        const string KeptPrefix = "lobby-";

        /// <summary>A picture someone else sent, saved in this player's Pictures folder (the painter opened on the lobby's look, which
        /// uses it), byte for byte as "lobby-HASH.jpg" so it keeps its hash. Null if it can't be saved.</summary>
        internal static Entry Keep(Entry e)
        {
            if (e?.File != null) return e;
            if (e?.Jpg == null) return null;
            var name = KeptPrefix + e.Hash + ".jpg";
            var path = Path.Combine(Folder, name);
            try { MakeFolder(); File.WriteAllBytes(path, e.Jpg); }
            catch (Exception ex) { Plugin.Log.LogWarning($"Couldn't keep the lobby's picture {name}: {ex.Message}"); return null; }
            e.File = name;
            var fi = new FileInfo(path);
            byFile[name] = (fi.LastWriteTimeUtc, fi.Length, e);
            Plugin.Log.LogInfo($"Kept the lobby's picture as {name} in your Pictures folder");
            return e;
        }

        /// <summary>A kept picture is used as it is (shrinking it again would change its hash).</summary>
        static bool IsKept(string name, byte[] bytes) => name.StartsWith(KeptPrefix, StringComparison.OrdinalIgnoreCase)
            && name.Length >= KeptPrefix.Length + HashLength && HashOf(bytes) == name.Substring(KeptPrefix.Length, HashLength).ToLowerInvariant();

        /// <summary>A picture someone sent: kept only if it really is that picture.</summary>
        internal static Entry AddReceived(string hash, byte[] jpg)
        {
            if (HashOf(jpg) != hash) return null;
            var e = Add(jpg);
            return e.Texture != null ? e : null;
        }

        static Entry Add(byte[] jpg)
        {
            var h = HashOf(jpg);
            if (byHash.TryGetValue(h, out var e)) return e;
            e = new Entry { Hash = h, Jpg = jpg };
            byHash[h] = e;
            return e;
        }

        /// <summary>Frees the GPU copies of pictures no longer on the ship (the JPG stays, to show it again or send it).</summary>
        internal static void UnloadAllBut(ICollection<string> inUse)
        {
            foreach (var e in byHash.Values) if (e.Loaded && !inUse.Contains(e.Hash)) e.Unload();
        }

#if DEBUG
        /// <summary>Tests only: as if this picture had never been seen (to receive it as a guest would).</summary>
        internal static void Forget(string hash)
        {
            if (byHash.TryGetValue(hash, out var e)) { e.Unload(); byHash.Remove(hash); }
            foreach (var k in byFile.Where(kv => kv.Value.e?.Hash == hash).Select(kv => kv.Key).ToList()) byFile.Remove(k);
        }
#endif

        internal static string HashOf(byte[] b)
        {
            using (var sha = SHA256.Create())
            {
                var h = sha.ComputeHash(b);
                return BitConverter.ToString(h, 0, HashLength / 2).Replace("-", "").ToLowerInvariant();
            }
        }

        internal static Texture2D Decode(byte[] data, bool mips)
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, mips) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8 };
            if (data == null || !t.LoadImage(data) || t.width < 2 || t.height < 2) { UnityEngine.Object.Destroy(t); return null; }
            return t;
        }

        /// <summary>A picture file as a JPG at most MaxSide pixels on its longer side (null if it isn't a picture).</summary>
        static byte[] Shrink(byte[] file)
        {
            var src = Decode(file, false);
            if (src == null) return null;
            try
            {
                int w = src.width, h = src.height;
                float k = Mathf.Min(1f, MaxSide / (float)Mathf.Max(w, h));
                int nw = Mathf.Max(2, Mathf.RoundToInt(w * k)), nh = Mathf.Max(2, Mathf.RoundToInt(h * k));
                if (nw == w && nh == h) return src.EncodeToJPG(JpgQuality);
                var rt = RenderTexture.GetTemporary(nw, nh, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                var was = RenderTexture.active;
                try
                {
                    Graphics.Blit(src, rt);
                    RenderTexture.active = rt;
                    var dst = new Texture2D(nw, nh, TextureFormat.RGB24, false);
                    dst.ReadPixels(new Rect(0, 0, nw, nh), 0, 0);
                    dst.Apply();
                    var jpg = dst.EncodeToJPG(JpgQuality);
                    UnityEngine.Object.Destroy(dst);
                    return jpg;
                }
                finally { RenderTexture.active = was; RenderTexture.ReleaseTemporary(rt); }
            }
            finally { UnityEngine.Object.Destroy(src); }
        }
    }
}
