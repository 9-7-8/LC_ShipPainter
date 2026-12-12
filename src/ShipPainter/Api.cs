using System;
using UnityEngine;

namespace ShipPainter
{
    /// <summary>For other mods (QUEUE 5hr, her standard 2026-12-08: content mods ship a public API). Read and set the ship's
    /// paint job as a share code, and hear when the ship is repainted. Call these from the main thread. Best effort stability:
    /// documented, and may still change before 1.0. Safe to find by reflection ("ShipPainter.Api"). Since 0.3.0.</summary>
    public static class Api
    {
        /// <summary>The four big surfaces, in share-code order.</summary>
        public enum ShipSurface { Walls = 0, Floor = 1, Ceiling = 2, Outside = 3 }

        /// <summary>The paint job the ship shows now as a share code ("SP1-..."): the lobby's if this player sees it, else their own.</summary>
        public static string CurrentCode => Painter.Active()?.ToCode() ?? PaintJob.FromSettings().ToCode();

        /// <summary>Makes a share code this player's paint job, as Paste code in the painter does: it becomes the lobby's paint
        /// job for everyone (a guest sends it to the host). Returns false if the code can't be read. Pictures it names that
        /// aren't in this player's Pictures folder get no pattern.</summary>
        public static bool Apply(string code)
        {
            if (!PaintJob.TryParse(code, out var job)) return false;
            SaveBound.Loading = true;
            try { job.ToSettings(); Settings.ShowHosts.ConfigFile.Save(); }
            finally { SaveBound.Loading = false; }
            HostPaint.Changed();
            Painter.ApplyAll();
            return true;
        }

        /// <summary>The colour a surface shows now (the game's own if it isn't painted; grey if the ship isn't loaded).</summary>
        public static Color ColourOf(ShipSurface surface) => Painter.Shown((Surface)(byte)surface);

        /// <summary>Raised after the ship has been painted again (a setting changed, the lobby's paint job arrived, a new ship
        /// loaded). Exceptions thrown by a listener are logged and don't stop the painting.</summary>
        public static event Action Repainted;

        internal static void RaiseRepainted()
        {
            if (Repainted == null) return;
            foreach (Action a in Repainted.GetInvocationList())
                try { a(); } catch (Exception e) { Plugin.Log.LogWarning("Another mod's Repainted listener failed: " + e.Message); }
        }
    }
}
