using System.Collections;
using Abyss.Core;
using Abyss.EditorTools;
using Abyss.Player;
using Abyss.Systems;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
namespace Abyss.Tests
{
    public sealed partial class Batch4ExpeditionTests
    {
        private void EquipAdvanced(string prefix)
        {
            for (int i = 0; i < EquipmentComponent.SlotCount; i++)
            {
                ItemDataSO item = inventory.ResolveItem(prefix + "_" + SOGenerators.ArmorSuffix((EquipmentSlot)i));
                Assert.That(item, Is.Not.Null); Assert.That(inventory.TryAdd(item, 1), Is.True); Assert.That(equipment.TryEquip(inventory.Find(item)), Is.True);
            }
        }
        /// <summary>Full Resin insulation survives Wet, breaks remove protection and full Chitin reaches desert heat requirement.</summary>
        [UnityTest]
        public IEnumerator ResinWaterproofAndChitinHeatSandProtectionAreReal()
        {
            EquipAdvanced("resin"); Assert.That(equipment.Stats.Warmth, Is.EqualTo(60f)); Assert.That(equipment.Stats.WaterproofWarmth, Is.EqualTo(60f));
            Teleport(new Vector3(0f, -300f, GameBootstrap.Instance.Balance.ShaftRadius - 0.7f)); yield return Ready(); vitals.Simulate(1f);
            TemperatureComponent climate = inventory.GetComponent<TemperatureComponent>(); climate.Refresh();
            Assert.That(vitals.GetStatus(SurvivalStatus.Wet).Severity, Is.GreaterThan(0f)); Assert.That(climate.State.EffectiveWarmth, Is.EqualTo(60f).Within(0.01f)); Assert.That(climate.State.ColdExposure, Is.Zero);
            equipment.Wear(EquipmentSlot.Torso, 10000f); climate.Refresh(); Assert.That(equipment.GetPiece(EquipmentSlot.Torso).IsBroken, Is.True); Assert.That(climate.State.ColdExposure, Is.GreaterThan(0f));
            EquipAdvanced("chitin"); Teleport(new Vector3(0f, -700f, GameBootstrap.Instance.Balance.ShaftRadius - 0.7f)); yield return Ready(); climate.Refresh();
            Assert.That(equipment.Stats.HeatResist, Is.EqualTo(80f)); Assert.That(climate.State.HeatExposure, Is.Zero);
            PlayerStatsModifier stats = inventory.GetComponent<PlayerStatsModifier>(); Assert.That(stats.SandProtection, Is.EqualTo(0.75f));
            float protectedVisibility = RenderSettings.fogEndDistance; equipment.Wear(EquipmentSlot.Head, 10000f);
            Assert.That(stats.SandProtection, Is.Zero); Assert.That(RenderSettings.fogEndDistance, Is.LessThan(protectedVisibility));
            Assert.That(stats.EnvironmentThirstMultiplier, Is.EqualTo(2f));
        }
        /// <summary>Every advanced slot has usable crafting, camp repair, city repair, distinct icon and intact/worn prefabs.</summary>
        [UnityTest]
        public IEnumerator AdvancedRecipesAssetsAndSaveRoundTrip()
        {
            CraftingManager jobs = inventory.GetComponent<CraftingManager>();
            for (int tier = 2; tier <= 3; tier++) for (int i = 0; i < EquipmentComponent.SlotCount; i++)
            {
                ArmorItemSO item = (ArmorItemSO)inventory.ResolveItem((tier == 2 ? "resin_" : "chitin_") + SOGenerators.ArmorSuffix((EquipmentSlot)i));
                Assert.That(item.Icon, Is.Not.Null); Assert.That(item.IntactMesh, Is.Not.Null); Assert.That(item.WornMesh, Is.Not.Null); Assert.That(item.Tier, Is.EqualTo(tier));
                Assert.That(item.Set.ColdHungerReduction, Is.Zero); Assert.That(item.Set.FirstHypothermiaImmunity, Is.False);
                bool craft = false, camp = false, city = false;
                for (int r = 0; r < jobs.RecipeCount; r++)
                { CraftingRecipeSO recipe = jobs.GetRecipe(r); craft |= !recipe.IsRepair && recipe.Result == item && recipe.Station == CraftingStation.City; camp |= recipe.IsRepair && recipe.ArmorRepairTarget == item && recipe.Station == CraftingStation.Camp; city |= recipe.IsRepair && recipe.ArmorRepairTarget == item && recipe.Station == CraftingStation.City; }
                Assert.That(craft && camp && city, Is.True, item.ItemId);
            }
            HubEconomyTrader tailor = Trader(TraderKind.Tailor); yield return Approach(tailor);
            inventory.TryAdd(inventory.ResolveItem("resin"), 5); inventory.TryAdd(inventory.ResolveItem("wood"), 3); inventory.TryAdd(inventory.ResolveItem("wolf_pelt"), 2);
            int recipeIndex = -1; for (int i = 0; i < jobs.RecipeCount; i++) if (jobs.GetRecipe(i).Result == inventory.ResolveItem("resin_torso")) recipeIndex = i;
            Assert.That(tailor.CraftArmor(recipeIndex), Is.True); jobs.Simulate(10f); Assert.That(equipment.TryEquip(inventory.Find(inventory.ResolveItem("resin_torso"))), Is.True);
            yield return Found(0); Assert.That(session.SaveNow(), Is.True); equipment.SetCondition(0.1f); Assert.That(session.LoadNow(), Is.True);
            Assert.That(equipment.GetPiece(EquipmentSlot.Torso).Data.ItemId, Is.EqualTo("resin_torso")); Assert.That(equipment.GetPiece(EquipmentSlot.Torso).Condition, Is.EqualTo(1f));
        }
    }
}
