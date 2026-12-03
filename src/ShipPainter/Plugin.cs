using BepInEx;
using BepInEx.Logging;

namespace ShipPainter
{
    /// <summary>Ship Painter: colours, patterns and pictures for the ship, inside and out (work in progress).</summary>
    [BepInPlugin(Guid, Name, Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "nine78.shippainter", Name = "Ship Painter", Version = "0.1.0";
        internal static ManualLogSource Log;

        void Awake()
        {
            Log = Logger;
#if DEBUG
            Tests.Probe.StartIfAsked(this);
#endif
            Log.LogInfo($"{Name} {Version} loaded");
        }
    }
}
