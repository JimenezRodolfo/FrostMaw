using System;
using System.Collections;
using Abyss.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Abyss.Systems
{
    /// <summary>Serialized reference to one independently loaded additive collision/render scene.</summary>
    [Serializable]
    public struct AbyssSegmentReference
    {
        [SerializeField, Tooltip("Full scene asset path registered in build settings.")] private string scenePath;
        [SerializeField, Tooltip("Top Y boundary in world meters.")] private float upperY;
        [SerializeField, Tooltip("Bottom Y boundary in world meters.")] private float lowerY;
        /// <summary>Stable additive scene asset path.</summary>
        public string ScenePath => scenePath;
        /// <summary>Top world boundary.</summary>
        public float UpperY => upperY;
        /// <summary>Bottom world boundary.</summary>
        public float LowerY => lowerY;
        /// <summary>Creates an additive scene descriptor.</summary>
        public AbyssSegmentReference(string path, float top, float bottom) { scenePath = path; upperY = top; lowerY = bottom; }
        /// <summary>Whether this segment intersects a vertical preload window.</summary>
        public bool Intersects(float y, float distance) => y + distance >= lowerY && y - distance <= upperY;
    }

    /// <summary>Tracks biomes by Y and streams a bounded window of real additive scenes.</summary>
    [DefaultExecutionOrder(-100), DisallowMultipleComponent]
    public sealed class AbyssLayerManager : MonoBehaviour, IAbyssWorldState
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Explorer transform, kept outside all streamed scenes.")] private Transform explorer;
        [SerializeField, Tooltip("Central preload and retention tuning.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Hub and six biome definitions.")] private AbyssLayerSO[] layers = Array.Empty<AbyssLayerSO>();
        [SerializeField, Tooltip("Nonoverlapping additive world segments.")] private AbyssSegmentReference[] segments = Array.Empty<AbyssSegmentReference>();
        private SegmentState[] runtime;
        private GameEvents events;
        private GameServices services;
        private Coroutine worker;
        private bool running, sampled;
        private float y;
        private AbyssLayerSO current;
        /// <summary>Current definition, or null below the final layer.</summary>
        public AbyssLayerSO CurrentLayer => current;
        /// <summary>Whether all scenes in the current preload window are loaded.</summary>
        public bool IsReady { get; private set; }
        /// <summary>Whether every preloaded segment (not only the nearby ones IsReady waits for) has finished loading.</summary>
        public bool IsSettled { get; private set; }
        /// <summary>Positive maximum depth derived from biome bounds.</summary>
        public float WorldDepth { get; private set; }
        /// <summary>Current biome snapshot, including Final Descent below the final boundary.</summary>
        public LayerSnapshot State => new LayerSnapshot(current != null ? current.LayerId : -1, current != null ? current.NameKey : "layer.final", Mathf.Max(0f, -y));
        /// <summary>Number of currently resident owned segment scenes.</summary>
        public int LoadedSegmentCount
        {
            get { int count = 0; if (runtime != null) for (int i = 0; i < runtime.Length; i++) if (runtime[i].Loaded) count++; return count; }
        }
        /// <summary>Wires generated layers and additive segment scenes before Awake.</summary>
        public void Configure(Transform target, GameBalanceSO tuning, AbyssLayerSO[] definitions, AbyssSegmentReference[] sceneSegments)
        { explorer = target; balance = tuning; layers = definitions ?? Array.Empty<AbyssLayerSO>(); segments = sceneSegments ?? Array.Empty<AbyssSegmentReference>(); }
        private void Awake()
        {
            if (explorer == null || balance == null || layers.Length == 0 || segments.Length == 0) { enabled = false; return; }
            for (int i = 0; i < layers.Length; i++) if (layers[i] != null) WorldDepth = Mathf.Max(WorldDepth, -layers[i].LowerY);
            runtime = new SegmentState[segments.Length];
            for (int i = 0; i < segments.Length; i++) runtime[i] = new SegmentState(this, segments[i]);
            if (GameBootstrap.Instance != null) { events = GameBootstrap.Instance.Events; services = GameBootstrap.Instance.Services; }
        }
        private void OnEnable()
        {
            if (runtime == null) return;
            running = true; sampled = false;
            services?.Register<IAbyssWorldState>(this);
            if (events != null) events.PlayerTeleported += OnTeleport;
            Refresh(); worker = StartCoroutine(StreamWindow());
        }
        private void OnDisable()
        {
            running = false;
            if (worker != null) { StopCoroutine(worker); worker = null; }
            if (events != null) events.PlayerTeleported -= OnTeleport;
            services?.Unregister<IAbyssWorldState>(this);
            if (runtime != null) for (int i = 0; i < runtime.Length; i++) runtime[i].Release();
            SetReady(false);
        }
        private void Update() => Refresh();
        private void OnTeleport(Vector3 position) => Refresh();
        /// <summary>Resamples Y without allocating; scene operations run in the preexisting worker.</summary>
        public void Refresh()
        {
            if (!running || explorer == null || !float.IsFinite(explorer.position.y)) return;
            y = explorer.position.y;
            AbyssLayerSO next = AbyssLayerSO.ResolveAtY(layers, y);
            bool changed = !sampled || next != current;
            sampled = true; current = next;
            bool ready = true, covered = false, settled = true;
            // Above Hub and below Final Descent keep the nearest endpoint's collision available.
            float streamY = Mathf.Clamp(y, -WorldDepth, 0f);
            for (int i = 0; i < runtime.Length; i++)
            {
                SegmentState segment = runtime[i];
                segment.Wanted = segment.Reference.Intersects(streamY, balance.StreamPreloadDistance);
                segment.Retained = segment.Reference.Intersects(streamY, balance.StreamPreloadDistance + balance.StreamRetentionDistance);
                if (segment.Wanted) settled &= segment.Loaded;
                if (!segment.Wanted || !segment.Reference.Intersects(streamY, balance.StreamReadyDistance)) continue; // farther preloads must not freeze the explorer at every band boundary
                covered = true; ready &= segment.Loaded;
            }
            SetReady(covered && ready);
            IsSettled = covered && settled;
            if (changed) events?.RaiseLayerChanged(State);
        }
        private void SetReady(bool value)
        { if (IsReady == value) return; IsReady = value; events?.RaiseWorldReadyChanged(value); }
        private IEnumerator StreamWindow()
        {
            while (running)
            {
                // Finish the destination before releasing any old collision, including after a teleport.
                for (int i = 0; i < runtime.Length; i++)
                {
                    SegmentState segment = runtime[i];
                    if (segment.Wanted && !segment.Loaded && !segment.Failed)
                    {
                        if (segment.Operation != null) yield return segment.Operation;
                        if (!running) yield break;
                        if (segment.Wanted && !segment.Loaded) segment.Load();
                        if (segment.Operation != null) yield return segment.Operation;
                        Refresh();
                    }
                }
                if (IsReady)
                    for (int i = 0; i < runtime.Length; i++)
                        if (!runtime[i].Retained) runtime[i].Release();
                yield return null;
            }
        }
        private sealed class SegmentState
        {
            internal readonly AbyssSegmentReference Reference;
            internal bool Wanted, Retained, Loaded, Failed;
            internal AsyncOperation Operation;
            private readonly AbyssLayerManager owner;
            private readonly Action<AsyncOperation> loadedCallback, unloadedCallback;
            private bool ownsScene;
            internal SegmentState(AbyssLayerManager manager, AbyssSegmentReference reference)
            { owner = manager; Reference = reference; loadedCallback = OnLoaded; unloadedCallback = OnUnloaded; }
            internal void Load()
            {
                if (Operation != null || Loaded || Failed) return;
                Scene existing = SceneManager.GetSceneByPath(Reference.ScenePath);
                if (existing.IsValid() && existing.isLoaded)
                { Loaded = true; return; } // Borrowed scenes are never unloaded by this manager.
                if (string.IsNullOrEmpty(Reference.ScenePath) || !Application.CanStreamedLevelBeLoaded(Reference.ScenePath))
                { Fail(); return; }
                try
                {
                    ownsScene = true;
                    Operation = SceneManager.LoadSceneAsync(Reference.ScenePath, LoadSceneMode.Additive);
                    if (Operation == null) { Fail(); return; }
                    Operation.completed += loadedCallback;
                }
                catch (Exception exception) { Fail(); Debug.LogException(exception); }
            }
            private void OnLoaded(AsyncOperation operation)
            {
                operation.completed -= loadedCallback; Operation = null;
                Scene scene = SceneManager.GetSceneByPath(Reference.ScenePath);
                Loaded = scene.IsValid() && scene.isLoaded;
                if (!Loaded) { Fail(); return; }
                if (!owner.running) Release();
            }
            internal void Release()
            {
                if (Operation != null || !Loaded) return;
                if (!ownsScene) { Loaded = false; return; }
                Scene scene = SceneManager.GetSceneByPath(Reference.ScenePath);
                if (!scene.IsValid() || !scene.isLoaded) { Loaded = ownsScene = false; return; }
                Operation = SceneManager.UnloadSceneAsync(scene);
                Loaded = false;
                if (Operation != null) Operation.completed += unloadedCallback;
                else ownsScene = false;
            }
            private void OnUnloaded(AsyncOperation operation)
            { operation.completed -= unloadedCallback; Operation = null; ownsScene = false; }
            private void Fail()
            {
                Failed = true; Operation = null; ownsScene = false;
                Debug.LogError("Abyss streaming: unavailable additive segment " + Reference.ScenePath);
            }
        }
    }
}
