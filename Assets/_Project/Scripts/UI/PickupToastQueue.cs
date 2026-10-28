using Abyss.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Abyss.UI
{
    /// <summary>Bounded preallocated icon, name and quantity pickup queue.</summary>
    public sealed class PickupToastQueue : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Pickup fade/lifetime values.")] private UIThemeSO theme;
        [SerializeField, Tooltip("Fixed icon rows.")] private Image[] icons;
        [SerializeField, Tooltip("Fixed item name rows.")] private TMP_Text[] names;
        [SerializeField, Tooltip("Fixed quantity rows.")] private TMP_Text[] quantities;
        [SerializeField, Tooltip("Fixed visibility rows.")] private CanvasGroup[] groups;
        private readonly ItemPickup[] pending = new ItemPickup[16];
        private float[] remaining;
        private int head, count;
        private bool menus;
        private GameEvents events;
        /// <summary>Wires the prebuilt pickup rows.</summary>
        public void Configure(UIThemeSO palette, Image[] images, TMP_Text[] titles, TMP_Text[] amounts, CanvasGroup[] opacity)
        { theme = palette; icons = images; names = titles; quantities = amounts; groups = opacity; }
        private void Awake()
        {
            remaining = new float[groups.Length];
            for (int i = 0; i < groups.Length; i++) { groups[i].alpha = 0f; groups[i].blocksRaycasts = false; }
        }
        private void OnEnable() { events = GameBootstrap.Instance.Events; events.ItemPickedUp += Enqueue; events.InputModeChanged += OnInputMode; }
        private void OnDisable() { if (events != null) { events.ItemPickedUp -= Enqueue; events.InputModeChanged -= OnInputMode; } }
        private void OnInputMode(bool value) => menus = value;
        private void Enqueue(ItemPickup value)
        {
            if (count == pending.Length) { head = (head + 1) % pending.Length; count--; }
            pending[(head + count) % pending.Length] = value; count++;
        }
        private void Update()
        {
            if (menus) { for (int i = 0; i < groups.Length; i++) groups[i].alpha = 0f; return; }
            for (int i = 0; i < remaining.Length; i++)
            {
                remaining[i] = Mathf.Max(0f, remaining[i] - Time.unscaledDeltaTime);
                if (remaining[i] <= 0f && count > 0)
                {
                    ItemPickup pickup = pending[head]; head = (head + 1) % pending.Length; count--;
                    icons[i].sprite = pickup.Icon; icons[i].enabled = pickup.Icon != null;
                    names[i].text = Loc.Get(pickup.NameKey); quantities[i].SetText(Loc.Get("inventory.pickup_amount"), pickup.Amount);
                    remaining[i] = theme.ToastDuration;
                }
                groups[i].alpha = Mathf.Clamp01(remaining[i] / theme.Transition);
            }
        }
    }
}
