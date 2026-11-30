using UnityEngine;
using UnityEngine.SceneManagement;

namespace Abyss.Systems
{
    /// <summary>Shows the coarse far silhouette of a world band only while that band's real scene is not loaded, so the
    /// low-resolution skin never covers real terrain or the cave mouths cut into it.</summary>
    public sealed class StreamedBandProxy : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Band scene paths.")] private string[] scenePaths = System.Array.Empty<string>();
        [SerializeField, Tooltip("Far silhouette of each band.")] private Renderer[] silhouettes = System.Array.Empty<Renderer>();
        [Header("Tuning")]
        [SerializeField, Tooltip("Seconds between checks."), Range(0.02f, 1f)] private float interval = 0.1f;
        private float next;

        /// <summary>Wires the bands and their silhouettes; called by BatchSceneBuilder.</summary>
        public void Configure(string[] paths, Renderer[] renderers) { scenePaths = paths; silhouettes = renderers; }

        private void OnEnable() => Refresh();

        private void Update()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + interval;
            Refresh();
        }

        /// <summary>Hides the silhouette of every loaded band.</summary>
        public void Refresh()
        {
            for (int i = 0; i < silhouettes.Length; i++)
            {
                if (silhouettes[i] == null) continue;
                bool show = !SceneManager.GetSceneByPath(scenePaths[i]).isLoaded;
                if (silhouettes[i].enabled != show) silhouettes[i].enabled = show;
            }
        }
    }
}
