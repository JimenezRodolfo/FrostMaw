using System;
using Abyss.Core;
using UnityEngine;
namespace Abyss.Systems
{
    /// <summary>Switches prebuilt armor placeholder variants without runtime instantiation.</summary>
    public sealed class ArmorVisuals : MonoBehaviour
    {
        /// <summary>One generated definition and its intact/worn visual roots.</summary>
        [Serializable]
        public struct Binding
        {
            /// <summary>Piece definition.</summary>
            public ArmorItemSO definition;
            /// <summary>Full-condition visual.</summary>
            public GameObject intact;
            /// <summary>Worn or broken visual.</summary>
            public GameObject worn;
        }
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Equipment condition model.")] private EquipmentComponent equipment;
        [SerializeField, Tooltip("Worn threshold.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Prebuilt variants per definition.")] private Binding[] variants;
        private GameEvents events;
        /// <summary>Wires generated armor roots.</summary>
        public void Configure(EquipmentComponent gear, GameBalanceSO tuning, Binding[] views)
        { equipment = gear; balance = tuning; variants = views; }
        private void OnEnable()
        { events = GameBootstrap.Instance.Events; events.EquipmentChanged += Refresh; Refresh(); }
        private void OnDisable() { if (events != null) events.EquipmentChanged -= Refresh; }
        private void Refresh()
        {
            for (int i = 0; i < variants.Length; i++)
            {
                Binding b = variants[i]; ArmorInstance piece = equipment.GetPiece(b.definition.Slot);
                bool matching = piece != null && piece.Data == b.definition;
                bool worn = matching && piece.Condition < balance.WornThreshold;
                b.intact.SetActive(matching && !worn); b.worn.SetActive(worn);
            }
        }
    }
}
