using Abyss.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace Abyss.UI
{
    /// <summary>Title-screen background: a stationary cinematic shot of the layer the player chose (a menu option, remembered
    /// between sessions); it never changes by itself. Its blur feeds the paper panels.</summary>
    public sealed class MenuVideoBackdrop : MonoBehaviour
    {
        private const int BlitDown = 2, BlitUp = 3, BlitFade = 4;
        private static readonly int NextId = Shader.PropertyToID("_NextTex"), MixId = Shader.PropertyToID("_Mix");
        /// <summary>Allows decoding video in batch mode (interface captures only; automated tests stay silent).</summary>
        public static bool AllowInBatchMode;

        [Header("Generated bindings")]
        [SerializeField, Tooltip("Game flow: the videos play on the title screen only.")] private GameStateManager flow;
        [SerializeField, Tooltip("Full-screen video surface.")] private RawImage surface;
        [SerializeField, Tooltip("Darkening over the video, behind the panels.")] private Graphic vignette;
        [SerializeField, Tooltip("Name of the layer on screen.")] private TMP_Text caption;
        [SerializeField, Tooltip("Caption fade.")] private CanvasGroup captionGroup;
        [SerializeField, Tooltip("Scenic clips, in order.")] private VideoClip[] clips = System.Array.Empty<VideoClip>();
        [SerializeField, Tooltip("Localized layer name of each clip.")] private string[] captionKeys = System.Array.Empty<string>();
        [SerializeField, Tooltip("Blur and cross-fade shader.")] private Shader blurShader;
        [SerializeField, Tooltip("Menu button that picks the next backdrop.")] private Button selector;
        [SerializeField, Tooltip("Caption of that button.")] private TMP_Text selectorLabel;
        [Header("Timing")]
        [SerializeField, Tooltip("Slow-motion factor of the footage."), Range(0.25f, 1f)] private float playbackSpeed = 0.7f;
        [SerializeField, Tooltip("Cross-fade when the player picks another backdrop (s)."), Range(0.2f, 8f)] private float crossfade = 1.2f;
        [SerializeField, Tooltip("Width of the composed frame (px)."), Range(640, 1920)] private int width = 1280;
        [SerializeField, Tooltip("Height of the composed frame (px)."), Range(360, 1080)] private int height = 720;
        [SerializeField, Tooltip("Composition rate (frames per second)."), Range(10f, 60f)] private float composeRate = 30f;

        private VideoPlayer front, back;
        private RenderTexture frontTexture, backTexture, mixed, blurA, blurB;
        private Material material;
        private GameEvents events;
        private LocalizationService localization;
        private const string ChoiceKey = "abyss.menu.backdrop";
        private int index, pending = -1;
        private float mix, nextCompose;
        private bool playing, fading;

        /// <summary>Wires the generated backdrop; called by BatchSceneBuilder.</summary>
        public void Configure(GameStateManager state, RawImage view, Graphic shade, TMP_Text label, CanvasGroup labelGroup, VideoClip[] videos, string[] keys, Shader shader)
        { flow = state; surface = view; vignette = shade; caption = label; captionGroup = labelGroup; clips = videos ?? System.Array.Empty<VideoClip>(); captionKeys = keys ?? System.Array.Empty<string>(); blurShader = shader; }

        /// <summary>Wires the menu button that cycles the backdrop; called by BatchSceneBuilder.</summary>
        public void ConfigureSelector(Button button, TMP_Text label) { selector = button; selectorLabel = label; }

        /// <summary>Clip shown now (or being faded in).</summary>
        public int Selected => pending >= 0 ? pending : index;

        /// <summary>Shows the next layer's shot (the menu option); the choice is remembered.</summary>
        public void Next()
        {
            if (clips.Length == 0) return;
            int target = (Selected + 1) % clips.Length;
            PlayerPrefs.SetInt(ChoiceKey, target); PlayerPrefs.Save();
            if (!playing) index = target;
            else if (!fading && target != index) { pending = target; back.clip = clips[target]; back.Prepare(); }
            RefreshCaption();
        }

        private void OnEnable()
        {
            if (selector != null) selector.onClick.AddListener(Next);
            if (GameBootstrap.Instance != null)
            {
                events = GameBootstrap.Instance.Events; events.GameStateChanged += OnState;
                if (GameBootstrap.Instance.Services.TryGet(out localization)) localization.Changed += RefreshCaption;
            }
            Evaluate();
        }

        private void OnDisable()
        {
            if (selector != null) selector.onClick.RemoveListener(Next);
            if (events != null) events.GameStateChanged -= OnState;
            if (localization != null) localization.Changed -= RefreshCaption;
            Stop();
        }

        private void OnDestroy() => ReleaseTextures();
        private void OnState(GameState state) => Evaluate();

        private void Evaluate()
        {
            bool title = flow != null && flow.State == GameState.Menu && clips.Length > 0 && blurShader != null && (!Application.isBatchMode || AllowInBatchMode);
            if (title && !playing) Begin();
            else if (!title && playing) Stop();
            SetVisible(title);
        }

        private void SetVisible(bool value)
        {
            if (surface != null) surface.enabled = value;
            if (vignette != null) vignette.enabled = value;
            if (captionGroup != null) captionGroup.alpha = value ? captionGroup.alpha : 0f;
            if (selector != null) selector.gameObject.SetActive(value && clips.Length > 1); // only the title screen offers the choice
        }

        private void Begin()
        {
            EnsureTextures();
            front = EnsurePlayer(front, frontTexture); back = EnsurePlayer(back, backTexture);
            mix = 0f; fading = false; playing = true; pending = -1;
            index = Mathf.Clamp(PlayerPrefs.GetInt(ChoiceKey, Mathf.Min(5, clips.Length - 1)), 0, clips.Length - 1); // the Garden until the player picks
            front.clip = clips[index]; front.Play();
            surface.texture = mixed; UIGlass.LiveBlur = false;
            RefreshCaption();
        }

        private void Stop()
        {
            playing = false; fading = false;
            if (front != null) front.Stop();
            if (back != null) back.Stop();
            UIGlass.LiveBlur = true;
        }

        private VideoPlayer EnsurePlayer(VideoPlayer player, RenderTexture target)
        {
            if (player == null) player = gameObject.AddComponent<VideoPlayer>();
            player.playOnAwake = false; player.isLooping = true; player.audioOutputMode = VideoAudioOutputMode.None; player.skipOnDrop = true;
            player.renderMode = VideoRenderMode.RenderTexture; player.targetTexture = target; player.playbackSpeed = playbackSpeed;
            player.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
            return player;
        }

        private RenderTexture Target(int w, int h)
        {
            RenderTexture t = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "MenuVideo" };
            t.Create();
            return t;
        }

        private void EnsureTextures()
        {
            if (mixed != null) return;
            material = new Material(blurShader) { hideFlags = HideFlags.HideAndDontSave };
            frontTexture = Target(width, height); backTexture = Target(width, height); mixed = Target(width, height);
            blurA = Target(width / 3, height / 3); blurB = Target(width / 6, height / 6);
        }

        private void ReleaseTextures()
        {
            foreach (RenderTexture t in new[] { frontTexture, backTexture, mixed, blurA, blurB }) if (t != null) { t.Release(); Destroy(t); }
            frontTexture = backTexture = mixed = blurA = blurB = null;
            if (material != null) Destroy(material);
        }

        private void Update()
        {
            if (!playing || !front.isPrepared) return;
            float dt = Time.unscaledDeltaTime;
            if (!fading && pending >= 0 && back.isPrepared) { fading = true; mix = 0f; back.Play(); } // only a choice of the player changes the shot
            if (fading)
            {
                mix = Mathf.MoveTowards(mix, 1f, dt / crossfade);
                if (captionGroup != null) captionGroup.alpha = Mathf.Abs(mix * 2f - 1f);
                if (mix > 0.5f && caption != null && caption.text != Loc.Get(KeyOf(pending))) caption.text = Loc.Get(KeyOf(pending));
                if (mix >= 1f) Swap();
            }
            else if (captionGroup != null) captionGroup.alpha = Mathf.MoveTowards(captionGroup.alpha, 1f, dt);
            if (Time.unscaledTime >= nextCompose) { nextCompose = Time.unscaledTime + 1f / composeRate; Compose(); }
        }

        private void Swap()
        {
            front.Stop();
            (front, back) = (back, front); (frontTexture, backTexture) = (backTexture, frontTexture);
            index = pending; pending = -1; mix = 0f; fading = false;
            back.clip = null;
        }

        private void Compose()
        {
            material.SetTexture(NextId, backTexture); material.SetFloat(MixId, fading ? mix : 0f);
            Graphics.Blit(frontTexture, mixed, material, BlitFade);
            Graphics.Blit(mixed, blurA, material, BlitDown);
            Graphics.Blit(blurA, blurB, material, BlitDown);
            Graphics.Blit(blurB, blurA, material, BlitUp);
            UIGlass.Publish(blurA);
        }

        private string KeyOf(int clip) => clip < captionKeys.Length ? captionKeys[clip] : string.Empty;
        private void RefreshCaption()
        {
            if (clips.Length == 0) return;
            if (caption != null && !fading) caption.text = Loc.Get(KeyOf(index));
            if (selectorLabel != null) selectorLabel.text = string.Format(Loc.Get("menu.backdrop"), Loc.Get(KeyOf(Selected)));
        }
    }
}
