using System.Collections;
using System.IO;
using Abyss.Core;
using Abyss.EditorTools;
using Abyss.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;
namespace Abyss.Tests
{
    public sealed partial class Batch5SkillTests
    {
        private Keyboard skillKeyboard;
        private Mouse skillMouse;
        private bool overriddenInput;
        private InputSettings.UpdateMode oldInputMode;
        private InputSettings.BackgroundBehavior oldBackground;
        private InputSettings.EditorInputBehaviorInPlayMode oldEditorInput;
        private void SetupSkillInput()
        {
            overriddenInput = true; oldInputMode = InputSystem.settings.updateMode; oldBackground = InputSystem.settings.backgroundBehavior; oldEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            skillKeyboard = InputSystem.AddDevice<Keyboard>(); skillMouse = InputSystem.AddDevice<Mouse>(); InputSystem.EnableDevice(skillKeyboard); InputSystem.EnableDevice(skillMouse);
        }
        private void RestoreSkillInput()
        {
            if (skillKeyboard != null) InputSystem.RemoveDevice(skillKeyboard); if (skillMouse != null) InputSystem.RemoveDevice(skillMouse);
            skillKeyboard = null; skillMouse = null;
            if (!overriddenInput) return;
            InputSystem.settings.updateMode = oldInputMode; InputSystem.settings.backgroundBehavior = oldBackground; InputSystem.settings.editorInputBehaviorInPlayMode = oldEditorInput; overriddenInput = false;
        }
        private IEnumerator SkillPress(Key key)
        {
            InputSystem.QueueStateEvent(skillKeyboard, new KeyboardState(key)); InputSystem.Update(); yield return null;
            InputSystem.QueueStateEvent(skillKeyboard, new KeyboardState()); InputSystem.Update(); yield return null;
        }
        private IEnumerator SkillClick(Transform target)
        {
            Canvas.ForceUpdateCanvases(); RectTransform rect = (RectTransform)target;
            Vector2 point = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
            InputSystem.QueueStateEvent(skillMouse, new MouseState { position = point }); InputSystem.Update(); yield return null;
            InputSystem.QueueStateEvent(skillMouse, new MouseState { position = point }.WithButton(MouseButton.Left)); InputSystem.Update(); yield return null;
            InputSystem.QueueStateEvent(skillMouse, new MouseState { position = point }); InputSystem.Update(); yield return null;
        }
        private IEnumerator SkillHold(Transform target)
        {
            Canvas.ForceUpdateCanvases(); RectTransform rect = (RectTransform)target;
            Vector2 point = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
            InputSystem.QueueStateEvent(skillMouse, new MouseState { position = point }); InputSystem.Update(); yield return null;
            InputSystem.QueueStateEvent(skillMouse, new MouseState { position = point }.WithButton(MouseButton.Left)); InputSystem.Update(); yield return null;
            float until = Time.unscaledTime + GameBootstrap.Instance.Balance.SkillHoldSeconds + 0.25f;
            while (Time.unscaledTime < until) yield return null;
            InputSystem.QueueStateEvent(skillMouse, new MouseState { position = point }); InputSystem.Update(); yield return null;
        }
        /// <summary>Real E opens the shrine, pointer inspection and a tap never spend, holding a tile spends once and Escape returns gameplay.</summary>
        [UnityTest]
        public IEnumerator ShrineGraphUsesRealInputAndExplicitLearning()
        {
            SetupSkillInput(); Fund(20); yield return SkillPress(Key.E);
            SkillTreeUI screen = Object.FindAnyObjectByType<SkillTreeUI>(); Assert.That(screen.IsOpen, Is.True);
            Assert.That(screen.GetComponentsInChildren<SkillNodeView>().Length, Is.EqualTo(15));
            int before = economy.ResonancePoints;
            yield return SkillClick(screen.transform.Find("Node_5")); Assert.That(screen.SelectedIndex, Is.EqualTo(5)); Assert.That(economy.ResonancePoints, Is.EqualTo(before));
            yield return SkillClick(screen.transform.Find("Learn")); Assert.That(skills.IsUnlocked(5), Is.False); Assert.That(economy.ResonancePoints, Is.EqualTo(before)); // a tap never spends
            yield return SkillHold(screen.transform.Find("Node_5")); Assert.That(skills.IsUnlocked(5), Is.True); Assert.That(economy.ResonancePoints, Is.EqualTo(before - 1)); // holding the tile learns it
            Assert.That(screen.transform.Find("Learn").GetComponent<Button>().interactable, Is.False);
            EventSystem.current.SetSelectedGameObject(screen.transform.Find("Node_6").gameObject); yield return null; Assert.That(screen.SelectedIndex, Is.EqualTo(6));
            Assert.That(screen.transform.Find("Node_6").GetComponent<Button>().navigation.mode, Is.EqualTo(Navigation.Mode.Explicit));
            GameBootstrap.Instance.Services.TryGet(out LocalizationService localization); bool english = localization.English; localization.SetEnglish(true); yield return null;
            Assert.That(screen.transform.Find("SkillDetail").GetComponent<TMPro.TMP_Text>().text, Does.Contain("Smith Hands"));
            Batch3ReviewRenderer.Capture(Path.GetFullPath(Path.Combine(Application.dataPath, "../Batch5Review/skill_tree.png")));
            Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            foreach (Canvas canvas in canvases) if (canvas.renderMode != RenderMode.WorldSpace) Assert.That(canvas.renderMode, Is.EqualTo(RenderMode.ScreenSpaceOverlay));
            localization.SetEnglish(english); yield return SkillPress(Key.Escape); Assert.That(screen.IsOpen, Is.False);
            GameBootstrap.Instance.Services.TryGet(out UIManager ui); Assert.That(ui.ScreenCount, Is.Zero); Assert.That(Object.FindAnyObjectByType<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().actionsAsset.FindActionMap("Gameplay").enabled, Is.True);
        }
        /// <summary>A moved-away player cannot learn through an already open graph.</summary>
        [UnityTest]
        public IEnumerator OpenGraphDisablesLearnWhenShrineBecomesUnreachable()
        {
            Fund(20); Assert.That(skills.RequestOpen(), Is.True); yield return null;
            SkillTreeUI screen = Object.FindAnyObjectByType<SkillTreeUI>(); Assert.That(screen.transform.Find("Learn").GetComponent<Button>().interactable, Is.True);
            skills.transform.position += Vector3.right * 20f; yield return null; yield return null;
            Assert.That(screen.transform.Find("Learn").GetComponent<Button>().interactable, Is.False); Assert.That(skills.TryUnlock(0), Is.False);
        }
        /// <summary>Real physical hits show a camera-relative bearing; god mode, reduced effects and menus suppress feedback.</summary>
        [UnityTest]
        public IEnumerator ActualDamageDrivesDirectionalFeedbackAndRespectsReduction()
        {
            DamageFeedbackUI feedback = Object.FindAnyObjectByType<DamageFeedbackUI>(); Camera camera = Camera.main;
            Assert.That(vitals.ApplyPhysicalDamage(10f, inventory.transform.position + camera.transform.right * 5f), Is.GreaterThan(0f)); yield return null;
            Assert.That(feedback.FlashIntensity, Is.GreaterThan(0f)); Assert.That(feedback.DirectionIntensity, Is.GreaterThan(0f));
            RectTransform bearing = feedback.transform.parent.Find("IncomingHitDirection") as RectTransform;
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(bearing.localEulerAngles.z, -90f)), Is.LessThan(5f));
            EnvironmentFeedback effects = Object.FindAnyObjectByType<EnvironmentFeedback>(); effects.ToggleReducedEffects(); yield return null;
            Assert.That(feedback.FlashIntensity, Is.Zero); Assert.That(feedback.DirectionIntensity, Is.Zero);
            effects.ToggleReducedEffects(); GameBootstrap.Instance.Services.TryGet(out DebugCheatState cheats); cheats.GodMode = true;
            Assert.That(vitals.ApplyPhysicalDamage(10f, inventory.transform.position + Vector3.forward), Is.Zero); yield return null; Assert.That(feedback.FlashIntensity, Is.Zero); cheats.GodMode = false;
            Assert.That(skills.RequestOpen(), Is.True); vitals.ApplyPhysicalDamage(10f, inventory.transform.position + Vector3.forward); yield return null;
            Assert.That(feedback.FlashIntensity, Is.Zero); Assert.That(feedback.DirectionIntensity, Is.Zero);
        }
    }
}
