using Abyss.Core;
using Abyss.Systems;
using NUnit.Framework;
using UnityEngine;
namespace Abyss.Tests
{
    public sealed partial class Batch5SkillTests
    {
        /// <summary>Fractional recovery survives full inventory and JSON reload without paying the same break twice.</summary>
        [Test]
        public void ScrapperPreservesOwedMaterialsAcrossFullPackAndRestore()
        {
            UnlockBranch(5, 9); EmptyPack(); CraftingRecipeSO recipe = Recipe("improvised_pickaxe"); Supply(recipe);
            Assert.That(inventory.TryCraft(recipe), Is.True); int toolIndex = inventory.Find(recipe.Result); Assert.That(inventory.SelectTool(toolIndex), Is.True);
            ItemRecord crafted = ItemRecord.Capture(inventory.SelectedTool); crafted.currentDurability = 0.1f;
            ItemDataSO wood = inventory.ResolveItem("wood");
            ItemRecord[] packed = new ItemRecord[inventory.SlotCount]; packed[0] = crafted;
            for (int i = 1; i < packed.Length; i++) packed[i] = new ItemRecord { itemId = wood.ItemId, amount = wood.MaxStack };
            Assert.That(inventory.TryRestoreState(packed, 0), Is.True);
            Assert.That(inventory.WearSelectedTool(10000f), Is.True);
            Ingredient ingredient = recipe.GetIngredient(0); float first = ingredient.amount * 0.3f / recipe.ResultAmount;
            Assert.That(skills.MaterialCredit(ingredient.item.ItemId), Is.EqualTo(first).Within(0.0001f));
            Assert.That(inventory.WearSelectedTool(1f), Is.False);
            Assert.That(skills.MaterialCredit(ingredient.item.ItemId), Is.EqualTo(first).Within(0.0001f));
            Assert.That(inventory.TryRestoreState(packed, 0), Is.True); Assert.That(inventory.WearSelectedTool(10000f), Is.True);
            Assert.That(skills.MaterialCredit(ingredient.item.ItemId), Is.EqualTo(first * 2f).Within(0.0001f));
            ExpeditionSaveData data = JsonUtility.FromJson<ExpeditionSaveData>(JsonUtility.ToJson(session.CaptureState()));
            Assert.That(session.TryApplyState(data), Is.True);
            Assert.That(skills.MaterialCredit(ingredient.item.ItemId), Is.EqualTo(first * 2f).Within(0.0001f));
            int before = inventory.Count(ingredient.item); float owed = skills.MaterialCredit(ingredient.item.ItemId);
            Assert.That(inventory.TryRemove(wood, wood.MaxStack), Is.True);
            int removed = ingredient.item == wood ? wood.MaxStack : 0;
            Assert.That(inventory.Count(ingredient.item) - before + removed + skills.MaterialCredit(ingredient.item.ItemId), Is.EqualTo(owed).Within(0.0001f));
        }
        /// <summary>Armor wear emits one actual break recovery and never treats debug condition changes as break rewards.</summary>
        [Test]
        public void EquippedArmorRecoversOnlyOnActualBreak()
        {
            UnlockBranch(5, 9); EmptyPack(); CraftingRecipeSO recipe = Recipe("frostpine_head"); Supply(recipe); Assert.That(inventory.TryCraft(recipe), Is.True);
            EquipmentComponent equipment = inventory.GetComponent<EquipmentComponent>(); Assert.That(equipment.TryEquip(inventory.Find(recipe.Result)), Is.True);
            int breaks = 0; System.Action<string> observe = id => { if (id == recipe.Result.ItemId) breaks++; };
            GameBootstrap.Instance.Events.ItemBroken += observe;
            try
            {
                Assert.That(equipment.Wear(EquipmentSlot.Head, 10000f), Is.True); Assert.That(breaks, Is.EqualTo(1));
                Assert.That(equipment.Wear(EquipmentSlot.Head, 10000f), Is.False); equipment.SetCondition(0f); Assert.That(breaks, Is.EqualTo(1));
            }
            finally { GameBootstrap.Instance.Events.ItemBroken -= observe; }
            ExpeditionSaveData data = session.CaptureState(); Assert.That(data.scrapCredits.Length, Is.GreaterThan(0));
        }
    }
}
