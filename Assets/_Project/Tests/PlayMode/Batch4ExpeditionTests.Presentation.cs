using System.Collections;
using Abyss.Core;
using Abyss.Systems;
using Abyss.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
namespace Abyss.Tests
{
    public sealed partial class Batch4ExpeditionTests
    {
        private void FlowInput()
        {
            previousUpdate = InputSystem.settings.updateMode; previousBackground = InputSystem.settings.backgroundBehavior; previousEditor = InputSystem.settings.editorInputBehaviorInPlayMode;
            inputOverridden = true; InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>(); InputSystem.EnableDevice(keyboard);
        }
        private IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key)); InputSystem.Update(); yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); InputSystem.Update(); yield return null;
        }
        /// <summary>Real menu input protects modal roots, pauses survival and returns to an unchanged live expedition.</summary>
        [UnityTest]
        public IEnumerator MainMenuPauseLanguageAndEffectsUseRealInput()
        {
            FlowInput(); GameStateManager flow = Object.FindAnyObjectByType<GameStateManager>(); GameFlowScreen screen = Object.FindAnyObjectByType<GameFlowScreen>();
            flow.ShowMenu(); yield return null; Assert.That(screen.IsOpen, Is.True); Assert.That(Time.timeScale, Is.Zero);
            yield return Press(Key.I); Assert.That(Object.FindAnyObjectByType<InventoryUI>().IsOpen, Is.False);
            yield return Press(Key.Escape); Assert.That(screen.IsOpen, Is.True); Assert.That(flow.State, Is.EqualTo(GameState.Menu));
            Canvas.ForceUpdateCanvases(); yield return ClickCamp(screen.transform.Find("Continue"));
            Assert.That(flow.State, Is.EqualTo(GameState.Playing)); Assert.That(Time.timeScale, Is.EqualTo(1f));
            yield return Press(Key.Escape); Assert.That(flow.State, Is.EqualTo(GameState.Paused)); Assert.That(Time.timeScale, Is.Zero);
            float hunger = vitals.Hunger; for (int i = 0; i < 30; i++) yield return null; Assert.That(vitals.Hunger, Is.EqualTo(hunger));
            GameBootstrap.Instance.Services.TryGet(out LocalizationService loc); bool english = loc.English;
            yield return ClickCamp(screen.transform.Find("Language")); Assert.That(loc.English, Is.Not.EqualTo(english));
            EnvironmentFeedback effects = Object.FindAnyObjectByType<EnvironmentFeedback>(); bool reduced = effects.ReducedEffects;
            yield return ClickCamp(screen.transform.Find("ReducedEffects")); Assert.That(effects.ReducedEffects, Is.Not.EqualTo(reduced));
            yield return Press(Key.Escape); Assert.That(flow.State, Is.EqualTo(GameState.Playing)); Assert.That(Time.timeScale, Is.EqualTo(1f));
            Assert.That(inventory.SelectedTool, Is.Not.Null); loc.SetEnglish(english);
        }
        /// <summary>Death remains modal until an explicit Hub or last-camp choice, while backpack creation still completes.</summary>
        [UnityTest]
        public IEnumerator DeathScreenWaitsForExplicitRespawnChoice()
        {
            yield return Found(2); FlowInput(); vitals.ApplyDamage(10000f); for (int i = 0; i < 130; i++) yield return null;
            GameFlowScreen screen = Object.FindAnyObjectByType<GameFlowScreen>(); GameStateManager flow = Object.FindAnyObjectByType<GameStateManager>();
            Assert.That(vitals.IsDead, Is.True); Assert.That(flow.State, Is.EqualTo(GameState.Dead)); Assert.That(session.BagCount, Is.EqualTo(1));
            yield return Press(Key.Escape); yield return Press(Key.I); Assert.That(screen.IsOpen, Is.True); Assert.That(ui.ScreenCount, Is.EqualTo(1));
            Canvas.ForceUpdateCanvases(); yield return ClickCamp(screen.transform.Find("Menu"));
            float deadline = Time.realtimeSinceStartup + 15f; while (vitals.IsDead && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(vitals.IsDead, Is.False); yield return Ready(); Assert.That(session.LastCampIndex, Is.Zero); Assert.That(flow.State, Is.EqualTo(GameState.Playing));
            yield return Found(2); vitals.ApplyDamage(10000f); yield return null; yield return null;
            Canvas.ForceUpdateCanvases(); yield return ClickCamp(screen.transform.Find("Continue"));
            deadline = Time.realtimeSinceStartup + 15f; while (vitals.IsDead && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(vitals.IsDead, Is.False); yield return Ready(); Assert.That(session.LastCampIndex, Is.EqualTo(2)); Assert.That(inventory.transform.position, Is.EqualTo(session.GetCamp(2).SpawnPosition));
        }
        /// <summary>Portrait dialogue reveals with unscaled time, skips, changes expression and follows language changes.</summary>
        [UnityTest]
        public IEnumerator PortraitTypewriterSkipExpressionAndLanguage()
        {
            HubEconomyTrader merchant = Trader(TraderKind.Merchant); yield return Approach(merchant); Assert.That(merchant.Open(), Is.True);
            PortraitDialogueController dialogue = Object.FindAnyObjectByType<PortraitDialogueController>();
            Assert.That(dialogue.IsComplete, Is.False); Time.timeScale = 0f; for (int i = 0; i < 5; i++) yield return null;
            dialogue.Advance(); Assert.That(dialogue.IsComplete, Is.True); dialogue.Advance(); Assert.That(dialogue.Expression, Is.EqualTo(1));
            GameBootstrap.Instance.Services.TryGet(out LocalizationService loc); loc.SetEnglish(true);
            Assert.That(dialogue.IsComplete, Is.False); dialogue.Advance(); Assert.That(dialogue.IsComplete, Is.True);
            Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            for (int i = 0; i < canvases.Length; i++) if (canvases[i].renderMode != RenderMode.WorldSpace) Assert.That(canvases[i].renderMode, Is.EqualTo(RenderMode.ScreenSpaceOverlay));
            loc.SetEnglish(false); Time.timeScale = 1f;
        }
        /// <summary>Actual rain and desert climate drive overlays; reduced effects change presentation without removing hazards.</summary>
        [UnityTest]
        public IEnumerator EnvironmentOverlaysFollowRealBiomeAndReduction()
        {
            EnvironmentFeedback effects = Object.FindAnyObjectByType<EnvironmentFeedback>();
            Teleport(new Vector3(0f, -300f, GameBootstrap.Instance.Balance.ShaftRadius - 0.7f)); yield return Ready(); vitals.Simulate(1f);
            Assert.That(effects.WetIntensity, Is.GreaterThan(0f));
            Teleport(new Vector3(0f, -700f, GameBootstrap.Instance.Balance.ShaftRadius - 0.7f)); yield return Ready(); inventory.GetComponent<TemperatureComponent>().Refresh();
            Assert.That(effects.HeatIntensity, Is.GreaterThan(0f)); effects.ToggleReducedEffects();
            Assert.That(effects.WetIntensity, Is.Zero); Assert.That(effects.HeatIntensity, Is.Zero);
            Assert.That(inventory.GetComponent<Abyss.Player.PlayerStatsModifier>().EnvironmentThirstMultiplier, Is.EqualTo(2f));
        }
    }
}

