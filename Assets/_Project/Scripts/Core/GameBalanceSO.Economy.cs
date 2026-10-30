using UnityEngine;
namespace Abyss.Core
{
    public sealed partial class GameBalanceSO
    {
        [Header("City economy")]
        [SerializeField, Tooltip("Coins in a new expedition."), Min(0)] private int startingCoins = 100;
        [SerializeField, Tooltip("Resonance for the first successful extraction of each relic type."), Min(0)] private int firstRelicResonance = 1;
        [SerializeField, Tooltip("Sale value required per large-sale resonance point."), Min(1)] private int largeSaleThreshold = 250;
        [SerializeField, Tooltip("Coins per restored durability point at the forge."), Min(0.01f)] private float repairCoinPerPoint = 0.5f;
        /// <summary>Initial coins for a new profile.</summary>
        public int StartingCoins => startingCoins;
        /// <summary>One-time resonance per extracted relic definition.</summary>
        public int FirstRelicResonance => firstRelicResonance;
        /// <summary>Per-transaction value for a large-sale resonance reward.</summary>
        public int LargeSaleThreshold => largeSaleThreshold;
        /// <summary>Forge price per missing durability point.</summary>
        public float RepairCoinPerPoint => repairCoinPerPoint;
    }
}
