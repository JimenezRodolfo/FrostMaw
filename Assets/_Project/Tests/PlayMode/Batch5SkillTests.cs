using System;
using System.Collections;
using System.IO;
using Abyss.Core;
using Abyss.EditorTools;
using Abyss.Player;
using Abyss.Systems;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
namespace Abyss.Tests
{
    /// <summary>Real cumulative-scene skill transactions, effect consumers and lossless persistence.</summary>
    public sealed partial class Batch5SkillTests
    {
        private Scene original, scene;
        private SkillTreeManager skills;
        private PlayerStatsModifier stats;
        private InventoryComponent inventory;
        private EconomyComponent economy;
        private ExpeditionController session;
        private StaminaComponent stamina;
        private VitalsComponent vitals;
        private CraftingManager crafting;
        private AbyssLayerManager world;
        private float capture;
        /// <summary>Loads Batch 5 with a unique save destination and deterministic expedition time.</summary>
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            capture = Time.captureDeltaTime; Time.captureDeltaTime = 1f / 60f; original = SceneManager.GetActiveScene();
            yield return SceneManager.LoadSceneAsync(BatchSceneBuilder.Batch5ScenePath, LoadSceneMode.Additive);
            scene = SceneManager.GetSceneByPath(BatchSceneBuilder.Batch5ScenePath);
            Object.FindAnyObjectByType<GameStateManager>().BeginPlaying();
            skills = Object.FindAnyObjectByType<SkillTreeManager>(); Assert.That(skills.IsReady, Is.True);
            inventory = skills.GetComponent<InventoryComponent>(); stats = skills.GetComponent<PlayerStatsModifier>();
            economy = skills.GetComponent<EconomyComponent>(); stamina = skills.GetComponent<StaminaComponent>();
            vitals = skills.GetComponent<VitalsComponent>(); crafting = skills.GetComponent<CraftingManager>();
            skills.GetComponent<ThirdPersonClimbController>().enabled = false;
            session = Object.FindAnyObjectByType<ExpeditionController>();
            session.SetSavePath(Path.GetFullPath(Path.Combine(Application.dataPath, "../ExpeditionTestSaves/" + Guid.NewGuid().ToString("N") + "/save.json")));
            world = Object.FindAnyObjectByType<AbyssLayerManager>(); yield return Ready();
            MoveToShrine(); yield return null;
        }
        /// <summary>Unloads the cumulative scene and its streamed terrain.</summary>
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            RestoreSkillInput(); Time.timeScale = 1f; Time.captureDeltaTime = capture;
            if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
            if (scene.IsValid() && scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
            float deadline = Time.realtimeSinceStartup + 15f;
            while (HasSegments() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(HasSegments(), Is.False);
        }
        private static bool HasSegments()
        { for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).path.StartsWith(BatchSceneBuilder.WorldSegmentsPath, StringComparison.Ordinal)) return true; return false; }
        private IEnumerator Ready()
        { float end = Time.realtimeSinceStartup + 15f; while (!world.IsReady && Time.realtimeSinceStartup < end) yield return null; Assert.That(world.IsReady, Is.True); }
        private void MoveToShrine()
        {
            CharacterController capsule = skills.GetComponent<CharacterController>(); capsule.enabled = false;
            skills.transform.position = skills.Shrine.position + Vector3.back * 1.5f; capsule.enabled = true;
        }
        private void Fund(int points)
        { ExpeditionSaveData data = session.CaptureState(); data.resonancePoints = points; Assert.That(economy.TryRestore(data), Is.True); }
        private void UnlockBranch(int first, int last)
        { Fund(100); for (int i = first; i <= last; i++) Assert.That(skills.TryUnlock(i), Is.True, "Unlock " + i); }
        private CraftingRecipeSO Recipe(string id)
        { for (int i = 0; i < crafting.RecipeCount; i++) { CraftingRecipeSO r = crafting.GetRecipe(i); if (!r.IsRepair && r.Result != null && r.Result.ItemId == id) return r; } Assert.Fail("Missing recipe " + id); return null; }
        private void EmptyPack() => Assert.That(inventory.TryRestoreState(new ItemRecord[inventory.SlotCount], -1), Is.True);
        private void Supply(CraftingRecipeSO recipe)
        { for (int i = 0; i < recipe.IngredientCount; i++) { Ingredient ingredient = recipe.GetIngredient(i); Assert.That(inventory.TryAdd(ingredient.item, ingredient.amount), Is.True); } }
        /// <summary>Prerequisites, affordability, duplicate clicks and point publication form one committed transaction.</summary>
        [Test]
        public void UnlockIsOrderedAtomicAndCannotSpendTwice()
        {
            Fund(1); Assert.That(skills.TryUnlock(1), Is.False);
            bool notified = false;
            Action observe = () => { notified = true; Assert.That(skills.IsUnlocked(0), Is.True); Assert.That(stats.MaxStaminaMultiplier, Is.EqualTo(1.2f).Within(0.001f)); Assert.That(economy.ResonancePoints, Is.Zero); };
            GameBootstrap.Instance.Events.EconomyChanged += observe;
            try { Assert.That(skills.TryUnlock(0), Is.True); Assert.That(notified, Is.True); Assert.That(skills.TryUnlock(0), Is.False); Assert.That(skills.TryUnlock(1), Is.False); }
            finally { GameBootstrap.Instance.Events.EconomyChanged -= observe; }
            Assert.That(stamina.Maximum, Is.EqualTo(GameBootstrap.Instance.Balance.MaxStamina * 1.2f).Within(0.001f));
        }
        /// <summary>The shrine refuses remote, busy and paused progression.</summary>
        [Test]
        public void ShrineEnforcesWorldAndFlowGates()
        {
            Fund(100); Vector3 originalPosition = skills.transform.position;
            skills.transform.position += Vector3.right * 20f; Assert.That(skills.TryUnlock(0), Is.False); skills.transform.position = originalPosition;
            Object.FindAnyObjectByType<GameStateManager>().Pause(); Assert.That(skills.TryUnlock(0), Is.False);
            Object.FindAnyObjectByType<GameStateManager>().BeginPlaying(); Assert.That(skills.TryUnlock(0), Is.True);
        }
        /// <summary>All fifteen IDs produce separate GDD effect values and survive ID-only reconstruction.</summary>
        [Test]
        public void FifteenSkillsFeedSpecificCachedEffects()
        {
            UnlockBranch(0, 14);
            Assert.That(economy.ResonancePoints, Is.EqualTo(55));
            stats.SetBiomeEnvironment(1.3f, 2f, 2f, true);
            Assert.That(stats.ClimbEnvironmentMultiplier, Is.EqualTo(1.15f).Within(0.0001f));
            Assert.That(stats.ClimbJumpMultiplier, Is.EqualTo(0.65f)); Assert.That(stats.HasRapidDescent, Is.True);
            Assert.That(stats.CraftedDurabilityMultiplier, Is.EqualTo(1.25f)); Assert.That(stats.HealingMultiplier, Is.EqualTo(1.3f));
            Assert.That(stats.VitalDrainMultiplier, Is.EqualTo(0.8f)); Assert.That(stats.CrystalSkillWearMultiplier, Is.EqualTo(0.5f));
            Assert.That(stats.FaunaMeleeMultiplier, Is.EqualTo(1.15f)); Assert.That(stats.MeadowDamageMultiplier, Is.EqualTo(0.8f));
            Assert.That(stats.TraversalVibrationMultiplier, Is.EqualTo(0.6f)); Assert.That(stats.HasCardiacSynchrony, Is.True); Assert.That(stats.ExecutionMultiplier, Is.EqualTo(3f));
            ExpeditionSaveData data = session.CaptureState(); Assert.That(data.unlockedSkillIds.Length, Is.EqualTo(15));
            data.skillModifiers = default; Assert.That(session.TryApplyState(data), Is.True); Assert.That(stats.HasRapidDescent, Is.True);
        }
        /// <summary>Crafting changes only new durable outputs; grants retain the definition cap.</summary>
        [Test]
        public void SmithHandsCraftsToolsWeaponsAndArmorAtRaisedCap()
        {
            UnlockBranch(5, 6); EmptyPack(); string[] outputs = { "improvised_pickaxe", "spear", "frostpine_head" };
            foreach (string id in outputs)
            {
                CraftingRecipeSO recipe = Recipe(id); Supply(recipe); Assert.That(inventory.TryCraft(recipe), Is.True);
                ItemInstance crafted = inventory.GetSlot(inventory.Find(recipe.Result));
                Assert.That(crafted.MaximumDurability, Is.EqualTo(recipe.Result.MaxDurability * 1.25f));
                Assert.That(crafted.CurrentDurability, Is.EqualTo(crafted.MaximumDurability));
            }
            Assert.That(inventory.GiveItem("pickaxe", 1), Is.True);
            ItemInstance granted = inventory.GetSlot(inventory.Find(inventory.ResolveItem("pickaxe"))); Assert.That(granted.MaximumDurability, Is.EqualTo(granted.Data.MaxDurability));
        }
        /// <summary>Medicine heals the extra fraction and clears bleeding before consuming a single unit.</summary>
        [Test]
        public void PharmacologyUsesTheRealConsumablePath()
        {
            UnlockBranch(5, 7); vitals.SetStat("health", 10f); vitals.ApplyStatus(SurvivalStatus.Bleeding, 30f);
            ConsumableItemSO meal = (ConsumableItemSO)inventory.ResolveItem("cooked_meat"); inventory.TryAdd(meal, 1); int before = inventory.Count(meal);
            Assert.That(inventory.GetComponent<SurvivalInteractionController>().ConsumeSlot(inventory.Find(meal)), Is.True);
            Assert.That(vitals.Health, Is.EqualTo(10f + meal.Healing * 1.3f).Within(0.001f));
            Assert.That(vitals.GetStatus(SurvivalStatus.Bleeding).Remaining, Is.Zero); Assert.That(inventory.Count(meal), Is.EqualTo(before - 1));
        }
        /// <summary>Crystal reduction applies after biome cost once and never discounts ordinary extraction.</summary>
        [Test]
        public void PreciseStrikeOnlyHalvesCrystalWear()
        {
            UnlockBranch(5, 8); ItemInstance tool = inventory.SelectedTool; float before = tool.CurrentDurability;
            EquipmentDegradationHandler wear = inventory.GetComponent<EquipmentDegradationHandler>();
            stats.SetBiomeEnvironment(1f, 1f, 2f, true); Assert.That(wear.UseTool(1f, true), Is.True);
            Assert.That(before - tool.CurrentDurability, Is.EqualTo(GameBootstrap.Instance.Balance.ToolWear).Within(0.001f));
            before = tool.CurrentDurability; Assert.That(wear.UseTool(1f, false), Is.True);
            Assert.That(before - tool.CurrentDurability, Is.EqualTo(GameBootstrap.Instance.Balance.ToolWear).Within(0.001f));
        }
        /// <summary>Second Wind restores half capacity once and preserves its cooldown through expedition restore.</summary>
        [UnityTest]
        public IEnumerator SecondWindCooldownSurvivesReloadAndPause()
        {
            UnlockBranch(0, 4); stamina.SetCurrent(0f); Assert.That(stats.TryRecoverClimbing(stamina), Is.True);
            Assert.That(stamina.Normalized, Is.EqualTo(0.5f).Within(0.001f)); stamina.SetCurrent(0f); Assert.That(stats.TryRecoverClimbing(stamina), Is.False);
            ExpeditionSaveData data = session.CaptureState(); Assert.That(session.TryApplyState(data), Is.True); yield return Ready();
            float remaining = stats.SecondWindRemaining; Time.timeScale = 0f; yield return null; yield return null;
            Assert.That(stats.SecondWindRemaining, Is.EqualTo(remaining).Within(0.001f)); Time.timeScale = 1f;
            Assert.That(stats.TryRecoverClimbing(stamina), Is.False);
        }
        /// <summary>Malformed ownership and cooldowns are rejected before any live state changes.</summary>
        [Test]
        public void InvalidSkillSaveCannotPartiallyMutateTheExpedition()
        {
            UnlockBranch(0, 0); ExpeditionSaveData originalData = session.CaptureState();
            string[] invalid = { "unknown", skills.GetNode(0).SkillId, skills.GetNode(0).SkillId };
            ExpeditionSaveData data = JsonUtility.FromJson<ExpeditionSaveData>(JsonUtility.ToJson(originalData)); data.unlockedSkillIds = invalid; data.coins += 500;
            Assert.That(session.TryApplyState(data), Is.False); Assert.That(economy.Coins, Is.EqualTo(originalData.coins));
            data.unlockedSkillIds = new[] { skills.GetNode(2).SkillId }; Assert.That(session.TryApplyState(data), Is.False);
            data.unlockedSkillIds = originalData.unlockedSkillIds; data.secondWindRemaining = float.NaN; Assert.That(session.TryApplyState(data), Is.False);
            Assert.That(skills.IsUnlocked(0), Is.True); Assert.That(skills.IsUnlocked(2), Is.False);
        }
    }
}
