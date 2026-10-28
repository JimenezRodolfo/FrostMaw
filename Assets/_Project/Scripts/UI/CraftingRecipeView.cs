using Abyss.Systems;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Abyss.UI
{
    /// <summary>Recipe button and fixed ingredient labels with availability coloring.</summary>
    public sealed class CraftingRecipeView : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Recipe command button.")] private Button button;
        [SerializeField, Tooltip("Localized recipe heading.")] private TMP_Text heading;
        [SerializeField, Tooltip("Prebuilt ingredient labels.")] private TMP_Text[] ingredients;
        [SerializeField, Tooltip("Palette source.")] private UIThemeSO theme;
        [SerializeField, Tooltip("Crafting gameplay commands.")] private CraftingManager crafting;
        [SerializeField, Tooltip("Recipe index."), Min(0)] private int index;
        /// <summary>Assigns generated button, labels and catalog index.</summary>
        public void Configure(Button command, TMP_Text title, TMP_Text[] needs, UIThemeSO palette, CraftingManager jobs, int recipeIndex)
        { button = command; heading = title; ingredients = needs; theme = palette; crafting = jobs; index = recipeIndex; }
        private void OnEnable() => button.onClick.AddListener(Begin);
        private void OnDisable() => button.onClick.RemoveListener(Begin);
        private void Begin() => crafting.Begin(index);
        /// <summary>Shows recipe, station and ingredient eligibility.</summary>
        public void Refresh(CraftingManager jobs, InventoryComponent inventory)
        {
            CraftingRecipeSO recipe = jobs.GetRecipe(index); if (recipe == null) return;
            heading.text = Loc.Get(recipe.NameKey); button.interactable = jobs.CanCraft(recipe);
            for (int i = 0; i < ingredients.Length; i++)
            {
                bool active = i < recipe.IngredientCount; ingredients[i].gameObject.SetActive(active); if (!active) continue;
                Ingredient need = recipe.GetIngredient(i); int owned = inventory.Count(need.item);
                ingredients[i].SetText(Loc.Get("craft.ingredient"), owned, need.amount);
                ingredients[i].color = owned >= need.amount ? theme.Text : theme.Warning;
            }
        }
    }
}

