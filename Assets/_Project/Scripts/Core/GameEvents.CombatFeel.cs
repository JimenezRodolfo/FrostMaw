using System;
using UnityEngine;
namespace Abyss.Core
{
    /// <summary>What a hit landed on.</summary>
    public enum ImpactSurface
    {
        /// <summary>A damageable target (dummy, wildlife, boss).</summary>
        Target,
        /// <summary>Terrain or walls (bolts only).</summary>
        World
    }

    /// <summary>Allocation-free description of one landed hit for presentation (VFX, audio, hit-stop, UI).</summary>
    public readonly struct CombatImpact
    {
        /// <summary>World-space contact point.</summary>
        public readonly Vector3 Point;
        /// <summary>Surface normal facing the attacker.</summary>
        public readonly Vector3 Normal;
        /// <summary>Damage actually applied (0 on terrain).</summary>
        public readonly float Damage;
        /// <summary>Target or terrain.</summary>
        public readonly ImpactSurface Surface;
        /// <summary>Whether a bolt caused the impact.</summary>
        public readonly bool Ranged;
        /// <summary>Whether the hit was a stealth execution.</summary>
        public readonly bool Execution;
        /// <summary>Whether the hit killed the target.</summary>
        public readonly bool Killed;
        /// <summary>Whether the hit was the combo finisher.</summary>
        public readonly bool Finisher;
        /// <summary>Creates an impact snapshot.</summary>
        public CombatImpact(Vector3 point, Vector3 normal, float damage, ImpactSurface surface, bool ranged, bool execution, bool killed, bool finisher)
        { Point = point; Normal = normal; Damage = damage; Surface = surface; Ranged = ranged; Execution = execution; Killed = killed; Finisher = finisher; }
        /// <summary>Kills, executions and finishers get the heavy treatment.</summary>
        public bool Heavy => Killed || Execution || Finisher;
    }

    /// <summary>Read-only crossbow aim state polled by the reticle (no per-frame events).</summary>
    public interface IAimReadout
    {
        /// <summary>Whether a ranged weapon is selected.</summary>
        bool RangedEquipped { get; }
        /// <summary>Whether the aim button is held.</summary>
        bool IsAiming { get; }
        /// <summary>Focus 0 (just raised) to 1 (steady).</summary>
        float Focus { get; }
        /// <summary>Current shot spread in degrees.</summary>
        float SpreadDegrees { get; }
        /// <summary>Whether a bolt is loaded.</summary>
        bool Loaded { get; }
        /// <summary>Reload progress 0-1 (1 when loaded).</summary>
        float ReloadProgress { get; }
    }

    public sealed partial class GameEvents
    {
        /// <summary>Raised when a hit lands (delayed to the animation contact frame for melee).</summary>
        public event Action<CombatImpact> CombatImpacted;
        /// <summary>Raised on each melee swing with its combo step (0, 1, 2 = finisher).</summary>
        public event Action<int> MeleeSwing;
        /// <summary>Raised when crossbow aiming starts (true) or ends (false).</summary>
        public event Action<bool> AimChanged;
        /// <summary>Raised when a crossbow bolt is released.</summary>
        public event Action CrossbowFired;
        /// <summary>Raised when reloading starts (true) or a bolt is seated (false).</summary>
        public event Action<bool> CrossbowReloadChanged;
        /// <summary>Raised when the reduced screen-effects accessibility option changes.</summary>
        public event Action<bool> ReducedEffectsChanged;
        /// <summary>Publishes a landed hit.</summary>
        public void RaiseCombatImpacted(CombatImpact impact) => CombatImpacted?.Invoke(impact);
        /// <summary>Publishes a melee swing.</summary>
        public void RaiseMeleeSwing(int step) => MeleeSwing?.Invoke(step);
        /// <summary>Publishes an aim change.</summary>
        public void RaiseAimChanged(bool aiming) => AimChanged?.Invoke(aiming);
        /// <summary>Publishes a crossbow shot.</summary>
        public void RaiseCrossbowFired() => CrossbowFired?.Invoke();
        /// <summary>Publishes a reload change.</summary>
        public void RaiseCrossbowReloadChanged(bool reloading) => CrossbowReloadChanged?.Invoke(reloading);
        /// <summary>Publishes the reduced-effects option.</summary>
        public void RaiseReducedEffectsChanged(bool reduced) => ReducedEffectsChanged?.Invoke(reduced);
    }
}
