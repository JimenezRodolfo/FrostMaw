namespace Abyss.Core
{
    /// <summary>Integration point for the future inventory and vitals systems.</summary>
    public interface IDebugCheatTarget
    {
        /// <summary>Attempts to add a catalog item to the player inventory.</summary>
        bool GiveItem(string itemId, int amount);
        /// <summary>Attempts to set a named player stat.</summary>
        bool SetStat(string statId, float value);
    }
    /// <summary>Session god mode flag queried by future damage systems.</summary>
    public sealed class DebugCheatState
    {
        /// <summary>Whether development invulnerability is enabled.</summary>
        public bool GodMode { get; set; }
    }
}
