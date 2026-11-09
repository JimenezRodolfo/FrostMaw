using System;
namespace Abyss.Core
{
    /// <summary>Optional development-only destination for endgame review.</summary>
    public interface IEndgameDebugTarget
    {
        /// <summary>Teleports a live explorer to the Guardian ledge without modifying progression.</summary>
        bool TeleportToGuardian();
    }
    public sealed partial class GameEvents
    {
        /// <summary>Raised before the ending shot starts and when credits may be presented.</summary>
        public event Action<bool> EndingCinematicChanged;
        /// <summary>Publishes ownership of the unscaled ending shot.</summary>
        public void RaiseEndingCinematicChanged(bool running) => EndingCinematicChanged?.Invoke(running);
    }
}
