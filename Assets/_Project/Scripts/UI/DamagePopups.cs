using Abyss.Core;
using TMPro;
using UnityEngine;
namespace Abyss.UI
{
    /// <summary>Pooled floating damage numbers projected from the impact point: pop, rise and fade on unscaled time;
    /// colour and size escalate for finishers, executions and kills.</summary>
    public sealed class DamagePopups : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Feel tunables.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Palette.")] private UIThemeSO theme;
        [SerializeField, Tooltip("Gameplay camera.")] private Camera view;
        [SerializeField, Tooltip("Rect the labels are positioned in.")] private RectTransform area;
        [SerializeField, Tooltip("Prebuilt label pool.")] private TMP_Text[] labels;
        private Vector3[] anchors;
        private float[] ages, scales, drifts;
        [SerializeField, Tooltip("Colour of normal hits (cartoon numbers read best light on an outline).")] private Color normalColor = new Color(1f, 0.97f, 0.9f);
        [SerializeField, Tooltip("Colour of finishers.")] private Color heavyColor = new Color(1f, 0.78f, 0.22f);
        [SerializeField, Tooltip("Colour of killing blows.")] private Color killColor = new Color(1f, 0.38f, 0.22f);
        [SerializeField, Tooltip("Sideways drift of a number (px)."), Range(0f, 120f)] private float drift = 46f;
        /// <summary>Sets the number palette; called by BatchSceneBuilder.</summary>
        public void ConfigureColors(Color normal, Color heavy, Color kill) { normalColor = normal; heavyColor = heavy; killColor = kill; }
        private GameEvents events;
        private Camera uiCamera;
        private int next;

        /// <summary>Number of popups currently visible.</summary>
        public int ActiveCount { get { int n = 0; if (ages != null) for (int i = 0; i < ages.Length; i++) if (ages[i] >= 0f) n++; return n; } }

        /// <summary>Wires the generated pool; called by BatchSceneBuilder.</summary>
        public void Configure(GameBalanceSO tuning, UIThemeSO palette, Camera camera, RectTransform rect, TMP_Text[] pool)
        { balance = tuning; theme = palette; view = camera; area = rect; labels = pool; }

        private void Awake()
        {
            anchors = new Vector3[labels.Length]; ages = new float[labels.Length]; scales = new float[labels.Length]; drifts = new float[labels.Length];
            for (int i = 0; i < labels.Length; i++) { ages[i] = -1f; labels[i].alpha = 0f; }
            if (theme != null && killColor.a <= 0f) killColor = theme.Warning; // an unset palette falls back to the theme
            Canvas canvas = area.GetComponentInParent<Canvas>();
            uiCamera = canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.rootCanvas.worldCamera : null;
        }

        private void OnEnable()
        {
            events = GameBootstrap.Instance != null ? GameBootstrap.Instance.Events : null;
            if (events != null) events.CombatImpacted += OnImpact;
        }

        private void OnDisable() { if (events != null) events.CombatImpacted -= OnImpact; }

        private void OnImpact(CombatImpact impact)
        {
            if (impact.Surface != ImpactSurface.Target || impact.Damage <= 0f || labels.Length == 0) return;
            int i = next; next = (next + 1) % labels.Length;
            anchors[i] = impact.Point + Vector3.up * 0.3f + new Vector3(Random.Range(-0.15f, 0.15f), Random.Range(0f, 0.15f), 0f);
            ages[i] = 0f; scales[i] = impact.Killed ? 1.6f : impact.Heavy ? 1.35f : 1f;
            drifts[i] = (next % 2 == 0 ? 1f : -1f) * Random.Range(0.4f, 1f) * drift; // numbers fan out instead of stacking
            labels[i].color = impact.Killed ? killColor : impact.Heavy ? heavyColor : normalColor;
            if (impact.Heavy || impact.Killed) labels[i].SetText("{0:0}!", impact.Damage); else labels[i].SetText("{0:0}", impact.Damage);
        }

        private void LateUpdate()
        {
            if (view == null || balance == null) return;
            float dt = Time.unscaledDeltaTime, duration = Mathf.Max(0.05f, balance.DamagePopupSeconds);
            for (int i = 0; i < labels.Length; i++)
            {
                if (ages[i] < 0f) continue;
                ages[i] += dt;
                float t = ages[i] / duration;
                if (t >= 1f) { ages[i] = -1f; labels[i].alpha = 0f; continue; }
                Vector3 screen = view.WorldToScreenPoint(anchors[i]);
                if (screen.z <= 0f) { labels[i].alpha = 0f; continue; }
                RectTransformUtility.ScreenPointToLocalPointInRectangle(area, screen, uiCamera, out Vector2 local);
                float rise = 1f - (1f - t) * (1f - t);
                // a little arc: up and out, then settles while it fades
                labels[i].rectTransform.anchoredPosition = local + new Vector2(drifts[i] * rise, balance.DamagePopupRise * rise);
                float burst = Mathf.Clamp01(t * 5f); // overshoot to 1.9x in the first fifth, settle to 1x
                float pop = burst < 1f ? 1f + 0.9f * Mathf.Sin(burst * Mathf.PI) : 1f;
                float shrink = t > 0.75f ? 1f - (t - 0.75f) * 1.2f : 1f;
                labels[i].rectTransform.localScale = Vector3.one * (scales[i] * pop * shrink);
                labels[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, -drifts[i] * 0.12f * (1f - t));
                labels[i].alpha = 1f - Mathf.Clamp01((t - 0.6f) / 0.4f);
            }
        }
    }
}
