using Abyss.Core;
using Abyss.Systems;
using TMPro;
using UnityEngine;
namespace Abyss.UI
{
    /// <summary>Event-driven weapon, durability and outgoing damage readout.</summary>
    public sealed class CombatHUD : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Weapon source.")] private InventoryComponent inventory;
        [SerializeField, Tooltip("Weapon and controls readout.")] private TMP_Text weapon;
        [SerializeField, Tooltip("Last successful hit.")] private TMP_Text hit;
        [SerializeField, Tooltip("Numeric condition readout.")] private TMP_Text condition;
        private GameEvents events;
        private LocalizationService localization;
        private float lastHit;
        /// <summary>Wires the prebuilt combat labels.</summary>
        public void Configure(InventoryComponent pack, TMP_Text caption, TMP_Text durability, TMP_Text feedback) { inventory = pack; weapon = caption; condition = durability; hit = feedback; }
        private void OnEnable()
        {
            events = GameBootstrap.Instance.Events; events.WeaponChanged += Refresh; events.CombatHit += OnHit;
            if (GameBootstrap.Instance.Services.TryGet(out localization)) localization.Changed += Refresh;
        }
        private void Start() => Refresh();
        private void OnDisable() { if (events != null) { events.WeaponChanged -= Refresh; events.CombatHit -= OnHit; } if (localization != null) localization.Changed -= Refresh; }
        private void OnHit(float amount) { lastHit = amount; Refresh(); }
        private void Refresh()
        {
            CombatWeapon value = inventory.Weapon;
            weapon.text = value.Token == null ? Loc.Get("combat.no_weapon") : Loc.Get(inventory.ResolveItem(value.Id).NameKey);
            condition.SetText(Loc.Get("combat.condition"), value.Condition * 100f);
            if (hit == null) { } else if (lastHit > 0f) hit.SetText(Loc.Get("combat.hit_amount"), lastHit); else hit.text = string.Empty; // the hit readout is optional (damage numbers show hits)
        }
    }
}
