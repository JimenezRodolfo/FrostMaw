using Abyss.Core;
using UnityEngine;
namespace Abyss.Player
{
    /// <summary>Routes combat events into game feel: hit-stop (unscaled, never fights pause), camera trauma, aim zoom and shot kick.</summary>
    public sealed class CombatFeelDirector : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Feel tunables.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Orbit camera rig receiving shake, kick and aim zoom.")] private CameraRig cameraRig;
        private GameEvents events;
        private float stopRemaining;
        private bool stopping;

        /// <summary>Whether a hit-stop currently owns Time.timeScale.</summary>
        public bool IsHitStopping => stopping;

        /// <summary>Wires the camera rig; called by BatchSceneBuilder.</summary>
        public void Configure(GameBalanceSO tuning, CameraRig rig) { balance = tuning; cameraRig = rig; }

        private void OnEnable()
        {
            events = GameBootstrap.Instance != null ? GameBootstrap.Instance.Events : null;
            if (events == null) return;
            events.CombatImpacted += OnImpact; events.CrossbowFired += OnShot; events.AimChanged += OnAim;
            events.DamageReceived += OnHurt; events.InputModeChanged += OnMenus; events.PlayerDied += EndStop;
            events.DodgeEvaded += OnEvaded; events.ClimbDashed += OnClimbDash; events.PlayerLanded += OnLanded;
            events.TitanSlammed += OnTitanSlam; events.TitanAwakened += OnTitanRoar; events.CushionImpact += OnCushion;
        }

        private void OnDisable()
        {
            if (events != null)
            {
                events.CombatImpacted -= OnImpact; events.CrossbowFired -= OnShot; events.AimChanged -= OnAim;
                events.DamageReceived -= OnHurt; events.InputModeChanged -= OnMenus; events.PlayerDied -= EndStop;
                events.DodgeEvaded -= OnEvaded; events.ClimbDashed -= OnClimbDash; events.PlayerLanded -= OnLanded;
                events.TitanSlammed -= OnTitanSlam; events.TitanAwakened -= OnTitanRoar; events.CushionImpact -= OnCushion;
            }
            EndStop();
        }

        private void OnCushion(Vector3 point, CushionKind kind, float strength)
        { if (cameraRig != null) cameraRig.AddTrauma(Mathf.Lerp(0.08f, kind == CushionKind.SnowDrift ? 0.34f : 0.24f, strength)); }

        private void OnImpact(CombatImpact impact)
        {
            if (impact.Surface != ImpactSurface.Target) { if (cameraRig != null) cameraRig.AddTrauma(balance.ShakeShot * 0.5f); return; }
            if (cameraRig != null) cameraRig.AddTrauma(impact.Heavy ? balance.ShakeHeavy : balance.ShakeHit);
            HitStop(impact.Heavy ? balance.HitStopHeavySeconds : balance.HitStopSeconds);
        }

        private void OnShot() { if (cameraRig != null) { cameraRig.AddTrauma(balance.ShakeShot); cameraRig.Kick(balance.ShotKickDegrees); } }

        private void OnAim(bool aiming) { if (cameraRig != null) cameraRig.SetAim(aiming); }

        private void OnHurt(DamageFeedback hit) { if (hit.Amount > 0f && cameraRig != null) cameraRig.AddTrauma(balance.ShakeHurt); }

        private void OnMenus(bool open) { if (open) EndStop(); }

        private void OnEvaded(Vector3 origin) => HitStop(balance.EvadeSlowSeconds, balance.EvadeSlowScale); // perfect dodge: brief slow motion

        private void OnLanded(float height)
        {
            if (cameraRig != null && height >= balance.LandEffectMinHeight) cameraRig.AddTrauma(Mathf.Min(0.7f, height * balance.LandShakePerMeter));
        }

        private void OnTitanSlam(Vector3 point, float radius) => GroundShake(point, balance.TitanSlamShake);

        private void OnTitanRoar(Vector3 position) => GroundShake(position, balance.TitanRoarShake);

        private void GroundShake(Vector3 origin, float trauma)
        {
            if (cameraRig == null) return;
            float falloff = 1f - Mathf.Clamp01(Vector3.Distance(cameraRig.transform.position, origin) / balance.TitanShakeRange);
            if (falloff > 0f) cameraRig.AddTrauma(trauma * falloff);
        }

        private void OnClimbDash(Vector2 direction) { if (cameraRig != null) cameraRig.AddTrauma(balance.ClimbDashShake); }

        private float stopScale;

        private void HitStop(float seconds) => HitStop(seconds, balance.HitStopScale);

        private void HitStop(float seconds, float scale)
        {
            if (seconds <= 0f) return;
            if (!stopping && Time.timeScale != 1f) return; // paused, slowed by a cheat or a menu: never override
            stopScale = stopping ? Mathf.Min(stopScale, scale) : scale;
            stopping = true; stopRemaining = Mathf.Max(stopRemaining, seconds);
            Time.timeScale = stopScale;
        }

        private void EndStop()
        {
            if (!stopping) return;
            stopping = false; stopRemaining = 0f;
            if (Mathf.Approximately(Time.timeScale, stopScale)) Time.timeScale = 1f; // someone else changed it meanwhile: leave theirs
        }

        private void Update()
        {
            if (!stopping) return;
            stopRemaining -= Time.unscaledDeltaTime;
            if (stopRemaining <= 0f || !Mathf.Approximately(Time.timeScale, stopScale)) EndStop();
        }
    }
}
