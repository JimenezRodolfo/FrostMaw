using Abyss.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Abyss.UI
{
    /// <summary>Blocking tutorial card: a looping clip of the action, the keys it uses and a short text. The game pauses and
    /// the card only closes with its own button (Cancel is ignored).</summary>
    public sealed class TutorialModal : UIScreen
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Screen stack.")] private UIManager manager;
        [SerializeField, Tooltip("Clip frame rate.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Optional full-screen backdrop.")] private GameObject backdrop;
        [SerializeField, Tooltip("Card title.")] private TMP_Text title;
        [SerializeField, Tooltip("Card text.")] private TMP_Text body;
        [SerializeField, Tooltip("Action clip.")] private Image picture;
        [SerializeField, Tooltip("The only way to close the card.")] private Button confirm;
        [SerializeField, Tooltip("Key cap roots.")] private GameObject[] caps = new GameObject[0];
        [SerializeField, Tooltip("Key cap letters.")] private TMP_Text[] capKeys = new TMP_Text[0];
        [SerializeField, Tooltip("Key cap captions.")] private TMP_Text[] capActions = new TMP_Text[0];
        [Header("Clips")]
        [SerializeField, Tooltip("Tutorial keys that have a clip.")] private string[] clipKeys = new string[0];
        [SerializeField, Tooltip("First frame of each clip.")] private int[] clipStart = new int[0];
        [SerializeField, Tooltip("Frame count of each clip.")] private int[] clipLength = new int[0];
        [SerializeField, Tooltip("All clip frames.")] private Sprite[] frames = new Sprite[0];
        private int clip = -1, shownFrame = -1;
        private float clock, resumeScale = 1f;
        private string key;

        /// <inheritdoc/>
        public override bool CanCancel => false;
        /// <summary>Raised when the explorer closes the card.</summary>
        public event System.Action Closed;

        /// <summary>Wires the generated card; called by BatchSceneBuilder.</summary>
        public void ConfigureCard(UIManager stack, GameBalanceSO tuning, GameObject veil, TMP_Text heading, TMP_Text text, Image clipImage, Button ok,
            GameObject[] keyRoots, TMP_Text[] keyLetters, TMP_Text[] keyCaptions)
        { manager = stack; balance = tuning; backdrop = veil; title = heading; body = text; picture = clipImage; confirm = ok; caps = keyRoots; capKeys = keyLetters; capActions = keyCaptions; }

        /// <summary>Stores the rendered clips; called by BatchSceneBuilder.</summary>
        public void ConfigureClips(string[] keys, int[] starts, int[] lengths, Sprite[] allFrames)
        { clipKeys = keys; clipStart = starts; clipLength = lengths; frames = allFrames; }

        /// <summary>Number of tutorials that have a clip.</summary>
        public int ClipCount => clipKeys.Length;

        /// <summary>Whether this tutorial is shown as a blocking card.</summary>
        public bool Has(string tutorial) => IndexOf(tutorial) >= 0;

        /// <summary>Opens the card for a tutorial; false when it has no clip or a card is already open.</summary>
        public bool Open(string tutorial)
        {
            int index = IndexOf(tutorial);
            if (index < 0 || IsOpen || manager == null) return false;
            clip = index; key = tutorial; manager.Push(this);
            return true;
        }

        private int IndexOf(string tutorial)
        {
            for (int i = 0; i < clipKeys.Length; i++) if (clipKeys[i] == tutorial) return i;
            return -1;
        }

        private void Awake()
        {
            if (confirm != null) confirm.onClick.AddListener(Close);
            if (backdrop != null) backdrop.SetActive(false);
        }

        private void Close() { if (IsOpen) manager.Pop(); }

        /// <inheritdoc/>
        protected override void OnOpen()
        {
            if (backdrop != null) backdrop.SetActive(true);
            resumeScale = Time.timeScale > 0f ? Time.timeScale : 1f; Time.timeScale = 0f;
            title.text = Loc.Get(key); body.text = Loc.Get(key + ".body");
            string[] pairs = Loc.Get(key + ".caps").Split('|');
            for (int i = 0; i < caps.Length; i++)
            {
                bool used = i < pairs.Length && pairs[i].Length > 0;
                caps[i].SetActive(used);
                if (!used) continue;
                int split = pairs[i].IndexOf('=');
                capKeys[i].text = split >= 0 ? pairs[i].Substring(0, split) : pairs[i];
                capActions[i].text = split >= 0 ? pairs[i].Substring(split + 1) : string.Empty;
            }
            clock = 0f; shownFrame = -1; ShowFrame(0);
        }

        /// <inheritdoc/>
        protected override void OnClose()
        {
            if (backdrop != null) backdrop.SetActive(false);
            Time.timeScale = resumeScale; clip = -1;
            Closed?.Invoke();
        }

        private void Update()
        {
            if (!IsOpen || clip < 0) return;
            clock += Time.unscaledDeltaTime;
            int length = Mathf.Max(1, clipLength[clip]);
            ShowFrame((int)(clock * balance.TutorialClipFps) % length);
        }

        private void ShowFrame(int frame)
        {
            if (frame == shownFrame || clip < 0 || picture == null) return;
            shownFrame = frame;
            int index = clipStart[clip] + frame;
            if ((uint)index < frames.Length) picture.sprite = frames[index];
        }
    }
}
