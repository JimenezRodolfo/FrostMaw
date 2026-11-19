using System.Collections.Generic;
using Abyss.Core;
using UnityEngine;

namespace Abyss.Systems
{
    /// <summary>Distance streaming inside the loaded layer segments: every frame draws the instanced props of nearby
    /// <see cref="ProximityCell"/>s and, round-robin, activates or releases their detail content (colliders, lights,
    /// audio) around the explorer. Zero allocations per frame.</summary>
    [DefaultExecutionOrder(50), ExecuteAlways]
    public sealed class ProximityStreamer : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Explorer (detail activation centre).")] private Transform explorer;
        [SerializeField, Tooltip("Camera used as the draw-distance centre (falls back to the explorer).")] private Camera view;
        [Header("Tuning")]
        [SerializeField, Tooltip("Cells whose content is re-evaluated per frame."), Range(4, 512)] private int cellsPerFrame = 96;
        [SerializeField, Tooltip("Extra distance before detail content is released (m)."), Range(0f, 50f)] private float hysteresis = 12f;
        [SerializeField, Tooltip("Instanced shadows only within this distance (m)."), Range(0f, 300f)] private float shadowDistance = 60f;
        private int cursor;

        /// <summary>Wires the explorer and camera; called by BatchSceneBuilder.</summary>
        public void Configure(Transform target, Camera camera) { explorer = target; view = camera; }

        /// <summary>Number of cells currently loaded.</summary>
        public int LoadedCells => ProximityCell.Registry.Count;

        /// <summary>Counts cells whose detail content is active (tests/validation).</summary>
        public int ActiveContentCells
        {
            get { int n = 0; List<ProximityCell> cells = ProximityCell.Registry; for (int i = 0; i < cells.Count; i++) if (cells[i].ContentActive) n++; return n; }
        }

        /// <summary>Re-evaluates every cell immediately (after teleports).</summary>
        public void RefreshAll()
        {
            if (explorer == null) return;
            Vector3 p = explorer.position;
            List<ProximityCell> cells = ProximityCell.Registry;
            for (int i = 0; i < cells.Count; i++) cells[i].UpdateContent(cells[i].SqrDistance(p), hysteresis);
        }

        private void OnEnable()
        {
            if (GameBootstrap.Instance != null) GameBootstrap.Instance.Events.PlayerTeleported += OnTeleported;
        }

        private void OnDisable()
        {
            if (GameBootstrap.Instance != null) GameBootstrap.Instance.Events.PlayerTeleported -= OnTeleported;
        }

        private void OnTeleported(Vector3 position) => RefreshAll();

        private void Update()
        {
            List<ProximityCell> cells = ProximityCell.Registry;
            int count = cells.Count;
            if (!Application.isPlaying)
            {
                for (int i = 0; i < count; i++) cells[i].DrawPreview(gameObject.layer); // Scene view preview of every open band
                return;
            }
            if (explorer == null || count == 0) return;
            Vector3 p = explorer.position;
            int budget = Mathf.Min(cellsPerFrame, count);
            for (int n = 0; n < budget; n++)
            {
                if (cursor >= count) cursor = 0;
                ProximityCell cell = cells[cursor++];
                cell.UpdateContent(cell.SqrDistance(p), hysteresis);
            }
            Vector3 eye = view != null ? view.transform.position : p;
            int layer = gameObject.layer;
            for (int i = 0; i < count; i++) cells[i].Draw(cells[i].SqrDistance(eye), layer, shadowDistance);
        }
    }
}
