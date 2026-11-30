using System;
using UnityEngine;
namespace Abyss.Core
{
    /// <summary>Whether the player currently ignores physical hits (dodge i-frames).</summary>
    public interface IEvasionState
    {
        /// <summary>True inside the roll's invulnerability window.</summary>
        bool IsInvulnerable { get; }
    }

    public sealed partial class GameEvents
    {
        /// <summary>Raised when a dodge roll starts; carries the world roll direction.</summary>
        public event Action<Vector3> DodgeStarted;
        /// <summary>Raised when a physical hit is negated by i-frames; carries the attacker position.</summary>
        public event Action<Vector3> DodgeEvaded;
        /// <summary>Raised when a climb dash starts; carries the wall-plane direction (x right, y up).</summary>
        public event Action<Vector2> ClimbDashed;
        /// <summary>Raised on each animated foot plant; carries the foot position and 0-1 intensity (speed).</summary>
        public event Action<Vector3, float> Footstep;
        /// <summary>Raised when on-foot exhaustion starts (true) or ends (false).</summary>
        public event Action<bool> ExhaustionChanged;
        /// <summary>Raised while sliding in contact with the slope; carries the feet position and 0-1 speed.</summary>
        public event Action<Vector3, float> SlideSpray;
        /// <summary>Raised when a fall is absorbed by a soft volume; carries the point, what it was and the 0-1 strength.</summary>
        public event Action<Vector3, CushionKind, float> CushionImpact;
        /// <summary>Publishes a soft landing.</summary>
        public void RaiseCushionImpact(Vector3 point, CushionKind kind, float strength) => CushionImpact?.Invoke(point, kind, strength);
        /// <summary>Publishes slide snow spray.</summary>
        public void RaiseSlideSpray(Vector3 position, float speed) => SlideSpray?.Invoke(position, speed);
        /// <summary>Publishes a foot plant.</summary>
        public void RaiseFootstep(Vector3 position, float intensity) => Footstep?.Invoke(position, intensity);
        /// <summary>Publishes an exhaustion change.</summary>
        public void RaiseExhaustionChanged(bool exhausted) => ExhaustionChanged?.Invoke(exhausted);
        /// <summary>Publishes a roll.</summary>
        public void RaiseDodgeStarted(Vector3 direction) => DodgeStarted?.Invoke(direction);
        /// <summary>Publishes a perfect dodge.</summary>
        public void RaiseDodgeEvaded(Vector3 origin) => DodgeEvaded?.Invoke(origin);
        /// <summary>Publishes a climb dash.</summary>
        public void RaiseClimbDashed(Vector2 direction) => ClimbDashed?.Invoke(direction);
    }
}
