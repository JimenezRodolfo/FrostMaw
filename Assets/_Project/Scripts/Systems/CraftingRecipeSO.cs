using System;
using UnityEngine;

namespace Abyss.Systems
{
    /// <summary>Required item count for a crafting transaction.</summary>
    [Serializable]
    public struct Ingredient
    {
        /// <summary>Required catalog definition.</summary>
        public ItemDataSO item;
        /// <summary>Required quantity.</summary>
        [Min(1)] public int amount;
    }
    /// <summary>Data-only crafting or repair transaction.</summary>
    [CreateAssetMenu(menuName = "Abyss/Crafting Recipe", fileName = "Recipe")]
    public sealed class CraftingRecipeSO : ScriptableObject
    {
        [Header("Recipe")]
        [SerializeField, Tooltip("Localized recipe title.")] private string nameKey;
        [SerializeField, Tooltip("Ingredients consumed atomically.")] private Ingredient[] ingredients = Array.Empty<Ingredient>();
        [SerializeField, Tooltip("Minimum station requirement.")] private CraftingStation station;
        [SerializeField, Tooltip("Craft duration in scaled seconds."), Min(0f)] private float seconds = 1f;
        [SerializeField, Tooltip("Crafted item; null for repair recipes.")] private ItemDataSO result;
        [SerializeField, Tooltip("Output stack size."), Min(1)] private int resultAmount = 1;
        [SerializeField, Tooltip("Whether this recipe repairs the selected tool.")] private bool repair;
        [SerializeField, Tooltip("Durability restored by a repair."), Min(0f)] private float repairAmount = 60f;
        [Header("Armor repair")]
        [SerializeField, Tooltip("Specific armor definition to repair; null keeps selected-tool repair.")] private ArmorItemSO armorRepairTarget;
        [SerializeField, Tooltip("Fraction of the armor instance cap restored."), Range(0f, 1f)] private float armorRepairFraction = 1f;
        /// <summary>Armor definition selected by this repair, or null for tool repair.</summary>
        public ArmorItemSO ArmorRepairTarget => armorRepairTarget;
        /// <summary>Proportion of the instance maximum restored by armor repair.</summary>
        public float ArmorRepairFraction => armorRepairFraction;
        /// <summary>Localized title key.</summary>
        public string NameKey => nameKey;
        /// <summary>Number of distinct ingredient entries.</summary>
        public int IngredientCount => ingredients.Length;
        /// <summary>Reads an ingredient without exposing its backing array.</summary>
        public Ingredient GetIngredient(int index) => ingredients[index];
        /// <summary>Required crafting station.</summary>
        public CraftingStation Station => station;
        /// <summary>Craft duration.</summary>
        public float Seconds => seconds;
        /// <summary>Output definition.</summary>
        public ItemDataSO Result => result;
        /// <summary>Output quantity.</summary>
        public int ResultAmount => resultAmount;
        /// <summary>Whether this is a tool repair.</summary>
        public bool IsRepair => repair;
        /// <summary>Restored durability for repair recipes.</summary>
        public float RepairAmount => repairAmount;
    }
}
