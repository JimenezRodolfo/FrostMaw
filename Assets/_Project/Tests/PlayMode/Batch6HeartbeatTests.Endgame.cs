using System;
using System.Collections;
using System.IO;
using Abyss.AI;
using Abyss.Core;
using Abyss.EditorTools;
using Abyss.Systems;
using Abyss.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;
namespace Abyss.Tests
{
    public sealed partial class Batch6HeartbeatTests
    {
        private BlindVibrationAI hunter;
        private VitalsComponent Vitals => movement.GetComponent<VitalsComponent>();
        private InventoryComponent Pack => movement.GetComponent<InventoryComponent>();
        private GameBalanceSO Balance => GameBootstrap.Instance.Balance;
        private IEnumerator EnterBlindEncounter(bool boss = false)
        {
            BlindVibrationAI[] actors = Object.FindObjectsByType<BlindVibrationAI>(FindObjectsSortMode.None);
            foreach (BlindVibrationAI ai in actors) if ((ai is FinalBossController) == boss) { hunter = ai; break; }
            Assert.That(hunter, Is.Not.Null);
            Teleport(hunter.transform.position + Vector3.forward * 4f); yield return Ready(); yield return null;
            foreach (BlindVibrationAI ai in actors) { ai.enabled = false; ai.SetEncounterActive(ai == hunter); }
            hunter.enabled = true; emitter.enabled = false;
            Assert.That(hunter.EncounterActive, Is.True);
        }
        /// <summary>Visible proximity and damage alone cannot reveal a silent player's position.</summary>
        [UnityTest]
        public IEnumerator BlindHuntersNeverUseSightOrDamageOrigin()
        {
            yield return EnterBlindEncounter();
            Vector3 before = hunter.transform.position;
            hunter.Simulate(0.5f); Assert.That(hunter.State, Is.EqualTo(BlindState.Idle)); Assert.That(hunter.transform.position, Is.EqualTo(before));
            Assert.That(hunter.ReceiveDamage(1f, movement.transform.position), Is.EqualTo(1f));
            Assert.That(hunter.IsAwareOf(movement.transform), Is.False); hunter.Simulate(0.5f); Assert.That(hunter.State, Is.EqualTo(BlindState.Idle));
        }
        /// <summary>Only audible events inside their three-dimensional radius acquire a fixed destination.</summary>
        [UnityTest]
        public IEnumerator HearingUsesRadiusAndRemembersOnlyTheLastNoise()
        {
            yield return EnterBlindEncounter(); Vector3 origin = hunter.transform.position + Vector3.right * 5f;
            GameBootstrap.Instance.Events.RaiseVibrationEmitted(origin, 4f); Assert.That(hunter.State, Is.EqualTo(BlindState.Idle));
            GameBootstrap.Instance.Events.RaiseVibrationEmitted(origin + Vector3.up * 30f, 6f); Assert.That(hunter.State, Is.EqualTo(BlindState.Idle));
            GameBootstrap.Instance.Events.RaiseVibrationEmitted(origin, 6f); Assert.That(hunter.LastHeardPosition, Is.EqualTo(origin)); Assert.That(hunter.IsAwareOf(movement.transform), Is.True);
            float previousX = hunter.transform.position.x; Teleport(hunter.transform.position + Vector3.left * 4f); hunter.Simulate(0.1f);
            Assert.That(hunter.LastHeardPosition, Is.EqualTo(origin)); Assert.That(hunter.transform.position.x, Is.GreaterThan(previousX));
            hunter.Simulate(Balance.VibrationMemory + 0.1f); Assert.That(hunter.State, Is.EqualTo(BlindState.Idle)); Assert.That(hunter.IsAwareOf(movement.transform), Is.False);
        }
        /// <summary>A heartbeat peak turns an otherwise inaudible action into an acquired target.</summary>
        [UnityTest]
        public IEnumerator HeartbeatAmplificationChangesActualEnemyHearing()
        {
            yield return EnterBlindEncounter(); Vector3 origin = hunter.transform.position + Vector3.forward * 6f;
            pulse.Simulate(Balance.HeartbeatPeriod * 0.5f); Assert.That(pulse.IsBeating, Is.False);
            emitter.Emit(origin, 3f, false); Assert.That(hunter.State, Is.EqualTo(BlindState.Idle));
            pulse.Simulate(Balance.HeartbeatPeriod * 0.5f); emitter.Emit(origin, 3f, false); Assert.That(hunter.State, Is.EqualTo(BlindState.Investigating));
        }
        /// <summary>Attacks land at the announced location; silently dodging prevents damage, while returning resolves armor damage.</summary>
        [UnityTest]
        public IEnumerator BlindAttackTelegraphsCanBeDodgedWithoutTracking()
        {
            yield return EnterBlindEncounter(); Vector3 point = hunter.transform.position + Vector3.forward;
            Teleport(point); GameBootstrap.Instance.Events.RaiseVibrationEmitted(point, 10f); hunter.Simulate(0.01f);
            Assert.That(hunter.State, Is.EqualTo(BlindState.Windup)); GameObject warning = hunter.transform.Find("SlamTelegraph").gameObject; Assert.That(warning.activeSelf, Is.True);
            float health = Vitals.Health; Teleport(point + Vector3.right * 4f); hunter.Simulate(Balance.BlindWindup + 0.01f);
            Assert.That(Vitals.Health, Is.EqualTo(health)); Assert.That(warning.activeSelf, Is.False);
            hunter.Simulate(Balance.BlindRecovery + 0.01f); Teleport(point); hunter.Simulate(Balance.BlindWindup + 0.01f);
            Assert.That(Vitals.Health, Is.LessThan(health));
        }
        /// <summary>The Guardian transitions through three phases, awards finite corpses and never resurrects on depth gating.</summary>
        [UnityTest]
        public IEnumerator GuardianPhasesAndDeathAreStable()
        {
            yield return EnterBlindEncounter(true); FinalBossController boss = (FinalBossController)hunter; Assert.That(boss.Phase, Is.EqualTo(1));
            float max = boss.MaximumHealth; boss.ReceiveDamage(max * 0.35f, Vector3.zero); Assert.That(boss.Phase, Is.EqualTo(2));
            boss.ReceiveDamage(max * 0.34f, Vector3.zero); Assert.That(boss.Phase, Is.EqualTo(3));
            Assert.That(boss.ReceiveDamage(10000f, Vector3.zero), Is.EqualTo(max * 0.31f).Within(0.001f)); Assert.That(boss.State, Is.EqualTo(BlindState.Dead));
            ExtractableNode[] nodes = boss.GetComponentsInChildren<ExtractableNode>(); foreach (ExtractableNode node in nodes) Assert.That(node.Available, Is.True);
            int charges = nodes[0].Charges; boss.SetEncounterActive(false); boss.SetEncounterActive(true); Assert.That(boss.IsAlive, Is.False); Assert.That(nodes[0].Charges, Is.EqualTo(charges));
            Assert.That(boss.ReceiveDamage(100f, Vector3.zero), Is.Zero);
        }
        /// <summary>The living Guardian remains outside the open shaft even while investigating noise at its center.</summary>
        [UnityTest]
        public IEnumerator GuardianNeverWalksIntoItsShaft()
        {
            yield return EnterBlindEncounter(true); Vector3 origin = new Vector3(0f, hunter.transform.position.y, 0f);
            for (int i = 0; i < 120; i++)
            { GameBootstrap.Instance.Events.RaiseVibrationEmitted(origin, 100f); hunter.Simulate(0.05f); Vector3 p = hunter.transform.position; Assert.That(Mathf.Abs(p.x) >= Balance.FinalShaftHalfWidth || Mathf.Abs(p.z) >= Balance.FinalShaftHalfWidth, Is.True); }
            Assert.That(hunter.transform.position.y, Is.GreaterThan(-3000.2f));
        }
        /// <summary>Successful real attacks emit combat noise even when they miss, while cooldown rejections remain silent.</summary>
        [Test]
        public void ActualAttackPublishesExactlyOneCommittedNoise()
        {
            int count = 0; Action<Vector3, float> handler = (p, r) => count++; emitter.OnVibrationEmitted += handler;
            try
            {
                movement.GetComponent<Abyss.Player.StaminaComponent>().SetCurrent(100f);
                Abyss.Player.PlayerCombatController combat = movement.GetComponent<Abyss.Player.PlayerCombatController>();
                Assert.That(combat.TryAttack(Vector3.back), Is.True); Assert.That(count, Is.EqualTo(1));
                Assert.That(combat.TryAttack(Vector3.back), Is.False); Assert.That(count, Is.EqualTo(1));
            }
            finally { emitter.OnVibrationEmitted -= handler; }
        }
        /// <summary>Real mining emits once only after tool, stamina and capacity gates accept extraction.</summary>
        [UnityTest]
        public IEnumerator ActualMiningPublishesNoiseOnlyOnSuccess()
        {
            ExtractableNode node = GameObject.Find("CrystalShardDeposit").GetComponent<ExtractableNode>();
            Teleport(node.transform.position + Vector3.back); yield return Ready(); yield return null;
            Assert.That(Pack.GiveItem("pickaxe", 1), Is.True); Pack.SelectTool(Pack.Find(Pack.ResolveItem("pickaxe")));
            int count = 0; Action<Vector3, float> handler = (p, r) => count++; emitter.OnVibrationEmitted += handler;
            try
            {
                var stamina = movement.GetComponent<Abyss.Player.StaminaComponent>(); var wear = movement.GetComponent<EquipmentDegradationHandler>();
                Assert.That(node.TryExtract(Pack, stamina, wear, Vitals, Balance), Is.True); Assert.That(count, Is.EqualTo(1));
                Assert.That(node.TryExtract(Pack, stamina, wear, Vitals, Balance), Is.False); Assert.That(count, Is.EqualTo(1));
            }
            finally { emitter.OnVibrationEmitted -= handler; }
        }
        /// <summary>Silent armor damping and cold protection disappear piece by piece when broken and survive save restoration.</summary>
        [Test]
        public void SilentArmorFeedsNoiseAndPersistsExactCondition()
        {
            Assert.That(Pack.TryRestoreState(new ItemRecord[Pack.SlotCount], -1), Is.True); EquipmentComponent gear = movement.GetComponent<EquipmentComponent>();
            foreach (string slot in new[] { "head", "torso", "legs", "boots", "gloves" })
            { ItemDataSO item = Pack.ResolveItem("silent_" + slot); Assert.That(item, Is.Not.Null); Assert.That(Pack.TryAdd(item, 1), Is.True); Assert.That(gear.TryEquip(Pack.Find(item)), Is.True); }
            Assert.That(gear.Stats.Warmth, Is.EqualTo(60f)); Assert.That(gear.Stats.WaterproofWarmth, Is.EqualTo(60f)); Assert.That(gear.Stats.Weight, Is.EqualTo(2.5f).Within(0.001f));
            Assert.That(emitter.CalculateIntensity(20f, false), Is.EqualTo(5f).Within(0.001f));
            gear.Wear(EquipmentSlot.Boots, 10000f); Assert.That(emitter.CalculateIntensity(20f, false), Is.EqualTo(12f).Within(0.001f));
            ExpeditionController session = Object.FindAnyObjectByType<ExpeditionController>(); ExpeditionSaveData data = JsonUtility.FromJson<ExpeditionSaveData>(JsonUtility.ToJson(session.CaptureState()));
            Assert.That(session.TryApplyState(data), Is.True); Assert.That(gear.GetPiece(EquipmentSlot.Boots).IsBroken, Is.True); Assert.That(gear.Stats.Warmth, Is.EqualTo(50f));
        }
        /// <summary>Every Silent piece has real craft and repair recipes plus both automatically bound visual conditions.</summary>
        [Test]
        public void SilentRecipesCraftAndRepairThroughExistingTransactions()
        {
            CraftingManager crafting = movement.GetComponent<CraftingManager>();
            foreach (string slot in new[] { "head", "torso", "legs", "boots", "gloves" })
            {
                Assert.That(Pack.TryRestoreState(new ItemRecord[Pack.SlotCount], -1), Is.True); CraftingRecipeSO recipe = null, repair = null; int repairs = 0;
                for (int i = 0; i < crafting.RecipeCount; i++)
                { CraftingRecipeSO r = crafting.GetRecipe(i); if (r.Result != null && r.Result.ItemId == "silent_" + slot && !r.IsRepair) recipe = r; if (r.IsRepair && r.ArmorRepairTarget != null && r.ArmorRepairTarget.ItemId == "silent_" + slot) { repairs++; repair = r; } }
                Assert.That(recipe, Is.Not.Null); Assert.That(repairs, Is.EqualTo(2));
                for (int i = 0; i < recipe.IngredientCount; i++) { Ingredient ingredient = recipe.GetIngredient(i); Assert.That(Pack.TryAdd(ingredient.item, ingredient.amount), Is.True); }
                Assert.That(Pack.TryCraft(recipe), Is.True); ArmorItemSO armor = (ArmorItemSO)recipe.Result; Assert.That(armor.IntactMesh, Is.Not.Null); Assert.That(armor.WornMesh, Is.Not.Null);
                EquipmentComponent gear = movement.GetComponent<EquipmentComponent>(); Assert.That(gear.TryEquip(Pack.Find(armor)), Is.True); gear.Wear(armor.Slot, 10000f);
                for (int i = 0; i < repair.IngredientCount; i++) { Ingredient ingredient = repair.GetIngredient(i); Assert.That(Pack.TryAdd(ingredient.item, ingredient.amount), Is.True); }
                Assert.That(Pack.TryCraft(repair), Is.True); Assert.That(gear.GetPiece(armor.Slot).CurrentDurability, Is.GreaterThan(0f));
            }
        }
        /// <summary>The final streamed floor contains an actual navigable hole while earlier final-platform assets remain intact.</summary>
        [UnityTest]
        public IEnumerator FinalSegmentStreamsAnOpenShaft()
        {
            FinalDescentEndingTrigger trigger = Object.FindAnyObjectByType<FinalDescentEndingTrigger>(); Assert.That(trigger.TeleportToGuardian(), Is.True); yield return Ready();
            Physics.SyncTransforms(); int mask = 1 << Constants.GroundLayer;
            Assert.That(Physics.Raycast(new Vector3(0f, -2998f, 0f), Vector3.down, 3f, mask), Is.False);
            Assert.That(Physics.Raycast(new Vector3(6f, -2998f, 0f), Vector3.down, 3f, mask), Is.True);
            Assert.That(Object.FindAnyObjectByType<FinalBossController>().IsAlive, Is.True);
        }
        /// <summary>Victory refuses the exact depth boundary, off-shaft positions and paused play.</summary>
        [UnityTest]
        public IEnumerator EndingRejectsInvalidDescentConditions()
        {
            FinalDescentEndingTrigger ending = Object.FindAnyObjectByType<FinalDescentEndingTrigger>();
            Teleport(new Vector3(0f, -3000f, 0f)); yield return Ready(); Assert.That(ending.TryBegin(), Is.False);
            Teleport(new Vector3(5f, -3001f, 0f)); yield return null; Assert.That(ending.TryBegin(), Is.False);
            flow.Pause(); Teleport(new Vector3(0f, -3001f, 0f)); Assert.That(ending.TryBegin(), Is.False); Assert.That(ending.Completed, Is.False);
        }
        /// <summary>Evading a living Guardian starts a camera shot, then credits, and safely returns the intact expedition to Hub.</summary>
        [UnityTest]
        public IEnumerator EvadeGuardianFinishCinematicAndReturnToHub()
        {
            FinalDescentEndingTrigger ending = Object.FindAnyObjectByType<FinalDescentEndingTrigger>(); Assert.That(ending.TeleportToGuardian(), Is.True); yield return Ready(); yield return null;
            Assert.That(GameObject.Find("AbyssHeart").GetComponent<Renderer>().sharedMaterial.IsKeywordEnabled("_EMISSION"), Is.True);
            Directory.CreateDirectory("Batch6Review"); Batch3ReviewRenderer.Capture("Batch6Review/guardian_arena.png");
            string inventory = JsonUtility.ToJson(new PackSnapshot { records = Pack.CaptureState() }); int points = movement.GetComponent<EconomyComponent>().ResonancePoints;
            Teleport(new Vector3(0f, -2999.9f, 0f)); movement.enabled = true;
            float deadline = Time.realtimeSinceStartup + 3f; while (!ending.Completed && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(ending.Completed, Is.True); Assert.That(ending.TryBegin(), Is.False); Assert.That(Object.FindAnyObjectByType<FinalBossController>().IsAlive, Is.True);
            Assert.That(flow.State, Is.EqualTo(GameState.Ending)); Assert.That(Time.timeScale, Is.Zero); Assert.That(ending.IsRunning, Is.True);
            UIManager manager = Object.FindAnyObjectByType<UIManager>(); Assert.That(manager.ScreenCount, Is.Zero); Assert.That(movement.transform.parent.Find("HUD").GetComponent<CanvasGroup>().alpha, Is.Zero);
            yield return new WaitForSecondsRealtime(0.2f); Batch3ReviewRenderer.Capture("Batch6Review/final_cinematic.png");
            yield return new WaitForSecondsRealtime(Balance.EndingSeconds + 0.1f);
            Assert.That(ending.IsRunning, Is.False); Assert.That(manager.ScreenCount, Is.EqualTo(1));
            GameFlowScreen screen = Object.FindAnyObjectByType<GameFlowScreen>(); Assert.That(screen.IsOpen, Is.True);
            Batch3ReviewRenderer.Capture("Batch6Review/victory_credits.png");
            Assert.That(JsonUtility.ToJson(new PackSnapshot { records = Pack.CaptureState() }), Is.EqualTo(inventory)); Assert.That(movement.GetComponent<EconomyComponent>().ResonancePoints, Is.EqualTo(points));
            screen.transform.Find("Continue").GetComponent<Button>().onClick.Invoke(); Assert.That(flow.State, Is.EqualTo(GameState.Menu)); Assert.That(movement.transform.position.y, Is.GreaterThan(-50f));
            Assert.That(ending.Completed, Is.False); flow.BeginPlaying(); yield return Ready(); Assert.That(Time.timeScale, Is.EqualTo(1f)); Assert.That(manager.ScreenCount, Is.Zero);
        }
        [Serializable] private sealed class PackSnapshot { public ItemRecord[] records; }
    }
}
