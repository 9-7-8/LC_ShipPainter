using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;

namespace ShipPainter
{
    /// <summary>The paint job, for now as settings (the in-game painter, PaintScreen, edits these too). A colour is a hex code like #FF88CC;
    /// empty keeps the game's own. Every change shows straight away.</summary>
    internal static class Settings
    {
        internal static readonly Dictionary<Surface, ConfigEntry<string>> Colours = new Dictionary<Surface, ConfigEntry<string>>();
        internal static readonly ConfigEntry<string>[] Lights = new ConfigEntry<string>[Painter.LightPaths.Length];
        internal static readonly ConfigEntry<string>[] PartColours = new ConfigEntry<string>[ShipPainter.Parts.All.Length];
        internal static readonly List<string> Live = new List<string>();
        internal static ConfigFile File;
        internal static ConfigEntry<bool> ShowHosts;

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
            ShowHosts = c.Bind("Lobby", "ShowHostsPaintJob", true, "In someone else's lobby, show the host's paint job (everyone then sees the same ship). Off: you see your own colours there, and only you see them.");
            Live.Add("Lobby/ShowHostsPaintJob");
            c.SettingChanged += (_, __) =>
            {
                Painter.ApplyAll();
                if (!PaintScreen.IsOpen) HostPaint.HostChanged();   // the painter sends once, when it closes
            };
        }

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
