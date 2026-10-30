using System;
using UnityEngine;
namespace Abyss.Systems
{
    /// <summary>City service offered by an NPC.</summary>
    public enum TraderKind { Merchant, Smith, Tailor, Cartographer, Elder }
    /// <summary>Data-only fixed-price supply offer.</summary>
    [Serializable]
    public struct TraderOffer
    {
        /// <summary>Definition granted by this offer.</summary>
        public ItemDataSO item;
        /// <summary>Units per purchase.</summary>
        [Min(1)] public int amount;
        /// <summary>Coins charged for the complete bundle.</summary>
        [Min(1)] public int price;
    }
    /// <summary>Stable merchant identity, service, localized dialogue and supply catalog.</summary>
    [CreateAssetMenu(menuName = "Abyss/Trader", fileName = "Trader")]
    public sealed class TraderDefinitionSO : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField, Tooltip("Persistent NPC ID.")] private string traderId;
        [SerializeField, Tooltip("Localized title.")] private string nameKey;
        [SerializeField, Tooltip("Localized greeting.")] private string greetingKey;
        [SerializeField, Tooltip("Service category.")] private TraderKind kind;
        [SerializeField, Tooltip("Supply bundles; unused by smith and tailor.")] private TraderOffer[] offers = Array.Empty<TraderOffer>();
        /// <summary>Stable NPC ID.</summary>
        public string TraderId => traderId;
        /// <summary>Localized NPC name.</summary>
        public string NameKey => nameKey;
        /// <summary>Localized introductory dialogue.</summary>
        public string GreetingKey => greetingKey;
        /// <summary>Contextual second line key.</summary>
        public string DetailKey => greetingKey + ".detail";
        /// <summary>Service type.</summary>
        public TraderKind Kind => kind;
        /// <summary>Number of offers.</summary>
        public int OfferCount => offers.Length;
        /// <summary>Reads one offer without exposing the backing array.</summary>
        public TraderOffer GetOffer(int index) => (uint)index < offers.Length ? offers[index] : default;
    }
}


