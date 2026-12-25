using System;
using System.IO;
using UnityEngine;

namespace ShipPainter
{
    /// <summary>A whole paint job: a colour (or the game's own) for each surface, light and part, and a pattern or picture for each surface. It travels as a share
    /// code, which is how the host's paint job reaches everyone and how players copy one to a friend.</summary>
    internal class PaintJob
    {
        // SP1-<base64url> of: version, a 32-bit mask of which slots are painted (surfaces 0..3, lights 0..5, then Parts.All in
        // order), then r, g, b for each painted slot in that order. Version 2 adds, for each surface 0..3: the pattern (0 none,
        // a PatternId, or 255 a picture), and if there is one its size (place in Settings.SizeNames), and for a picture 16 bytes
        // of its hash. Later versions only add after this, so older readers still get what they know.
        const string Prefix = "SP1-";
        const int Version = 2;
        /// <summary>Longest code read: more than any real code, short enough to refuse junk sent over the network.</summary>
        const int LongestCode = 600;
        /// <summary>Bytes of a picture's hash kept in a code (its 32 hex characters).</summary>
        const int HashBytes = 16;

        /// <summary>A surface's pattern or picture.</summary>
        internal struct Look
        {
            public byte Kind, Size;
            public string Hash;
            public bool IsPicture => Kind == Patterns.Picture;
            public PatternId Pattern => IsPicture ? PatternId.None : (PatternId)Kind;
        }

        internal readonly Look[] Looks = new Look[4];

        internal readonly Color32?[] Surfaces = new Color32?[4];
        internal readonly Color32?[] Lights = new Color32?[6];
        internal readonly Color32?[] Parts = new Color32?[ShipPainter.Parts.All.Length];

        int Slots => Surfaces.Length + Lights.Length + Parts.Length;
        int BaseSlots => Surfaces.Length + Lights.Length + ShipPainter.Parts.CodeBaseParts;
        Color32? this[int i]
        {
            get => i < Surfaces.Length ? Surfaces[i] : i < Surfaces.Length + Lights.Length ? Lights[i - Surfaces.Length] : Parts[i - Surfaces.Length - Lights.Length];
            set
            {
                if (i < Surfaces.Length) Surfaces[i] = value;
                else if (i < Surfaces.Length + Lights.Length) Lights[i - Surfaces.Length] = value;
                else Parts[i - Surfaces.Length - Lights.Length] = value;
            }
        }

        internal static PaintJob FromSettings()
        {
            var j = new PaintJob();
            foreach (var s in ShipPainter.Surfaces.All) j.Surfaces[(int)s] = ToC32(Settings.Parse(Settings.Colours[s].Value));
            for (int i = 0; i < j.Lights.Length; i++) j.Lights[i] = ToC32(Settings.Parse(Settings.Lights[i].Value));
            for (int i = 0; i < j.Parts.Length; i++) j.Parts[i] = ToC32(Settings.Parse(Settings.PartColours[i].Value));
            foreach (var s in ShipPainter.Surfaces.All) j.Looks[(int)s] = LookOf(Settings.PatternOf[s].Value, Settings.SizeOf[s].Value);
            return j;
        }

        /// <summary>A pattern setting as a Look (a picture that can't be found or read is no pattern).</summary>
        internal static Look LookOf(string pattern, string size)
        {
            var l = new Look { Size = (byte)Settings.SizeIndex(size) };
            pattern = pattern?.Trim() ?? "";
            if (pattern.StartsWith(Settings.PicturePrefix, StringComparison.OrdinalIgnoreCase))
            {
                var e = Pictures.Own(pattern.Substring(Settings.PicturePrefix.Length));
                if (e != null) { l.Kind = Patterns.Picture; l.Hash = e.Hash; }
            }
            else if (ShipPainter.Patterns.TryParse(pattern, out var p)) l.Kind = (byte)p;
            if (l.Kind == 0) l.Size = 0;
            return l;
        }

        /// <summary>Makes this the player's own paint job (empty slots go back to the game's own). Returns how many of its
        /// pictures aren't in this player's Pictures folder (those surfaces get no pattern).</summary>
        internal int ToSettings()
        {
            int missing = 0;
            foreach (var s in ShipPainter.Surfaces.All)
            {
                var l = Looks[(int)s];
                string v = "";
                if (l.IsPicture)
                {
                    var own = Pictures.OwnByHash(l.Hash) ?? Pictures.Keep(Pictures.ByHash(l.Hash));   // one that was sent: kept in the folder
                    if (own != null) v = Settings.PicturePrefix + own.File; else missing++;
                }
                else if (l.Kind != 0) v = l.Pattern.ToString();
                Settings.PatternOf[s].Value = v;
                Settings.SizeOf[s].Value = Settings.SizeNames[Mathf.Clamp(l.Size, 0, Settings.SizeNames.Length - 1)];
            }
            foreach (var s in ShipPainter.Surfaces.All) Settings.Colours[s].Value = Hex(Surfaces[(int)s]);
            for (int i = 0; i < Lights.Length; i++) Settings.Lights[i].Value = Hex(Lights[i]);
            for (int i = 0; i < Parts.Length; i++) Settings.PartColours[i].Value = Hex(Parts[i]);
            return missing;
        }

