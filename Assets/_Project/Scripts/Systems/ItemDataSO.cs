using UnityEngine;

namespace Abyss.Systems
{
    /// <summary>Immutable catalog definition shared by runtime item instances.</summary>
    [CreateAssetMenu(menuName = "Abyss/Items/Material", fileName = "Item")]
    public class ItemDataSO : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField, Tooltip("Stable save and console identifier.")] private string itemId;
        [SerializeField, Tooltip("Localized display name key.")] private string nameKey;
        [SerializeField, Tooltip("Localized description key.")] private string descriptionKey;
        [SerializeField, Tooltip("Pixel inventory icon.")] private Sprite icon;
        [Header("Inventory")]
        [SerializeField, Tooltip("Weight per unit in kilograms."), Min(0f)] private float weight = 0.1f;
        [SerializeField, Tooltip("Maximum stack size for nondurable items."), Range(1, 999)] private int maxStack = 20;
        [SerializeField, Tooltip("Maximum durability; zero for stackable resources."), Min(0f)] private float maxDurability;
        [SerializeField, Tooltip("Normal held model.")] private GameObject intactMesh;
        [SerializeField, Tooltip("Damaged held model.")] private GameObject wornMesh;
        /// <summary>Stable catalog identifier.</summary>
        public string ItemId => itemId;
        /// <summary>Localized name key.</summary>
        public string NameKey => nameKey;
        /// <summary>Localized description key.</summary>
        public string DescriptionKey => descriptionKey;
        /// <summary>Inventory sprite.</summary>
        public Sprite Icon => icon;
        /// <summary>Weight per unit.</summary>
        public float Weight => weight;
        /// <summary>Stack limit; durable items never stack.</summary>
        public int MaxStack => maxDurability > 0f ? 1 : maxStack;
        /// <summary>Base maximum durability.</summary>
        public float MaxDurability => maxDurability;
        /// <summary>Normal held model.</summary>
        public GameObject IntactMesh => intactMesh;
        /// <summary>Worn held model.</summary>
        public GameObject WornMesh => wornMesh;
    }
    /// <summary>Extraction capabilities required by resource nodes.</summary>
    public enum ToolKind { None, Pickaxe, Knife, Axe }
    /// <summary>Recipe station eligibility.</summary>
    public enum CraftingStation { Backpack, Camp, City }
}
