using System;
using Abyss.Core;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Abyss.Systems
{
    /// <summary>One GPU-instanced prototype inside a proximity cell (vegetation, rocks, roots), with an optional cheaper far mesh.</summary>
    [Serializable]
    public struct InstanceBatch
    {
        [Tooltip("Near mesh.")] public Mesh mesh;
        [Tooltip("Cheaper mesh past the cell's LOD distance (optional).")] public Mesh farMesh;
        [Tooltip("Instanced material.")] public Material material;
        [Tooltip("Object-to-world matrices (max 1023).")] public Matrix4x4[] matrices;
        [Tooltip("Whether instances cast shadows near the viewer.")] public bool castShadows;
    }

    /// <summary>A streamed world cell: instanced props are drawn only within its draw distance, and its detail content
    /// (colliders, lights, audio, interactables) is activated only near the explorer, with hysteresis. Cells live inside
    /// the streamed layer segments and register themselves with <see cref="ProximityStreamer"/> while loaded.</summary>
    [ExecuteAlways]
    public sealed class ProximityCell : MonoBehaviour, IInstanceHost
    {
        private static readonly List<ProximityCell> registry = new List<ProximityCell>(1024);
        [Header("Generated bindings")]
        [SerializeField, Tooltip("World-space bounds of everything in the cell.")] private Bounds bounds;
        [SerializeField, Tooltip("Detail objects toggled by distance (colliders, lights, audio).")] private GameObject content;
        [SerializeField, Tooltip("Instanced prototypes drawn by distance.")] private InstanceBatch[] batches = Array.Empty<InstanceBatch>();
        [SerializeField, Tooltip("Instanced draw distance (m)."), Min(10f)] private float drawDistance = 220f;
        [SerializeField, Tooltip("Distance where the far mesh replaces the near mesh (m)."), Min(5f)] private float lodDistance = 90f;
        [SerializeField, Tooltip("Detail content activation distance (m)."), Min(5f)] private float contentDistance = 70f;
        private bool contentActive;

        /// <summary>All loaded cells (read by the streamer; never modified while iterating).</summary>
        public static List<ProximityCell> Registry => registry;
        /// <summary>Cell bounds.</summary>
        public Bounds Bounds => bounds;
        /// <summary>Whether the detail content is currently active.</summary>
        public bool ContentActive => contentActive;
        /// <summary>Number of instanced objects in the cell.</summary>
        public int InstanceCount { get { int n = 0; for (int i = 0; i < batches.Length; i++) n += batches[i].matrices != null ? batches[i].matrices.Length : 0; return n; } }
        /// <summary>Instanced prototypes (validation).</summary>
        public InstanceBatch[] Batches => batches;
        /// <summary>Detail content root, or null.</summary>
        public GameObject Content => content;

        /// <summary>Wires the generated cell; called by BatchSceneBuilder.</summary>
        public void Configure(Bounds worldBounds, GameObject detail, InstanceBatch[] prototypes, float draw, float lod, float detailDistance)
        { bounds = worldBounds; content = detail; batches = prototypes ?? Array.Empty<InstanceBatch>(); drawDistance = draw; lodDistance = lod; contentDistance = detailDistance; }

        private void OnEnable()
        {
            registry.Add(this);
            contentActive = content != null && content.activeSelf;
        }

        private void OnDisable()
        {
            int index = registry.IndexOf(this);
            if (index < 0) return;
            int last = registry.Count - 1;
            registry[index] = registry[last];
            registry.RemoveAt(last);
        }

        /// <summary>Stops drawing one instance (a felled tree) by collapsing its matrix; runtime only, never saved.</summary>
        public void HideInstance(int batch, int index)
        {
            if ((uint)batch >= (uint)batches.Length || batches[batch].matrices == null || (uint)index >= (uint)batches[batch].matrices.Length) return;
            Matrix4x4 m = batches[batch].matrices[index];
            batches[batch].matrices[index] = Matrix4x4.TRS(m.GetColumn(3), Quaternion.identity, Vector3.zero);
        }

        /// <summary>Squared distance from a point to the cell bounds.</summary>
        public float SqrDistance(Vector3 point) => bounds.SqrDistance(point);

        /// <summary>Activates or releases detail content with hysteresis.</summary>
        public void UpdateContent(float sqrDistance, float hysteresis)
        {
            if (content == null) return;
            float on = contentDistance * contentDistance, off = (contentDistance + hysteresis) * (contentDistance + hysteresis);
            bool want = contentActive ? sqrDistance <= off : sqrDistance <= on;
            if (want == contentActive) return;
            contentActive = want;
            content.SetActive(want);
        }

        /// <summary>Editor preview: draws every prototype with its far mesh, no shadows (Scene view with all bands open).</summary>
        public void DrawPreview(int layer)
        {
            for (int i = 0; i < batches.Length; i++)
            {
                InstanceBatch batch = batches[i];
                Mesh mesh = batch.farMesh != null ? batch.farMesh : batch.mesh;
                if (mesh == null || batch.material == null || batch.matrices == null || batch.matrices.Length == 0) continue;
                RenderParams rp = new RenderParams(batch.material) { layer = layer, worldBounds = bounds, shadowCastingMode = ShadowCastingMode.Off };
                Graphics.RenderMeshInstanced(rp, mesh, 0, batch.matrices);
            }
        }

        /// <summary>Issues the instanced draws for this frame (allocation-free).</summary>
        public void Draw(float sqrDistance, int layer, float shadowDistance)
        {
            if (sqrDistance > drawDistance * drawDistance) return;
            bool far = sqrDistance > lodDistance * lodDistance;
            bool shadows = sqrDistance <= shadowDistance * shadowDistance;
            for (int i = 0; i < batches.Length; i++)
            {
                InstanceBatch batch = batches[i];
                Mesh mesh = far && batch.farMesh != null ? batch.farMesh : batch.mesh;
                if (mesh == null || batch.material == null || batch.matrices == null || batch.matrices.Length == 0) continue;
                RenderParams rp = new RenderParams(batch.material)
                {
                    layer = layer, worldBounds = bounds, receiveShadows = true,
                    shadowCastingMode = batch.castShadows && shadows ? ShadowCastingMode.On : ShadowCastingMode.Off,
                };
                Graphics.RenderMeshInstanced(rp, mesh, 0, batch.matrices);
            }
        }
    }
}
