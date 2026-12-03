using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShipPainter
{
    /// <summary>The built-in patterns. Each is a grey picture made in code once (on first use), so the surface's colour tints it
    /// the way Suit Tailor's patterns are tinted: white parts show the full colour, grey parts a darker shade of it. The numbers
    /// are stored in share codes: never renumber them, only add to the end.</summary>
    internal enum PatternId : byte
    {
        None = 0, Stripes = 1, Pinstripes = 2, Checks = 3, Dots = 4, Hearts = 5, Stars = 6, Wainscot = 7, Moulding = 8,
        Planks = 9, Tiles = 10, Diamonds = 11,
    }

    internal static class Patterns
    {
        /// <summary>A share code's mark for "a picture" in place of a built-in pattern.</summary>
        internal const byte Picture = 255;

        internal static readonly PatternId[] All =
        {
            PatternId.Stripes, PatternId.Pinstripes, PatternId.Checks, PatternId.Dots, PatternId.Hearts, PatternId.Stars,
            PatternId.Wainscot, PatternId.Moulding, PatternId.Planks, PatternId.Tiles, PatternId.Diamonds,
        };

        internal static string Label(PatternId p) => p switch
        {
            PatternId.Moulding => "Crown moulding",
            PatternId.Planks => "Wood planks",
            PatternId.Tiles => "Square tiles",
            PatternId.None => "None",
            _ => p.ToString(),
        };

        /// <summary>Patterns drawn as the whole height of a wall (a floor-to-ceiling strip), so they are never repeated upwards there.</summary>
        internal static bool WholeWall(PatternId p) => p == PatternId.Wainscot || p == PatternId.Moulding;

        /// <summary>Width over height of one repeat.</summary>
        internal static float Aspect(PatternId p) => WholeWall(p) ? 0.5f : 1f;

        internal static bool TryParse(string s, out PatternId p)
        {
            p = PatternId.None;
            if (string.IsNullOrWhiteSpace(s)) return false;
            s = s.Trim();
            foreach (var x in All)
                if (string.Equals(s, x.ToString(), StringComparison.OrdinalIgnoreCase) || string.Equals(s, Label(x), StringComparison.OrdinalIgnoreCase)) { p = x; return true; }
            return false;
        }

        static readonly Dictionary<PatternId, Texture2D> made = new Dictionary<PatternId, Texture2D>();

        /// <summary>The pattern's picture, made the first time it's asked for (a few ms) and kept.</summary>
        internal static Texture2D Texture(PatternId p)
        {
            if (p == PatternId.None) return null;
            if (made.TryGetValue(p, out var t) && t != null) return t;
            int w = 256, h = WholeWall(p) ? 512 : 256;   // Aspect: w / h
            var px = new Color32[w * h];
            Func<float, float, float> f = Shade(p);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    // 2x2 samples per pixel for soft edges
                    float v = 0;
                    for (int sy = 0; sy < 2; sy++)
                        for (int sx = 0; sx < 2; sx++)
                            v += f((x + 0.25f + sx * 0.5f) / w, (y + 0.25f + sy * 0.5f) / h);
                    byte b = (byte)Mathf.Clamp(Mathf.RoundToInt(v * 0.25f * 255f), 0, 255);
                    px[y * w + x] = new Color32(b, b, b, 255);
                }
            t = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = "Ship Painter " + p, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8 };
            t.SetPixels32(px);
            t.Apply(true, true);
            made[p] = t;
            return t;
        }

        static float Frac(float v) => v - Mathf.Floor(v);

        /// <summary>The grey (0..1) at a point of one repeat (u across, v up, both 0..1).</summary>
        static Func<float, float, float> Shade(PatternId p)
        {
            switch (p)
            {
                case PatternId.Stripes: return (u, v) => Frac(u * 4) < 0.5f ? 1f : 0.74f;
                case PatternId.Pinstripes: return (u, v) => Frac(u * 8) < 0.07f ? 0.6f : 1f;
                case PatternId.Checks: return (u, v) => ((int)(u * 4) + (int)(v * 4)) % 2 == 0 ? 1f : 0.68f;
                case PatternId.Diamonds: return (u, v) => Mathf.Abs(Frac(u * 3) - 0.5f) + Mathf.Abs(Frac(v * 3) - 0.5f) < 0.5f ? 1f : 0.7f;
                case PatternId.Dots:
                    return (u, v) =>
                    {
                        float cu = u * 4, cv = v * 4;
                        if (((int)cv & 1) == 1) cu += 0.5f;
                        float dx = Frac(cu) - 0.5f, dy = Frac(cv) - 0.5f;
                        return dx * dx + dy * dy < 0.2f * 0.2f ? 1f : 0.72f;
                    };
                case PatternId.Hearts:
                    return (u, v) =>
                    {
                        float cu = u * 3, cv = v * 3;
                        if (((int)cv & 1) == 1) cu += 0.5f;
                        float x = (Frac(cu) - 0.5f) * 3.2f, y = (Frac(cv) - 0.45f) * 3.2f;
                        float a = x * x + y * y - 1f;
                        return a * a * a - x * x * y * y * y <= 0f ? 1f : 0.74f;
                    };
                case PatternId.Stars:
                    return (u, v) =>
                    {
                        float cu = u * 3, cv = v * 3;
                        if (((int)cv & 1) == 1) cu += 0.5f;
                        return InStar(Frac(cu) - 0.5f, Frac(cv) - 0.5f, 0.32f, 0.13f) ? 1f : 0.7f;
                    };
                case PatternId.Tiles:
                    return (u, v) =>
                    {
                        float gu = Frac(u * 4), gv = Frac(v * 4);
                        return gu < 0.04f || gv < 0.04f ? 0.55f : 0.97f;
                    };
                case PatternId.Planks:
                    return (u, v) =>
                    {
                        // rows of planks, each row's joints in a different place, a gentle grain along each plank
                        int row = (int)(v * 6);
                        float rv = Frac(v * 6);
                        float shift = Hash(row);
                        float pu = u * 2 + shift;
                        int plank = (int)Mathf.Floor(pu) + row * 7;
                        if (rv < 0.05f || Frac(pu) < 0.012f) return 0.45f;
                        float tone = 0.78f + 0.17f * Hash(plank);
                        float grain = 0.05f * Mathf.Sin((u * 40f + Mathf.Sin(rv * 9f + plank) * 1.5f) * 3.1416f);
                        return tone + grain;
                    };
                case PatternId.Wainscot:
                    return (u, v) =>
                    {
                        // v: 0 = floor, 1 = ceiling. Baseboard, panels below a chair rail, plain above.
                        if (v < 0.045f) return 0.58f;
                        if (v < 0.055f) return 0.8f;
                        if (v > 0.38f && v < 0.41f) return v < 0.395f ? 0.62f : 0.9f;
                        if (v >= 0.41f) return 1f;
                        bool inPanel = u > 0.1f && u < 0.9f && v > 0.09f && v < 0.35f;
                        bool edge = inPanel && (u < 0.12f || u > 0.88f || v < 0.105f || v > 0.335f);
                        return edge ? 0.66f : inPanel ? 0.93f : 0.85f;
                    };
                case PatternId.Moulding:
                    return (u, v) =>
                    {
                        // a stepped crown moulding with small blocks under it at the top, a baseboard at the bottom
                        if (v < 0.04f) return 0.6f;
                        if (v < 0.05f) return 0.82f;
                        if (v > 0.97f) return 0.72f;
                        if (v > 0.945f) return 0.92f;
                        if (v > 0.93f) return 0.6f;
                        if (v > 0.905f) return Frac(u * 16) < 0.5f ? 0.88f : 0.66f;
                        if (v > 0.895f) return 0.7f;
                        return 1f;
                    };
            }
            return (u, v) => 1f;
        }

        static float Hash(int n)
        {
            unchecked { uint h = (uint)n * 2654435761u; h ^= h >> 13; h *= 1274126177u; h ^= h >> 16; return (h & 0xFFFF) / 65535f; }
        }

        /// <summary>A five-pointed star, point up, at the middle (x, y from -0.5 to 0.5).</summary>
        static bool InStar(float x, float y, float outer, float inner)
        {
            float r = Mathf.Sqrt(x * x + y * y);
            if (r > outer) return false;
            if (r < inner) return true;
            float a = Mathf.Atan2(x, y);                       // 0 straight up
            float seg = Mathf.PI * 2f / 5f;
            float t = Mathf.Abs(((a % seg) + seg) % seg - seg / 2f) / (seg / 2f);   // 0 at a point's middle... 1 between points
            // the edge between a point (outer) and the dip (inner) is a straight line; approximate by blending the radius
            float edge = Mathf.Lerp(inner, outer, Mathf.Pow(1f - t, 1.6f));
            return r < edge;
        }
    }
}
