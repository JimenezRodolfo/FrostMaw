using System;
using Abyss.Core;
using UnityEngine;
namespace Abyss.Systems
{
    /// <summary>Hides base-body regions that sit under equipped skinned armor to prevent skin/hair poking through.</summary>
    public sealed class BodyRegionMask : MonoBehaviour
    {
        /// <summary>One maskable body region and the armor definitions that cover it.</summary>
        [Serializable]
        public struct Region
        {
            /// <summary>Equipment slot that covers this region.</summary>
            public EquipmentSlot slot;
            /// <summary>Body renderer hidden while covered.</summary>
            public Renderer renderer;
            /// <summary>Armor pieces with fitted skinned meshes for this slot.</summary>
            public ArmorItemSO[] covering;
        }
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Player equipment.")] private EquipmentComponent equipment;
        [SerializeField, Tooltip("Maskable body regions.")] private Region[] regions;
        private GameEvents events;

        /// <summary>Wires generated regions; called by BatchSceneBuilder.</summary>
        public void Configure(EquipmentComponent gear, Region[] maskRegions) { equipment = gear; regions = maskRegions; }

        private void OnEnable()
        {
            events = GameBootstrap.Instance != null ? GameBootstrap.Instance.Events : null;
            if (events != null) events.EquipmentChanged += Refresh;
            Refresh();
        }
        private void OnDisable() { if (events != null) events.EquipmentChanged -= Refresh; }

        private void Refresh()
        {
            if (equipment == null || regions == null) return;
            for (int i = 0; i < regions.Length; i++)
            {
                ArmorInstance piece = equipment.GetPiece(regions[i].slot);
                bool covered = false;
                if (piece != null && regions[i].covering != null)
                    for (int c = 0; c < regions[i].covering.Length; c++) covered |= regions[i].covering[c] == piece.Data;
                if (regions[i].renderer != null) regions[i].renderer.enabled = !covered;
            }
        }
    }
}
