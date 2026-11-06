using Abyss.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Abyss.UI
{
    /// <summary>World-space event-driven health marker with cached camera-facing rotation.</summary>
    public sealed class CombatTargetMarker : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Damageable owner.")] private MonoBehaviour receiver;
        [SerializeField, Tooltip("Camera-facing view.")] private Transform view;
        [SerializeField, Tooltip("Health fill.")] private Image fill;
        [SerializeField, Tooltip("Numeric readout.")] private TMP_Text health;
        [SerializeField, Tooltip("Species maximum health."), Min(1f)] private float maximum;
        private IDamageable target;
        private GameEvents events;
        /// <summary>Wires target and prebuilt marker.</summary>
        public void Configure(MonoBehaviour actor, Transform cameraView, Image bar, TMP_Text label, float capacity)
        { receiver = actor; view = cameraView; fill = bar; health = label; maximum = capacity; }
        private void Awake() { target = (IDamageable)receiver; events = GameBootstrap.Instance.Events; }
        private void OnEnable() { events.CombatTargetChanged += OnTarget; Refresh(); }
        private void Start() => Refresh();
        private void OnDisable() { if (events != null) events.CombatTargetChanged -= OnTarget; }
        private void LateUpdate() => transform.rotation = Quaternion.LookRotation(view.forward, Vector3.up);
        private void OnTarget(IDamageable value) { if (ReferenceEquals(value, target)) Refresh(); }
        private void Refresh() { if (target == null) return; fill.fillAmount = Mathf.Clamp01(target.Health / maximum); health.SetText(Loc.Get("combat.target_health"), target.Health, maximum); }
    }
}
