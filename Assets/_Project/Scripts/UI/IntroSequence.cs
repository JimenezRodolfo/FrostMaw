using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
namespace Abyss.UI
{
    /// <summary>Black screen with the village's story told line by line (unscaled time, skippable), then fades into the world.</summary>
    public sealed class IntroSequence : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Full-screen black overlay.")] private CanvasGroup overlay;
        [SerializeField, Tooltip("Story line.")] private TMP_Text line;
        [SerializeField, Tooltip("Skip hint.")] private TMP_Text hint;
        [SerializeField, Tooltip("Localization keys in order.")] private string[] keys = { "intro.1", "intro.2", "intro.3", "intro.4", "intro.5", "intro.6" };
        [SerializeField, Tooltip("UI actions (Submit / Cancel skip).")] private InputActionAsset actions;
        private InputAction submit, cancel;
        private bool skipLine, skipAll;
        /// <summary>Whether the black overlay is showing.</summary>
        public bool Playing { get; private set; }
        /// <summary>Wires the generated overlay.</summary>
        public void Configure(CanvasGroup shade, TMP_Text story, TMP_Text skip, InputActionAsset input) { overlay = shade; line = story; hint = skip; actions = input; }
        private void Awake()
        {
            submit = actions != null ? actions.FindAction("UI/Submit") : null; cancel = actions != null ? actions.FindAction("UI/Cancel") : null;
            overlay.alpha = 0f; overlay.blocksRaycasts = false; overlay.gameObject.SetActive(false);
        }
        private void Update()
        {
            if (!Playing) return;
            if (submit != null && submit.WasPressedThisFrame()) skipLine = true;
            if (cancel != null && cancel.WasPressedThisFrame()) skipAll = true;
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) skipLine = true;
        }
        /// <summary>Shows the black screen immediately (before relocation hides the teleport).</summary>
        public void Cover() { overlay.gameObject.SetActive(true); overlay.alpha = 1f; overlay.blocksRaycasts = true; line.alpha = 0f; hint.text = Loc.Get("intro.skip"); Playing = true; }
        /// <summary>Plays every story line over the black screen.</summary>
        public IEnumerator PlayLines(float hold, float fade)
        {
            Cover(); skipAll = false;
            for (int i = 0; i < keys.Length && !skipAll; i++)
            {
                line.text = Loc.Get(keys[i]); skipLine = false;
                yield return FadeText(0f, 1f, fade);
                float until = Time.unscaledTime + hold;
                while (Time.unscaledTime < until && !skipLine && !skipAll) yield return null;
                skipLine = false;
                yield return FadeText(1f, 0f, fade * 0.6f);
            }
            line.alpha = 0f; hint.text = string.Empty;
        }
        /// <summary>Fades the black screen out to reveal the world.</summary>
        public IEnumerator Reveal(float fade)
        {
            for (float t = 0f; t < fade; t += Time.unscaledDeltaTime) { overlay.alpha = 1f - t / fade; yield return null; }
            overlay.alpha = 0f; overlay.blocksRaycasts = false; overlay.gameObject.SetActive(false); Playing = false;
        }
        private IEnumerator FadeText(float from, float to, float seconds)
        {
            for (float t = 0f; t < seconds && !skipAll; t += Time.unscaledDeltaTime) { line.alpha = Mathf.Lerp(from, to, t / seconds); yield return null; }
            line.alpha = to;
        }
    }
}
