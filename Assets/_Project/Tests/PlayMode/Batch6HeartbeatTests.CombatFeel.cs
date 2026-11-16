using System.Collections;
using System.Collections.Generic;
using Abyss.Core;
using Abyss.Player;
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
    public sealed partial class Batch6HeartbeatTests
    {
        private Mouse feelMouse;

        private CombatTrainingDummy FaceDummy(float distance)
        {
            CombatTrainingDummy dummy = Object.FindAnyObjectByType<CombatTrainingDummy>();
            Teleport(dummy.transform.position + Vector3.back * distance);
            movement.transform.rotation = Quaternion.identity; Physics.SyncTransforms();
            return dummy;
        }

        private IEnumerator Frames(int count) { for (int i = 0; i < count; i++) { InputSystem.Update(); yield return null; } }

        private IEnumerator WaitForTimeScale()
        {
            float end = Time.realtimeSinceStartup + 3f;
            while (Time.timeScale != 1f && Time.realtimeSinceStartup < end) yield return null;
            Assert.That(Time.timeScale, Is.EqualTo(1f), "hit-stop must hand time back");
        }

        /// <summary>Real right-button hold raises the sight, spread tightens to the focused value, release fires one bolt with
        /// a hit marker, damage number and particles, and the crossbow cannot fire again until the reload seats a bolt.</summary>
        [UnityTest]
        public IEnumerator CrossbowHoldFocusReleaseAndReload()
        {
            SetUpEndgameInput(); feelMouse = InputSystem.AddDevice<Mouse>(); InputSystem.EnableDevice(feelMouse);
            try
            {
                CombatTrainingDummy dummy = FaceDummy(4f); yield return Frames(2);
                Camera camera = Camera.main; Object.FindAnyObjectByType<CameraRig>().enabled = false; camera.GetComponent<Unity.Cinemachine.CinemachineBrain>().enabled = false;
                camera.transform.position = movement.transform.position + Vector3.back * 3f + Vector3.up * 1.6f; camera.transform.LookAt(dummy.HitPosition);
                Assert.That(Pack.SelectWeapon(Pack.Find(Pack.ResolveItem("bow"))), Is.True);
                PlayerCombatController combat = movement.GetComponent<PlayerCombatController>(); IAimReadout aim = combat;
                GameBalanceSO balance = GameBootstrap.Instance.Balance;
                CrossbowReticle reticle = Object.FindAnyObjectByType<CrossbowReticle>(); DamagePopups popups = Object.FindAnyObjectByType<DamagePopups>();
                CombatImpactEffects effects = Object.FindAnyObjectByType<CombatImpactEffects>();
                List<CombatImpact> impacts = new List<CombatImpact>(); int fired = 0, reloadDone = 0;
                System.Action<CombatImpact> onImpact = impacts.Add; System.Action onFire = () => fired++; System.Action<bool> onReload = r => { if (!r) reloadDone++; };
                GameEvents events = GameBootstrap.Instance.Events; events.CombatImpacted += onImpact; events.CrossbowFired += onFire; events.CrossbowReloadChanged += onReload;
                try
                {
                    InputSystem.QueueStateEvent(feelMouse, new MouseState().WithButton(MouseButton.Right)); InputSystem.Update(); yield return null;
                    Assert.That(aim.IsAiming, Is.True); Assert.That(aim.SpreadDegrees, Is.GreaterThan(balance.CrossbowAimedSpread + 1f));
                    yield return Frames(Mathf.CeilToInt((balance.CrossbowFocusSeconds + 0.15f) * 60f));
                    Assert.That(aim.Focus, Is.EqualTo(1f)); Assert.That(aim.SpreadDegrees, Is.EqualTo(balance.CrossbowAimedSpread).Within(0.001f));
                    float fade = Time.realtimeSinceStartup + 2f; // the sight animates on unscaled (real) time
                    while (reticle.SightAlpha <= 0.9f && Time.realtimeSinceStartup < fade) { InputSystem.Update(); yield return null; }
                    Assert.That(reticle.SightAlpha, Is.GreaterThan(0.9f)); Assert.That(movement.IsAiming, Is.True);
                    InputSystem.QueueStateEvent(feelMouse, new MouseState()); InputSystem.Update(); yield return null;
                    Assert.That(fired, Is.EqualTo(1)); Assert.That(aim.Loaded, Is.False); Assert.That(aim.IsAiming, Is.False); Assert.That(movement.IsAiming, Is.False);
                    Assert.That(combat.TryAttack(Vector3.forward), Is.False, "no second bolt before the reload");
                    float end = Time.realtimeSinceStartup + 5f;
                    while (impacts.Count == 0 && Time.realtimeSinceStartup < end) { InputSystem.Update(); yield return null; }
                    Assert.That(impacts.Count, Is.GreaterThan(0)); Assert.That(impacts[0].Ranged, Is.True); Assert.That(impacts[0].Surface, Is.EqualTo(ImpactSurface.Target));
                    Assert.That(dummy.Health, Is.LessThan(150f));
                    yield return null;
                    Assert.That(popups.ActiveCount, Is.GreaterThan(0)); Assert.That(effects.LiveParticles, Is.GreaterThan(0)); Assert.That(reticle.HitMarkerAlpha, Is.GreaterThan(0f));
                    yield return WaitForTimeScale();
                    yield return Frames(Mathf.CeilToInt((balance.CrossbowReloadSeconds + 0.2f) * 60f));
                    Assert.That(aim.Loaded, Is.True); Assert.That(reloadDone, Is.EqualTo(1)); Assert.That(aim.ReloadProgress, Is.EqualTo(1f));
                }
                finally { events.CombatImpacted -= onImpact; events.CrossbowFired -= onFire; events.CrossbowReloadChanged -= onReload; }
            }
            finally { if (feelMouse != null) InputSystem.RemoveDevice(feelMouse); feelMouse = null; }
        }

        /// <summary>Melee chains a 3-step combo, damage is immediate while the impact effects wait for the contact frame,
        /// trails emit during the swing, the finisher is flagged heavy and hit-stop always restores the time scale.</summary>
        [UnityTest]
        public IEnumerator MeleeComboDelaysImpactToContactFrame()
        {
            CombatTrainingDummy dummy = FaceDummy(1.8f); yield return null;
            Assert.That(Pack.SelectWeapon(Pack.Find(Pack.ResolveItem("spear"))), Is.True);
            PlayerCombatController combat = movement.GetComponent<PlayerCombatController>(); WeaponTrails trails = movement.GetComponent<WeaponTrails>();
            GameBalanceSO balance = GameBootstrap.Instance.Balance; GameEvents events = GameBootstrap.Instance.Events;
            List<int> steps = new List<int>(); List<CombatImpact> impacts = new List<CombatImpact>();
            System.Action<int> onSwing = steps.Add; System.Action<CombatImpact> onImpact = impacts.Add;
            events.MeleeSwing += onSwing; events.CombatImpacted += onImpact;
            try
            {
                for (int hit = 0; hit < 3; hit++)
                {
                    float before = dummy.Health; int impactsBefore = impacts.Count;
                    Assert.That(combat.TryAttack(Vector3.forward), Is.True);
                    Assert.That(dummy.Health, Is.LessThan(before), "damage stays immediate");
                    Assert.That(impacts.Count, Is.EqualTo(impactsBefore), "effects wait for the contact frame");
                    Assert.That(trails.Emitting, Is.True);
                    float end = Time.realtimeSinceStartup + 3f;
                    while (impacts.Count == impactsBefore && Time.realtimeSinceStartup < end) yield return null;
                    Assert.That(impacts.Count, Is.EqualTo(impactsBefore + 1));
                    yield return WaitForTimeScale();
                    end = Time.realtimeSinceStartup + 3f;
                    while (!combat.CanAttack && Time.realtimeSinceStartup < end) yield return null;
                }
                Assert.That(steps, Is.EqualTo(new List<int> { 0, 1, 2 }));
                Assert.That(impacts[0].Heavy, Is.False); Assert.That(impacts[2].Finisher, Is.True); Assert.That(impacts[2].Heavy, Is.True);
                Assert.That(dummy.GetComponent<TargetHitReaction>().Reaction, Is.GreaterThan(0f));
            }
            finally { events.MeleeSwing -= onSwing; events.CombatImpacted -= onImpact; }
        }
    }
}
