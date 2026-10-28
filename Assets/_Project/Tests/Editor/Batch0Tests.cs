using System.Collections;
using Abyss.Core;
using Abyss.EditorTools;
using Abyss.Player;
using Abyss.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Abyss.Tests
{
    /// <summary>Batch 0 contract and integrated UI lifecycle coverage.</summary>
    public sealed class Batch0Tests
    {
        [Test]
        public void BalanceDefaultsMatchGdd()
        {
            GameBalanceSO balance = ScriptableObject.CreateInstance<GameBalanceSO>();
            try
            {
                Assert.That(balance.MaxStamina, Is.EqualTo(100f));
                Assert.That(balance.StaminaRegen, Is.EqualTo(15f));
                Assert.That(balance.RegenDelay, Is.EqualTo(1.5f));
                Assert.That(balance.IdleClimbDrain, Is.EqualTo(1f));
                Assert.That(balance.MovingClimbDrain, Is.EqualTo(4f));
                Assert.That(balance.WallJumpCost, Is.EqualTo(12f));
                Assert.That(balance.HungerPerMinute, Is.EqualTo(1f));
                Assert.That(balance.ThirstPerMinute, Is.EqualTo(1.4f));
                Assert.That(balance.SafeFallHeight, Is.EqualTo(6f));
                Assert.That(balance.LethalFallHeight, Is.EqualTo(30f));
                Assert.That(balance.BasicPickaxeDurability, Is.EqualTo(60));
                Assert.That(balance.TierOneArmorDurability, Is.EqualTo(150));
                Assert.That(balance.TryGetLayerSpawn(6, out Vector3 destination), Is.True);
                Assert.That(destination.y, Is.EqualTo(-2400f));
                Assert.That(balance.TryGetLayerSpawn(-1, out _), Is.False);
                Assert.That(balance.TryGetLayerSpawn(7, out _), Is.False);
            }
            finally { Object.DestroyImmediate(balance); }
        }
        [Test]
        public void RegistryDoesNotRemoveReplacementService()
        {
            GameServices services = new GameServices();
            object oldService = new object(); object replacement = new object();
            services.Register(oldService); services.Register(replacement); services.Unregister(oldService);
            Assert.That(services.TryGet(out object resolved), Is.True);
            Assert.That(resolved, Is.SameAs(replacement));
            services.Unregister(replacement);
            Assert.That(services.TryGet(out resolved), Is.False);
        }
        [Test]
        public void GeneratedProjectPassesValidation() => Assert.That(ProjectValidator.Validate(), Is.Zero);
        [UnityTest]
        public IEnumerator FoundationRunsStackModifiersConsoleAndUnscaledBars()
        {
            yield return new EnterPlayMode();
            GameObject root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Constants.UiPrefabFolder + "/AbyssFoundation.prefab"));
            yield return null;
            GameBootstrap bootstrap = root.GetComponent<GameBootstrap>();
            UIManager manager = root.GetComponent<UIManager>();
            UIScreen screen = root.GetComponentInChildren<UIScreen>(true);
            InputActionAsset actions = new SerializedObject(manager).FindProperty("actions").objectReferenceValue as InputActionAsset;
            Assert.That(GameBootstrap.Instance, Is.SameAs(bootstrap));
            Assert.That(screen.IsOpen, Is.False);
            Assert.That(actions.FindActionMap("Gameplay").enabled, Is.True);
            manager.Push(screen); manager.Push(screen);
            Assert.That(manager.ScreenCount, Is.EqualTo(1));
            Assert.That(screen.IsOpen, Is.True);
            Assert.That(actions.FindActionMap("Gameplay").enabled, Is.False);
            Assert.That(Cursor.lockState, Is.EqualTo(CursorLockMode.None));
            manager.Pop(); Assert.That(manager.ScreenCount, Is.Zero);
            Assert.That(actions.FindActionMap("Gameplay").enabled, Is.True);
            PlayerStatsModifier modifiers = root.GetComponentInChildren<PlayerStatsModifier>();
            Assert.That(bootstrap.Events, Is.Not.Null, "Session events must be initialized.");
            Assert.That(modifiers, Is.Not.Null, "The foundation must retain its debug player target.");
            ChangeCounter notifications = new ChangeCounter();
            bootstrap.Events.StatsChanged += notifications.OnChanged;
            modifiers.SetSkills(new PlayerStatsModifier.Contribution { staminaBonus = 0.2f, drainReduction = 0.2f, warmth = 5f });
            modifiers.SetEquipment(new PlayerStatsModifier.Contribution { warmth = 100f, drainReduction = 0.1f });
            Assert.That(modifiers.MaxStaminaMultiplier, Is.EqualTo(1.2f).Within(0.0001f));
            Assert.That(modifiers.DrainMultiplier, Is.EqualTo(0.7f).Within(0.0001f));
            Assert.That(modifiers.Warmth, Is.EqualTo(105f)); Assert.That(notifications.Count, Is.EqualTo(2));
            DebugCheatConsole console = root.GetComponent<DebugCheatConsole>();
            Assert.That(bootstrap.Balance.TryGetLayerSpawn(3, out Vector3 destination), Is.True);
            console.Submit("teleport 3"); Assert.That(modifiers.transform.position, Is.EqualTo(destination));
            console.Submit("god"); Assert.That(bootstrap.Services.TryGet(out DebugCheatState state), Is.True); Assert.That(state.GodMode, Is.True);
            FakeCheatTarget fake = new FakeCheatTarget(); bootstrap.Services.Register<IDebugCheatTarget>(fake);
            console.Submit("give quartz 3"); Assert.That(fake.ItemAmount, Is.EqualTo(3));
            console.Submit("set health 42"); Assert.That(fake.StatValue, Is.EqualTo(42f));
            Assert.That(bootstrap.Services.TryGet(out LocalizationService localization), Is.True);
            localization.SetEnglish(true); Assert.That(Loc.Get("ui.close"), Is.EqualTo("Close"));
            localization.SetEnglish(false); Assert.That(Loc.Get("ui.close"), Is.EqualTo("Cerrar"));
            StatBar bar = root.GetComponentInChildren<StatBar>();
            Image fill = new SerializedObject(bar).FindProperty("fill").objectReferenceValue as Image;
            Time.timeScale = 0f; bootstrap.Events.RaiseStatChanged("stamina", 0.1f);
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.That(fill.fillAmount, Is.LessThan(0.3f));
            manager.Push(screen); manager.CloseAll(); Assert.That(manager.ScreenCount, Is.Zero);
            Time.timeScale = 1f; Object.Destroy(root);
            yield return null;
            Assert.That(GameBootstrap.Instance, Is.Null);
            yield return new ExitPlayMode();
        }
        private sealed class ChangeCounter
        {
            public int Count { get; private set; }
            public void OnChanged() => Count++;
        }
        private sealed class FakeCheatTarget : IDebugCheatTarget
        {
            public int ItemAmount { get; private set; }
            public float StatValue { get; private set; }
            public bool GiveItem(string itemId, int amount) { ItemAmount = amount; return true; }
            public bool SetStat(string statId, float value) { StatValue = value; return true; }
        }
    }
}



