using Abyss.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Abyss.UI
{
    /// <summary>Animated crossbow sight: pops in when aiming, four ticks close in with the real shot spread, the outer ring
    /// spins down and locks with a pulse at full focus, kicks on each shot, flashes a hit marker on bolt hits and shows a
    /// radial reload ring. Reads IAimReadout every frame (no allocations) and combat events for the one-shot effects.</summary>
    public sealed class CrossbowReticle : MonoBehaviour
    {
        private const float CanvasHalfHeight = 540f; // CanvasScaler reference 1920x1080
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Feel tunables.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Palette.")] private UIThemeSO theme;
        [SerializeField, Tooltip("Gameplay camera (field of view for spread to pixels).")] private Camera view;
        [SerializeField, Tooltip("Sight root (scaled for pop-in and kick).")] private RectTransform sight;
        [SerializeField, Tooltip("Sight fade.")] private CanvasGroup sightGroup;
        [SerializeField, Tooltip("Spread ticks: up, down, left, right.")] private RectTransform[] ticks;
        [SerializeField, Tooltip("Outer ring that spins down and locks.")] private Image ring;
        [SerializeField, Tooltip("Centre dot.")] private Image dot;
        [SerializeField, Tooltip("Radial reload fill.")] private Image reloadFill;
        [SerializeField, Tooltip("Reload ring fade.")] private CanvasGroup reloadGroup;
        [SerializeField, Tooltip("Reload caption.")] private TMP_Text reloadLabel;
        [SerializeField, Tooltip("Hit marker root (four diagonal strokes).")] private RectTransform hitMarker;
        [SerializeField, Tooltip("Hit marker fade.")] private CanvasGroup hitGroup;
        [SerializeField, Tooltip("Hit marker strokes (recoloured on kills).")] private Image[] hitStrokes;
        [SerializeField, Tooltip("Static Batch 5 cross hidden while the sight is up.")] private Graphic[] idleCross;
        [Header("Shape")]
        [SerializeField, Tooltip("Tick gap at zero spread (px)."), Min(0f)] private float minimumGap = 9f;
        [SerializeField, Tooltip("Pop-in duration (unscaled s)."), Min(0.01f)] private float openSeconds = 0.16f;
        [SerializeField, Tooltip("Fade speed (alpha per unscaled s)."), Min(0.1f)] private float fadeSpeed = 9f;
        [SerializeField, Tooltip("Ring spin at zero focus (deg)."), Range(0f, 360f)] private float ringSpin = 120f;
        private static readonly Vector2[] Directions = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };
        private IAimReadout aim;
        private GameEvents events;
        private float open, kick, lockPulse, hitRemaining;
        private bool wasAiming, locked;

        /// <summary>Current sight opacity.</summary>
        public float SightAlpha => sightGroup != null ? sightGroup.alpha : 0f;
        /// <summary>Current hit marker opacity.</summary>
        public float HitMarkerAlpha => hitGroup != null ? hitGroup.alpha : 0f;
        /// <summary>Current tick gap in canvas pixels.</summary>
        public float CurrentGap { get; private set; }

        /// <summary>Wires the generated hierarchy; called by BatchSceneBuilder.</summary>
        public void Configure(GameBalanceSO tuning, UIThemeSO palette, Camera camera, RectTransform root, CanvasGroup rootGroup, RectTransform[] spreadTicks,
            Image outerRing, Image centre, Image reload, CanvasGroup reloadFade, TMP_Text reloadCaption, RectTransform marker, CanvasGroup markerFade, Image[] strokes, Graphic[] staticCross)
        {
            balance = tuning; theme = palette; view = camera; sight = root; sightGroup = rootGroup; ticks = spreadTicks; ring = outerRing; dot = centre;
            reloadFill = reload; reloadGroup = reloadFade; reloadLabel = reloadCaption; hitMarker = marker; hitGroup = markerFade; hitStrokes = strokes; idleCross = staticCross;
        }

        private void Start()
        {
            if (GameBootstrap.Instance != null) GameBootstrap.Instance.Services.TryGet(out aim);
            sightGroup.alpha = 0f; reloadGroup.alpha = 0f; hitGroup.alpha = 0f;
        }

        private void OnEnable()
        {
            events = GameBootstrap.Instance != null ? GameBootstrap.Instance.Events : null;
            if (events == null) return;
            events.CrossbowFired += OnShot; events.CombatImpacted += OnImpact;
        }

        private void OnDisable() { if (events != null) { events.CrossbowFired -= OnShot; events.CombatImpacted -= OnImpact; } }

        private void OnShot() { kick = 1f; }

        private void OnImpact(CombatImpact impact)
        {
            if (!impact.Ranged || impact.Surface != ImpactSurface.Target) return;
            hitRemaining = balance.HitMarkerSeconds;
            Color color = impact.Killed ? theme.Warning : impact.Execution ? theme.Accent : theme.Text;
            for (int i = 0; i < hitStrokes.Length; i++) hitStrokes[i].color = color;
            hitMarker.localScale = Vector3.one * (impact.Killed ? 1.6f : 1.35f);
        }

        private void Update()
        {
            if (aim == null && GameBootstrap.Instance != null) GameBootstrap.Instance.Services.TryGet(out aim);
            if (aim == null || balance == null) return;
            float dt = Time.unscaledDeltaTime;
            bool aiming = aim.RangedEquipped && aim.IsAiming;
            if (aiming && !wasAiming) { open = 0f; locked = false; }
            wasAiming = aiming;
            open = Mathf.Min(1f, open + dt / openSeconds);
            kick = Mathf.Lerp(kick, 0f, 1f - Mathf.Exp(-14f * dt));
            lockPulse = Mathf.Max(0f, lockPulse - dt * 3f);
            sightGroup.alpha = Mathf.MoveTowards(sightGroup.alpha, aiming ? 1f : 0f, fadeSpeed * dt);
            for (int i = 0; i < idleCross.Length; i++) if (idleCross[i] != null) idleCross[i].enabled = sightGroup.alpha < 0.5f;

            float focus = aim.Focus;
            if (aiming && focus >= 1f && !locked) { locked = true; lockPulse = 1f; }
            float ease = 1f - (1f - open) * (1f - open) * (1f - open);
            sight.localScale = Vector3.one * (Mathf.Lerp(1.7f, 1f, ease) * (1f + 0.22f * kick + 0.12f * lockPulse));

            float halfFov = Mathf.Max(1f, (view != null ? view.fieldOfView : 60f) * 0.5f) * Mathf.Deg2Rad;
            float spreadPx = Mathf.Tan(aim.SpreadDegrees * Mathf.Deg2Rad) / Mathf.Tan(halfFov) * CanvasHalfHeight;
            CurrentGap = minimumGap + spreadPx + kick * 26f;
            for (int i = 0; i < ticks.Length && i < Directions.Length; i++) ticks[i].anchoredPosition = Directions[i] * CurrentGap;

            ring.rectTransform.localRotation = Quaternion.Euler(0f, 0f, (1f - focus) * ringSpin);
            ring.rectTransform.localScale = Vector3.one * (1f + (1f - focus) * 0.35f);
            Color ringColor = Color.Lerp(theme.Text, theme.Accent, locked ? 1f : focus * 0.6f); ringColor.a = Mathf.Lerp(0.45f, 1f, focus); ring.color = ringColor;
            Color dotColor = aim.Loaded ? (locked ? theme.Accent : theme.Text) : theme.Warning; dot.color = dotColor;

            bool reloading = aim.RangedEquipped && !aim.Loaded;
            reloadGroup.alpha = Mathf.MoveTowards(reloadGroup.alpha, reloading ? 1f : 0f, fadeSpeed * dt);
            reloadFill.fillAmount = aim.ReloadProgress;
            reloadLabel.alpha = reloadGroup.alpha;

            hitRemaining = Mathf.Max(0f, hitRemaining - dt);
            float hit = balance.HitMarkerSeconds > 0f ? hitRemaining / balance.HitMarkerSeconds : 0f;
            hitGroup.alpha = hit;
            hitMarker.localScale = Vector3.Lerp(hitMarker.localScale, Vector3.one, 1f - Mathf.Exp(-18f * dt));
        }
    }
}
