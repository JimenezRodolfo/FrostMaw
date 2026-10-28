using System;
using UnityEngine;

namespace Abyss.Core
{
    public sealed partial class GameEvents
    {
        /// <summary>Raised once on a positive-to-zero stamina transition.</summary>
        public event Action StaminaDepleted;
        /// <summary>Raised when locomotion changes mode.</summary>
        public event Action<TraversalMode> TraversalChanged;
        /// <summary>Raised when player depth changes by a displayed meter.</summary>
        public event Action<float> DepthChanged;
        /// <summary>Raised for localized interaction hints.</summary>
        public event Action<string> InteractionChanged;
        /// <summary>Raised after piton count changes.</summary>
        public event Action<int> PitonCountChanged;
        /// <summary>Raised on a physical landing with the uninterrupted fall height.</summary>
        public event Action<float> PlayerLanded;
        /// <summary>Broadcasts the height measured by locomotion before movement.</summary>
        public void RaisePlayerLanded(float height) => PlayerLanded?.Invoke(height);
        /// <summary>Raised for fall damage, before a vitals system exists.</summary>
        public event Action<float> FallDamage;
        /// <summary>Broadcasts stamina depletion.</summary>
        public void RaiseStaminaDepleted() => StaminaDepleted?.Invoke();
        /// <summary>Broadcasts traversal mode.</summary>
        public void RaiseTraversalChanged(TraversalMode mode) => TraversalChanged?.Invoke(mode);
        /// <summary>Broadcasts vertical depth.</summary>
        public void RaiseDepthChanged(float depth) => DepthChanged?.Invoke(depth);
        /// <summary>Broadcasts a localized interaction hint key.</summary>
        public void RaiseInteractionChanged(string key) => InteractionChanged?.Invoke(key);
        /// <summary>Broadcasts remaining pitons.</summary>
        public void RaisePitonCountChanged(int count) => PitonCountChanged?.Invoke(count);
        /// <summary>Broadcasts fall damage.</summary>
        public void RaiseFallDamage(float amount) => FallDamage?.Invoke(amount);
    }
}

