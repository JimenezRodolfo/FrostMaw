using System;
using System.Collections;
using Abyss.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
namespace Abyss.Tests
{
    public sealed partial class Batch6HeartbeatTests
    {
        private Keyboard endgameKeyboard;
        private bool changedInput;
        private InputSettings.UpdateMode oldMode;
        private InputSettings.BackgroundBehavior oldBackground;
        private InputSettings.EditorInputBehaviorInPlayMode oldEditor;
        private void SetUpEndgameInput()
        {
            changedInput = true; oldMode = InputSystem.settings.updateMode; oldBackground = InputSystem.settings.backgroundBehavior; oldEditor = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually; InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            endgameKeyboard = InputSystem.AddDevice<Keyboard>(); InputSystem.EnableDevice(endgameKeyboard);
        }
        private void RestoreEndgameInput()
        {
            if (endgameKeyboard != null) InputSystem.RemoveDevice(endgameKeyboard); endgameKeyboard = null;
            if (!changedInput) return;
            InputSystem.settings.updateMode = oldMode; InputSystem.settings.backgroundBehavior = oldBackground; InputSystem.settings.editorInputBehaviorInPlayMode = oldEditor; changedInput = false;
        }
        private void Keys(params Key[] keys) { InputSystem.QueueStateEvent(endgameKeyboard, new KeyboardState(keys)); InputSystem.Update(); }
        /// <summary>Real Ctrl reduces every source and real displacement emits footsteps while idle contact remains silent.</summary>
        [UnityTest]
        public IEnumerator CrouchAndFootstepsUseActualInputAndMovement()
        {
            SetUpEndgameInput(); movement.enabled = true; Keys();
            for (int i = 0; i < 12; i++) yield return null;
            Assert.That(movement.IsGrounded, Is.True); int count = 0; float radius = 0f;
            Action<Vector3, float> handler = (p, r) => { count++; radius = r; }; emitter.OnVibrationEmitted += handler;
            try
            {
                for (int i = 0; i < 30; i++) yield return null; Assert.That(count, Is.Zero);
                float normal = emitter.CalculateIntensity(20f, false); Keys(Key.LeftCtrl, Key.W);
                for (int i = 0; i < 30; i++) yield return null;
                Assert.That(movement.IsCrouched, Is.True); Assert.That(count, Is.GreaterThan(0)); Assert.That(radius, Is.GreaterThan(0f));
                Assert.That(emitter.CalculateIntensity(20f, false), Is.EqualTo(normal * Balance.CrouchVibration).Within(0.001f));
                Keys(); yield return null;
            }
            finally { emitter.OnVibrationEmitted -= handler; }
        }
        /// <summary>Accepted ground jumps publish once; repeated airborne presses and crouched attempts do not.</summary>
        [UnityTest]
        public IEnumerator RealJumpPublishesOnlyAfterTraversalAcceptsIt()
        {
            SetUpEndgameInput(); movement.enabled = true; Keys(); for (int i = 0; i < 12; i++) yield return null;
            int jumps = 0; Action<VibrationAction, Vector3> handler = (action, p) => { if (action == VibrationAction.Jump) jumps++; };
            GameBootstrap.Instance.Events.VibrationActionPerformed += handler;
            try
            {
                Keys(Key.LeftCtrl); yield return null; Keys(Key.LeftCtrl, Key.Space); yield return null; Assert.That(jumps, Is.Zero);
                Keys(); yield return null; Keys(Key.Space); yield return null; Assert.That(jumps, Is.EqualTo(1));
                Keys(); yield return null; Keys(Key.Space); yield return null; Assert.That(jumps, Is.EqualTo(1));
                Assert.That(movement.Mode, Is.EqualTo(TraversalMode.Airborne)); Keys();
            }
            finally { GameBootstrap.Instance.Events.VibrationActionPerformed -= handler; }
        }
    }
}
