using UnityEngine;
namespace Abyss.Systems
{
    public sealed partial class SkillTreeManager
    {
        private float[] credits;
        private bool recovering;
        private int FindMaterial(string id)
        { for (int i = 0; i < materials.Length; i++) if (materials[i].ItemId == id) return i; return -1; }
        private void OnItemBroken(string id)
        {
            if (!ready || recovering || modifiers.ScrapRecovery <= 0f) return;
            ItemDataSO broken = inventory.ResolveItem(id);
            if (!(broken is ToolItemSO) && !(broken is WeaponItemSO) && !(broken is ArmorItemSO)) return;
            for (int r = 0; r < recipes.Length; r++)
            {
                CraftingRecipeSO recipe = recipes[r];
                if (recipe == null || recipe.IsRepair || recipe.Result != broken || recipe.ResultAmount <= 0) continue;
                for (int i = 0; i < recipe.IngredientCount; i++)
                {
                    Ingredient ingredient = recipe.GetIngredient(i); if (ingredient.item == null) continue;
                    int index = FindMaterial(ingredient.item.ItemId);
                    if (index >= 0) credits[index] += ingredient.amount * modifiers.ScrapRecovery / recipe.ResultAmount;
                }
                FlushCredits(); events.RaiseExpeditionChanged(); return;
            }
        }
        private void FlushCredits()
        {
            if (!ready || recovering || vitals.IsDead) return;
            recovering = true;
            for (int i = 0; i < materials.Length; i++)
            {
                int count = Mathf.FloorToInt(credits[i] + 0.00001f); if (count <= 0) continue;
                // Reduce the ledger before inventory callbacks observe the committed grant.
                if (!inventory.CanAdd(materials[i], count)) continue;
                credits[i] = Mathf.Max(0f, credits[i] - count);
                if (!inventory.TryAdd(materials[i], count)) credits[i] += count;
            }
            recovering = false;
        }
    }
}
