using Abyss.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Abyss.UI
{
    /// <summary>Plays the click cue (or back cue) through the AudioDirector when its button is pressed.</summary>
    [RequireComponent(typeof(Button)), DisallowMultipleComponent]
    public sealed class UIButtonSound : MonoBehaviour
    {
        [SerializeField, Tooltip("Cue played on click.")] private AudioDirector.Cue cue = AudioDirector.Cue.Click;
        private Button button;
        private AudioDirector director;
        /// <summary>Sets the cue (builder).</summary>
        public void Configure(AudioDirector.Cue value) => cue = value;
        private void Awake() => button = GetComponent<Button>();
        private void OnEnable() => button.onClick.AddListener(Play);
        private void OnDisable() => button.onClick.RemoveListener(Play);
        private void Play()
        {
            if (director == null && (GameBootstrap.Instance == null || !GameBootstrap.Instance.Services.TryGet(out director))) return;
            director.Play(cue);
        }
    }
}