        internal Color? Surface(Surface s) => Surfaces[(int)s];
        internal Color? Light(int i) => Lights[i];
        internal Color? Part(int i) => Parts[i];

        internal string ToCode()
        {
            var ms = new MemoryStream();
            ms.WriteByte(Version);
            int mask = 0;
            for (int i = 0; i < BaseSlots; i++) if (this[i] != null) mask |= 1 << i;
            for (int k = 0; k < 4; k++) ms.WriteByte((byte)(mask >> (8 * k)));
            for (int i = 0; i < BaseSlots; i++)
                if (this[i] is Color32 c) { ms.WriteByte(c.r); ms.WriteByte(c.g); ms.WriteByte(c.b); }
            foreach (var l in Looks)
            {
                ms.WriteByte(l.Kind);
                if (l.Kind == 0) continue;
                ms.WriteByte(l.Size);
                if (l.IsPicture) for (int k = 0; k < HashBytes; k++) ms.WriteByte(Convert.ToByte(l.Hash.Substring(k * 2, 2), 16));
            }
            // extension block: how many later slots, a mask of them, their colours
            int extra = Slots - BaseSlots, emask = 0;
            for (int i = 0; i < extra; i++) if (this[BaseSlots + i] != null) emask |= 1 << i;
            if (emask != 0)
            {
                ms.WriteByte((byte)extra);
                for (int k = 0; k < 4; k++) ms.WriteByte((byte)(emask >> (8 * k)));
                for (int i = 0; i < extra; i++)
                    if (this[BaseSlots + i] is Color32 c) { ms.WriteByte(c.r); ms.WriteByte(c.g); ms.WriteByte(c.b); }
            }
            return Prefix + Convert.ToBase64String(ms.ToArray()).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }

        /// <summary>False for anything that isn't a Ship Painter code (spaces around it are fine).</summary>
        internal static bool TryParse(string code, out PaintJob job)
        {
            job = null;
            if (string.IsNullOrWhiteSpace(code)) return false;
            code = code.Trim();
            if (!code.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase) || code.Length > LongestCode) return false;
            byte[] b;
            try
            {
                var s = code.Substring(Prefix.Length).Replace('-', '+').Replace('_', '/');
                b = Convert.FromBase64String(s + new string('=', (4 - s.Length % 4) % 4));
            }
            catch (FormatException) { return false; }
            if (b.Length < 5 || b[0] < 1) return false;   // newer versions start with these same fields
            var j = new PaintJob();
            int mask = b[1] | (b[2] << 8) | (b[3] << 16) | (b[4] << 24), at = 5;
            for (int i = 0; i < j.BaseSlots; i++)
            {
                if ((mask & (1 << i)) == 0) continue;
                if (at + 3 > b.Length) return false;
                j[i] = new Color32(b[at], b[at + 1], b[at + 2], 255);
                at += 3;
            }
            if (b[0] >= 2) at = ReadLooks(b, at, j);
            if (at > 0 && at + 5 <= b.Length)
            {
                int extra = b[at], emask = b[at + 1] | (b[at + 2] << 8) | (b[at + 3] << 16) | (b[at + 4] << 24);
                at += 5;
                for (int i = 0; i < extra; i++)
                {
                    if ((emask & (1 << i)) == 0) continue;
                    if (at + 3 > b.Length) break;
                    if (j.BaseSlots + i < j.Slots) j[j.BaseSlots + i] = new Color32(b[at], b[at + 1], b[at + 2], 255);
                    at += 3;
                }
            }
            job = j;
            return true;
        }

        /// <summary>The patterns of a version 2 code; if they're cut short, none (the colours still count). Returns where the
        /// patterns end, or -1 if they were cut short.</summary>
        static int ReadLooks(byte[] b, int at, PaintJob j)
        {
            var looks = new Look[4];
            for (int s = 0; s < 4; s++)
            {
                if (at >= b.Length) return -1;
                var l = new Look { Kind = b[at++] };
                if (l.Kind != 0)
                {
                    if (at >= b.Length) return -1;
                    l.Size = (byte)Math.Min((int)b[at++], Settings.SizeNames.Length - 1);
                    if (l.IsPicture)
                    {
                        if (at + HashBytes > b.Length) return -1;
                        l.Hash = BitConverter.ToString(b, at, HashBytes).Replace("-", "").ToLowerInvariant();
                        at += HashBytes;
                    }
                    else if (!Enum.IsDefined(typeof(PatternId), l.Kind)) l = default;   // a pattern from a later version: none here
                }
                looks[s] = l;
            }
            Array.Copy(looks, j.Looks, 4);
            return at;
        }

        static Color32? ToC32(Color? c) => c.HasValue ? (Color32?)(Color32)c.Value : null;
        static string Hex(Color32? c) => c.HasValue ? "#" + ColorUtility.ToHtmlStringRGB(c.Value) : "";
    }
}
