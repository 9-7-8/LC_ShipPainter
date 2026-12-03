using System;
using System.IO;
using UnityEngine;

namespace ShipPainter
{
    /// <summary>A whole paint job: a colour (or the game's own) for each surface and each ceiling light. It travels as a share
    /// code, which is how the host's paint job reaches everyone and how players copy one to a friend.</summary>
    internal class PaintJob
    {
        // SP1-<base64url> of: version (1), a 32-bit mask of which slots are painted (surfaces 0..3, lights 0..5, then
        // Parts.All in order), then r, g, b for each painted slot in that order. Later versions add patterns and pictures after this.
        const string Prefix = "SP1-";
        const int Version = 1;

        internal readonly Color32?[] Surfaces = new Color32?[4];
        internal readonly Color32?[] Lights = new Color32?[6];
        internal readonly Color32?[] Parts = new Color32?[ShipPainter.Parts.All.Length];

        int Slots => Surfaces.Length + Lights.Length + Parts.Length;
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
            return j;
        }

        /// <summary>Makes this the player's own paint job (empty slots go back to the game's own).</summary>
        internal void ToSettings()
        {
            foreach (var s in ShipPainter.Surfaces.All) Settings.Colours[s].Value = Hex(Surfaces[(int)s]);
            for (int i = 0; i < Lights.Length; i++) Settings.Lights[i].Value = Hex(Lights[i]);
            for (int i = 0; i < Parts.Length; i++) Settings.PartColours[i].Value = Hex(Parts[i]);
        }

        internal Color? Surface(Surface s) => Surfaces[(int)s];
        internal Color? Light(int i) => Lights[i];
        internal Color? Part(int i) => Parts[i];

        internal string ToCode()
        {
            var ms = new MemoryStream();
            ms.WriteByte(Version);
            int mask = 0;
            for (int i = 0; i < Slots; i++) if (this[i] != null) mask |= 1 << i;
            for (int k = 0; k < 4; k++) ms.WriteByte((byte)(mask >> (8 * k)));
            for (int i = 0; i < Slots; i++)
                if (this[i] is Color32 c) { ms.WriteByte(c.r); ms.WriteByte(c.g); ms.WriteByte(c.b); }
            return Prefix + Convert.ToBase64String(ms.ToArray()).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }

        /// <summary>False for anything that isn't a Ship Painter code (spaces around it are fine).</summary>
        internal static bool TryParse(string code, out PaintJob job)
        {
            job = null;
            if (string.IsNullOrWhiteSpace(code)) return false;
            code = code.Trim();
            if (!code.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase) || code.Length > 400) return false;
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
            for (int i = 0; i < j.Slots; i++)
            {
                if ((mask & (1 << i)) == 0) continue;
                if (at + 3 > b.Length) return false;
                j[i] = new Color32(b[at], b[at + 1], b[at + 2], 255);
                at += 3;
            }
            job = j;
            return true;
        }

        static Color32? ToC32(Color? c) => c.HasValue ? (Color32?)(Color32)c.Value : null;
        static string Hex(Color32? c) => c.HasValue ? "#" + ColorUtility.ToHtmlStringRGB(c.Value) : "";
    }
}
