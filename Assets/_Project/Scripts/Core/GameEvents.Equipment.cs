using System;

namespace Abyss.Core
{
    public sealed partial class GameEvents
    {
        /// <summary>Raised after physical damage applies, carrying the incoming impact for armor wear.</summary>
        public event Action<float> PhysicalDamageApplied;
        /// <summary>Broadcasts a damaging physical impact.</summary>
        public void RaisePhysicalDamageApplied(float incoming) => PhysicalDamageApplied?.Invoke(incoming);
        /// <summary>Raised after a complete equipment transaction and modifier recalculation.</summary>
        public event Action EquipmentChanged;
        /// <summary>Broadcasts the updated cached equipment state.</summary>
        public void RaiseEquipmentChanged() => EquipmentChanged?.Invoke();
    }
}
