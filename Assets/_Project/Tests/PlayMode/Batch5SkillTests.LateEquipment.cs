using System.Collections;
using Abyss.Core;
using UnityEngine.TestTools;
using Abyss.Systems;
using NUnit.Framework;
using UnityEngine;
namespace Abyss.Tests
{
    public sealed partial class Batch5SkillTests
    {
        private void WearSet(string prefix)
        {
            EmptyPack(); EquipmentComponent gear = inventory.GetComponent<EquipmentComponent>();
            string[] slots = { "head", "torso", "legs", "boots", "gloves" };
            foreach (string slot in slots)
            { ItemDataSO item = inventory.ResolveItem(prefix + "_" + slot); Assert.That(item, Is.Not.Null); Assert.That(inventory.TryAdd(item, 1), Is.True); Assert.That(gear.TryEquip(inventory.Find(item)), Is.True); }
        }
        /// <summary>Crystal defense bonuses and independent crystal-tool protection disappear when their source pieces break.</summary>
        [Test]
        public void CrystalSetProtectsToolsAndBreakRemovesBothBonuses()
        {
            WearSet("crystal"); EquipmentComponent gear = inventory.GetComponent<EquipmentComponent>();
            Assert.That(gear.Stats.Warmth, Is.EqualTo(45f)); Assert.That(gear.Stats.Defense, Is.EqualTo(85f)); Assert.That(gear.Stats.CrystalWearReduction, Is.EqualTo(0.4f));
            Assert.That(inventory.GiveItem("pickaxe", 1), Is.True); inventory.SelectTool(inventory.Find(inventory.ResolveItem("pickaxe")));
            ItemInstance pickaxe = inventory.SelectedTool; float before = pickaxe.CurrentDurability;
            inventory.GetComponent<EquipmentDegradationHandler>().UseTool(2f, true);
            Assert.That(before - pickaxe.CurrentDurability, Is.EqualTo(GameBootstrap.Instance.Balance.ToolWear * 2f * 0.6f).Within(0.0001f));
            gear.Wear(EquipmentSlot.Torso, 10000f); Assert.That(gear.Stats.CrystalWearReduction, Is.EqualTo(0.15f).Within(0.0001f)); Assert.That(gear.Stats.Defense, Is.EqualTo(53f));
        }
        /// <summary>Light Hunter provides the authored low mass and piece/set bleeding resistance.</summary>
        [Test]
        public void LightHunterResistanceAndSetThresholdsUseIntactPieces()
        {
            WearSet("hunter"); EquipmentComponent gear = inventory.GetComponent<EquipmentComponent>();
            Assert.That(gear.Stats.Weight, Is.EqualTo(1.8f).Within(0.0001f)); Assert.That(gear.Stats.BleedResist, Is.EqualTo(0.85f).Within(0.0001f));
            vitals.ApplyStatus(SurvivalStatus.Bleeding, 10f); Assert.That(vitals.GetStatus(SurvivalStatus.Bleeding).Severity, Is.EqualTo(0.15f).Within(0.0001f));
            gear.Wear(EquipmentSlot.Head, 10000f); Assert.That(gear.Stats.BleedResist, Is.EqualTo(0.62f).Within(0.0001f));
            Assert.That(gear.Stats.Weight, Is.EqualTo(1.8f).Within(0.0001f));
        }
        /// <summary>The actual cavern shard deposit applies the same crystal/armor wear path as mined biome crystals.</summary>
        [UnityTest]
        public IEnumerator ActualShardDepositUsesCrystalProtection()
        {
            WearSet("crystal"); Assert.That(inventory.GiveItem("pickaxe", 1), Is.True); inventory.SelectTool(inventory.Find(inventory.ResolveItem("pickaxe")));
            ExtractableNode deposit = GameObject.Find("CrystalShardDeposit").GetComponent<ExtractableNode>();
            CharacterController capsule = inventory.GetComponent<CharacterController>(); capsule.enabled = false;
            inventory.transform.position = deposit.transform.position + Vector3.back; capsule.enabled = true;
            GameBootstrap.Instance.Events.RaisePlayerTeleported(inventory.transform.position); yield return Ready(); yield return null; yield return null;
            float before = inventory.SelectedTool.CurrentDurability;
            Assert.That(deposit.TryExtract(inventory, stamina, inventory.GetComponent<EquipmentDegradationHandler>(), vitals, GameBootstrap.Instance.Balance), Is.True);
            Assert.That(before - inventory.SelectedTool.CurrentDurability, Is.EqualTo(GameBootstrap.Instance.Balance.ToolWear * 2f * 0.6f).Within(0.0001f));
            Assert.That(inventory.Count(inventory.ResolveItem("crystal_shard")), Is.EqualTo(1));
        }
        /// <summary>Both deep armor tiers craft at raised Smith Hands caps and retain condition/caps through save/load.</summary>
        [Test]
        public void DeepArmorRecipesCraftAndPersistWithoutManualBindings()
        {
            UnlockBranch(5, 6); EmptyPack(); string[] ids = { "crystal_torso", "hunter_gloves" };
            foreach (string id in ids)
            {
                CraftingRecipeSO recipe = Recipe(id); Supply(recipe); Assert.That(inventory.TryCraft(recipe), Is.True);
                ItemInstance crafted = inventory.GetSlot(inventory.Find(recipe.Result)); Assert.That(crafted.MaximumDurability, Is.EqualTo(recipe.Result.MaxDurability * 1.25f));
                ArmorItemSO armor = (ArmorItemSO)recipe.Result; Assert.That(armor.IntactMesh, Is.Not.Null); Assert.That(armor.WornMesh, Is.Not.Null);
            }
            ExpeditionSaveData data = JsonUtility.FromJson<ExpeditionSaveData>(JsonUtility.ToJson(session.CaptureState())); Assert.That(session.TryApplyState(data), Is.True);
            foreach (string id in ids) { ItemInstance item = inventory.GetSlot(inventory.Find(inventory.ResolveItem(id))); Assert.That(item.MaximumDurability, Is.EqualTo(item.Data.MaxDurability * 1.25f)); }
        }
    }
}
