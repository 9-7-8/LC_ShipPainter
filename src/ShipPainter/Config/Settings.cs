using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;

namespace ShipPainter
{
    /// <summary>The paint job, as settings (the in-game painter, PaintScreen, edits these too). A colour is a hex code like #FF88CC;
    /// empty keeps the game's own. Every change shows straight away.</summary>
    internal static class Settings
    {
        internal static readonly Dictionary<Surface, ConfigEntry<string>> Colours = new Dictionary<Surface, ConfigEntry<string>>();
        internal static readonly ConfigEntry<string>[] Lights = new ConfigEntry<string>[Painter.LightPaths.Length];
        internal static readonly ConfigEntry<string>[] PartColours = new ConfigEntry<string>[ShipPainter.Parts.All.Length];
        internal static readonly List<string> Live = new List<string>();
        internal static ConfigFile File;
        internal static ConfigEntry<bool> ShowHosts;
        internal static readonly Dictionary<Surface, ConfigEntry<string>> PatternOf = new Dictionary<Surface, ConfigEntry<string>>();
        internal static readonly Dictionary<Surface, ConfigEntry<string>> SizeOf = new Dictionary<Surface, ConfigEntry<string>>();
        /// <summary>Pattern sizes, and how many times each repeats up a wall. Stored in share codes by place: only add to the end.</summary>
        internal static readonly string[] SizeNames = { "Huge", "Large", "Medium", "Small" };
        internal static readonly int[] SizeRepeats = { 1, 2, 4, 8 };
        internal const string PicturePrefix = "picture:";

        internal static void Bind(ConfigFile c)
        {
            File = c;
            foreach (var s in Surfaces.All)
            {
                Colours[s] = c.Bind("Colours", s.ToString(), "", $"The colour of the ship's {Surfaces.Label(s).ToLowerInvariant()}, as a hex code like #FF88CC. It tints the game's own texture. Empty: the game's own colour.");
                Live.Add("Colours/" + s);
            }
            for (int i = 0; i < Lights.Length; i++)
            {
                Lights[i] = c.Bind("Lights", "Light" + (i + 1), "", $"The colour of the ship's ceiling light {i + 1} (of {Lights.Length}), as a hex code like #FFE0C0. Empty: the game's own.");
                Live.Add("Lights/Light" + (i + 1));
            }
            for (int i = 0; i < PartColours.Length; i++)
            {
                var part = ShipPainter.Parts.All[i];
                PartColours[i] = c.Bind("Parts", part.Key, "", $"The colour of the ship's {part.Label.ToLowerInvariant()}, as a hex code like #FF88CC. It tints the game's own texture. Empty: the game's own colour.");
                Live.Add("Parts/" + part.Key);
            }
            foreach (var s in Surfaces.All)
            {
                var name = Surfaces.Label(s).ToLowerInvariant();
                PatternOf[s] = c.Bind("Patterns", s.ToString(), "", $"A pattern or picture on the ship's {name}, tinted by its colour. One of: "
                    + string.Join(", ", Patterns.All.Select(p => p.ToString())) + $"; or {PicturePrefix}FILE for one of your own PNG or JPG pictures in BepInEx/config/ShipPainter/Pictures "
                    + "(the host's pictures are sent to everyone). Empty: the game's own texture.");
                SizeOf[s] = c.Bind("Patterns", s + "Size", "Large", new ConfigDescription($"How big the pattern or picture on the {name} is: Huge fills a wall's height once, Large twice, Medium 4 times, Small 8 times. (Wainscot and Crown moulding always fit a wall's height.)", new AcceptableValueList<string>(SizeNames)));
                Live.Add("Patterns/" + s); Live.Add("Patterns/" + s + "Size");
            }
            ShowHosts = c.Bind("Lobby", "ShowHostsPaintJob", true, "In someone else's lobby, show the lobby's paint job: everyone with Ship Painter sees the same ship, and whoever paints last changes it for everyone. Off: you see your own colours there, only you see them, and your changes aren't sent.");
            Live.Add("Lobby/ShowHostsPaintJob");
            c.SettingChanged += (_, e) =>
            {
                // a paint change made outside the painter becomes the lobby's; the painter sends once, when it closes with changes
                if (!PaintScreen.IsOpen && !SaveBound.Loading && e?.ChangedSetting != ShowHosts) HostPaint.Changed();
                if (!SaveBound.Loading) Painter.ApplyAll();
            };
        }

        /// <summary>A size setting's place in SizeNames (Large if it's something else).</summary>
        internal static int SizeIndex(string v) { int i = System.Array.IndexOf(SizeNames, v?.Trim()); return i < 0 ? 1 : i; }

        /// <summary>A colour from a hex code, with or without #; null if empty or not a colour.</summary>
        internal static Color? Parse(string hex)
        {
            if (string.IsNullOrWhiteSpace(hex)) return null;
            hex = hex.Trim();
            if (!hex.StartsWith("#")) hex = "#" + hex;
            return ColorUtility.TryParseHtmlString(hex, out var c) ? c : (Color?)null;
        }
    }
}
