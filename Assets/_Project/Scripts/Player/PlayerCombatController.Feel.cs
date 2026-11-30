using Abyss.Core;
using UnityEngine;
namespace Abyss.Player
{
    /// <summary>BotW-style crossbow handling (hold to aim, release to fire, crank reload), melee combo steps with lunges,
    /// and impact events delayed to the animation contact frame. Damage itself stays immediate and authoritative.</summary>
    public sealed partial class PlayerCombatController : IAimReadout
    {
        private const int FinisherStep = 2, ComboLength = 3;
        private const float BoltLength = 0.45f, BoltBuried = 0.06f; // stuck-bolt visual geometry (m)
        private struct PendingImpact { public float at; public CombatImpact impact; }
        private readonly PendingImpact[] pending = new PendingImpact[8];
        private int pendingCount, comboStep = -1;
        private bool aiming, loaded = true;
        private float aimStart, reloadEnd, comboExpire;

        /// <summary>Whether a ranged weapon is selected.</summary>
        public bool RangedEquipped => loadout != null && loadout.Weapon.Ranged;
        /// <summary>Whether the aim button is held with the crossbow.</summary>
        public bool IsAiming => aiming;
        /// <summary>Aim steadiness from 0 (just raised) to 1 (fully focused).</summary>
        public float Focus => aiming && balance != null ? Mathf.Clamp01((Time.time - aimStart) / Mathf.Max(0.01f, balance.CrossbowFocusSeconds)) : 0f;
        /// <summary>Current shot spread (deg): wide from the hip, tight once focused.</summary>
        public float SpreadDegrees { get { float f = Focus; return Mathf.Lerp(balance.CrossbowHipSpread, balance.CrossbowAimedSpread, f * f * (3f - 2f * f)); } }
        /// <summary>Whether a bolt is seated.</summary>
        public bool Loaded => loaded;
        /// <summary>Reload progress 0-1.</summary>
        public float ReloadProgress => loaded ? 1f : 1f - Mathf.Clamp01((reloadEnd - Time.time) / Mathf.Max(0.01f, balance.CrossbowReloadSeconds));

        private bool CanAim => enabled && !menus && !movement.IsDodging && !movement.IsExhausted && Time.timeScale > 0f && vitals != null && vitals.Health > 0f && loadout.Weapon.Usable && loadout.Weapon.Ranged
            && (movement.Mode == TraversalMode.Grounded || movement.Mode == TraversalMode.Airborne) && (world == null || world.IsReady);

        private void HandleAttackInput()
        {
            if (!loadout.Weapon.Ranged)
            {
                CancelAim();
                if (attack.WasPressedThisFrame()) TryAttack(AimDirection());
                return;
            }
            if (attack.WasPressedThisFrame() && !aiming && CanAim) BeginAim();
            if (!aiming) return;
            if (!CanAim) { CancelAim(); return; }
            if (attack.WasReleasedThisFrame() || !attack.IsPressed()) ReleaseShot();
        }

        private void BeginAim()
        {
            aiming = true; aimStart = Time.time;
            movement.SetAimStance(true); events.RaiseAimChanged(true);
        }

        /// <summary>Lowers the crossbow without firing (menus, weapon swap, death, climbing).</summary>
        public void CancelAim()
        {
            if (!aiming) return;
            aiming = false;
            if (movement != null) movement.SetAimStance(false);
            events?.RaiseAimChanged(false);
        }

        private void ReleaseShot()
        {
            float spread = SpreadDegrees;
            if (loaded) TryAttack(Scatter(AimDirection(), spread)); // an empty crossbow just lowers
            CancelAim();
        }

        private void OnBoltReleased()
        {
            loaded = false; reloadEnd = Time.time + balance.CrossbowReloadSeconds;
            events.RaiseCrossbowFired(); events.RaiseCrossbowReloadChanged(true);
        }

        private void TickFeel()
        {
            if (!loaded && Time.time >= reloadEnd) { loaded = true; events.RaiseCrossbowReloadChanged(false); }
            float now = Time.time;
            for (int i = pendingCount - 1; i >= 0; i--)
            {
                if (now < pending[i].at) continue;
                CombatImpact impact = pending[i].impact;
                pending[i] = pending[--pendingCount];
                events.RaiseCombatImpacted(impact);
            }
        }

        private int NextComboStep()
        {
            comboStep = comboStep >= 0 && Time.time <= comboExpire ? (comboStep + 1) % ComboLength : 0;
            comboExpire = Time.time + balance.AttackCooldown + balance.ComboWindow;
            return comboStep;
        }

        private void Lunge(int step)
        {
            if (movement.Mode != TraversalMode.Grounded) return;
            movement.AddImpulse(transform.forward * (step == FinisherStep ? balance.FinisherLungeSpeed : balance.LungeSpeed));
        }

        private void QueueImpact(CombatImpact impact)
        {
            if (balance.MeleeImpactDelay <= 0f || pendingCount >= pending.Length) { events.RaiseCombatImpacted(impact); return; }
            pending[pendingCount++] = new PendingImpact { at = Time.time + balance.MeleeImpactDelay, impact = impact };
        }

        private static Vector3 Scatter(Vector3 direction, float degrees)
        {
            if (degrees <= 0f) return direction;
            Vector2 offset = Random.insideUnitCircle * Mathf.Tan(degrees * Mathf.Deg2Rad);
            Vector3 right = Vector3.Cross(Vector3.up, direction);
            if (right.sqrMagnitude < 1e-6f) right = Vector3.right;
            right.Normalize();
            Vector3 up = Vector3.Cross(direction, right);
            return (direction + right * offset.x + up * offset.y).normalized;
        }
    }
}
