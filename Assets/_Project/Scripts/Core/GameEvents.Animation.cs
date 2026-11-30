using System;

namespace Abyss.Core
{
    public sealed partial class GameEvents
    {
        /// <summary>Raised when the climber loses grip on a wet or icy wall and starts sliding down.</summary>
        public event Action ClimbSlipped;
        /// <summary>Raised after a consumable (food, water, medicine) is successfully used; carries the item id.</summary>
        public event Action<string> ItemConsumed;
        /// <summary>Raised when the player performs an attack; true for ranged (bow) shots.</summary>
        public event Action<bool> AttackPerformed;
        /// <summary>Broadcasts a grip loss while climbing.</summary>
        public void RaiseClimbSlipped() => ClimbSlipped?.Invoke();
        /// <summary>Broadcasts a consumed item id.</summary>
        public void RaiseItemConsumed(string itemId) => ItemConsumed?.Invoke(itemId);
        /// <summary>Broadcasts an attack and whether it was ranged.</summary>
        public void RaiseAttackPerformed(bool ranged) => AttackPerformed?.Invoke(ranged);
    }
}
