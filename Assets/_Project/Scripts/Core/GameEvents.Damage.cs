using System;
using UnityEngine;
namespace Abyss.Core
{
    /// <summary>Actual health lost with an optional world-space hit origin.</summary>
    public readonly struct DamageFeedback
    {
        /// <summary>Health actually removed after mitigation and invulnerability.</summary>
        public readonly float Amount;
        /// <summary>World-space attacker or impact origin.</summary>
        public readonly Vector3 Origin;
        /// <summary>Whether this hit supplies an origin for directional feedback.</summary>
        public readonly bool HasOrigin;
        /// <summary>Creates an allocation-free damage notification.</summary>
        public DamageFeedback(float amount, Vector3 origin, bool hasOrigin) { Amount = amount; Origin = origin; HasOrigin = hasOrigin; }
    }
    public sealed partial class GameEvents
    {
        /// <summary>Raised only when the player's health actually decreases.</summary>
        public event Action<DamageFeedback> DamageReceived;
        /// <summary>Publishes actual damage with optional provenance.</summary>
        public void RaiseDamageReceived(DamageFeedback hit) => DamageReceived?.Invoke(hit);
    }
}
