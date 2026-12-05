using BepInEx;
using BepInEx.Logging;
using HarmonyLib;

namespace ShipPainter
{
    /// <summary>Ship Painter: colours for the ship's inside walls, floor, ceiling, outside, lights and parts, and patterns or pictures on the big surfaces.</summary>
    [BepInPlugin(Guid, Name, Version)]
    [BepInDependency(LethalConfigSupport.Guid, BepInDependency.DependencyFlags.SoftDependency)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "nine78.shippainter", Name = "Ship Painter", Version = "0.1.0";
        internal static ManualLogSource Log;

        void Awake()
        {
            Log = Logger;
            Settings.Bind(Config);
            Pictures.MakeFolder();
            LethalConfigSupport.TryRegister(Config, "Paint the ship: colours for the inside walls, floor, ceiling, outside, lights and parts; patterns and your own pictures as wallpaper.", Log, Settings.Live.ToArray());
            new Harmony(Guid).PatchAll(typeof(Plugin).Assembly);
#if DEBUG
            Tests.Probe.StartIfAsked(this);
            Tests.LanLive.StartIfAsked();
#endif
            Log.LogInfo($"{Name} {Version} loaded");
        }
    }
}
