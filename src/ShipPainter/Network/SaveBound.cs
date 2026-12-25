using System;
using HarmonyLib;

namespace ShipPainter
{
    /// <summary>The paint job belongs to one save. The host's lobby paint job is kept in the save file (key ShipPainter_PaintJob) when the game saves, and the
    /// painter's settings are set from it when a lobby starts: a save painted before shows its paint, a new save starts with the game's
    /// own look. A save from before this version (it has progress but no paint key) keeps the paint the host has now, which is then saved
    /// into it. Fired (the game resets the save): the paint goes back to the game's own look, like the ship's furniture.
    /// Guests are untouched: they see the lobby's paint job as before, and their own settings don't change.</summary>
    [HarmonyPatch]
    internal static class SaveBound
    {
        internal const string Key = "ShipPainter_PaintJob";
        /// <summary>A key the game writes into every save that has been played: tells an old save from a new one.</summary>
        const string GameProgressKey = "GroupCredits";
        /// <summary>True while the settings are being set from the save (so that isn't taken as the player repainting).</summary>
        internal static bool Loading;

        static string File => GameNetworkManager.Instance?.currentSaveFileName;

        /// <summary>Host, at the start of a lobby (before its paint job is taken from the settings).</summary>
        internal static void LoadIntoSettings()
        {
            string file = File;
            if (string.IsNullOrEmpty(file) || GameNetworkManager.Instance == null || !GameNetworkManager.Instance.isHostingGame) return;
            try
            {
                if (ES3.KeyExists(Key, file))
                {
                    string code = ES3.Load(Key, file, "");
                    if (!PaintJob.TryParse(code, out var job)) { Plugin.Log.LogWarning($"{file}'s paint job can't be read by this version; the ship keeps your current paint"); return; }
                    Set(job);
                    Plugin.Log.LogInfo($"Painted the ship as saved in {file}");
                }
                else if (ES3.KeyExists(GameProgressKey, file))
                    Plugin.Log.LogInfo($"{file} was played before paint jobs were saved with it: it keeps your current paint, saved into it next time the game saves");
                else
                {
                    Set(new PaintJob());
                    Plugin.Log.LogInfo($"{file} is a new save: the ship starts with the game's own look");
                }
            }
            catch (Exception e) { Plugin.Log.LogError("Couldn't read the save's paint job; the ship keeps your current paint: " + e); }
        }

        static void Set(PaintJob job)
        {
            Loading = true;
            try
            {
                int missing = job.ToSettings();
                Settings.ShowHosts.ConfigFile.Save();
                if (missing > 0) Plugin.Log.LogWarning($"{missing} picture(s) of this save's paint job aren't in your Pictures folder; those surfaces get no pattern");
            }
            finally { Loading = false; }
        }

        /// <summary>The game saved: the host keeps the lobby's paint job in the same save file.</summary>
        [HarmonyPatch(typeof(GameNetworkManager), nameof(GameNetworkManager.SaveGame)), HarmonyPostfix]
        internal static void Saved()
        {
            try
            {
                var gnm = GameNetworkManager.Instance;
                if (gnm == null || !gnm.isHostingGame || string.IsNullOrEmpty(File) || StartOfRound.Instance == null || StartOfRound.Instance.isChallengeFile) return;
                string code = HostPaint.LobbyCode ?? PaintJob.FromSettings().ToCode();
                ES3.Save(Key, code, File);
            }
            catch (Exception e) { Plugin.Log.LogError("Couldn't save the paint job with the save: " + e); }
        }

        /// <summary>The crew was fired and the game reset the save: the paint goes with it.</summary>
        [HarmonyPatch(typeof(GameNetworkManager), nameof(GameNetworkManager.ResetSavedGameValues)), HarmonyPostfix]
        internal static void Fired()
        {
            try
            {
                var gnm = GameNetworkManager.Instance;
                if (gnm == null || !gnm.isHostingGame || string.IsNullOrEmpty(File)) return;
                ES3.DeleteKey(Key, File);
                Set(new PaintJob());
                HostPaint.Changed();
                Plugin.Log.LogInfo("Fired: the ship's paint goes back to the game's own look, like its furniture");
            }
            catch (Exception e) { Plugin.Log.LogError("Couldn't reset the paint job after firing: " + e); }
        }
    }
}
