using Abyss.Core;
using UnityEngine;

namespace Abyss.UI
{
    /// <summary>Adaptive music (title + one loop per layer, crossfaded on change) and event-driven 2D feedback sounds,
    /// scaled by the Music / Effects settings. Master volume is applied by SettingsService on the AudioListener.</summary>
    [DisallowMultipleComponent]
    public sealed class AudioDirector : MonoBehaviour
    {
        /// <summary>Feedback cues played as 2D one-shots.</summary>
        public enum Cue { Click, Confirm, Back, QuestAccepted, QuestCompleted, LevelUp, Tutorial, Pickup, Relic, Coins, CampFounded, QuestReady }

        [Header("Generated bindings")]
        [SerializeField, Tooltip("Persisted volumes.")] private SettingsService settings;
        [SerializeField, Tooltip("Tutorial card (pop-up cue).")] private TutorialDirector tutorials;
        [SerializeField, Tooltip("Two music voices used for crossfades.")] private AudioSource musicA, musicB;
        [SerializeField, Tooltip("One-shot voice for feedback cues.")] private AudioSource effects;
        [Header("Clips")]
        [SerializeField, Tooltip("Title screen music.")] private AudioClip titleMusic;
        [SerializeField, Tooltip("Music per layer id 0..6.")] private AudioClip[] layerMusic = new AudioClip[7];
        [SerializeField, Tooltip("Clips in Cue order.")] private AudioClip[] cues = new AudioClip[12];
        [Header("Mix")]
        [SerializeField, Tooltip("Music level under the Music setting."), Range(0f, 1f)] private float musicLevel = 0.55f;
        [SerializeField, Tooltip("Cue level under the Effects setting."), Range(0f, 1f)] private float cueLevel = 0.8f;
        [SerializeField, Tooltip("Crossfade length (s, unscaled)."), Range(0.2f, 8f)] private float crossfade = 3f;
        [SerializeField, Tooltip("Silence between two plays of the same layer loop (s)."), Range(0f, 60f)] private float loopGap = 12f;

        private GameEvents events;
        private IAbyssWorldState world;
        private GameStateManager flow;
        private AudioSource active, fading;
        private AudioClip wanted;
        private float fade = 1f, gapUntil;
        private bool wasPlaying;

        /// <summary>Wires the generated sources, clips and services.</summary>
        public void Configure(SettingsService volumes, TutorialDirector cards, AudioSource voiceA, AudioSource voiceB, AudioSource oneShots, AudioClip title, AudioClip[] layers, AudioClip[] cueClips)
        { settings = volumes; tutorials = cards; musicA = voiceA; musicB = voiceB; effects = oneShots; titleMusic = title; layerMusic = layers; cues = cueClips; }

        private void Awake()
        {
            events = GameBootstrap.Instance.Events; GameBootstrap.Instance.Services.Register(this);
            active = musicA; fading = musicB;
        }
        private void OnDestroy() { if (GameBootstrap.Instance != null) GameBootstrap.Instance.Services.Unregister(this); }
        private void OnEnable()
        {
            events.Notification += OnNotification; events.LevelGained += OnLevel; events.RelicExtracted += OnRelic; events.ItemPickedUp += OnPickup;
            events.RelicSold += OnSold; events.ResourceSold += OnSold; events.CampFounded += OnCamp;
            if (tutorials != null) tutorials.Shown += OnTutorial;
        }
        private void OnDisable()
        {
            events.Notification -= OnNotification; events.LevelGained -= OnLevel; events.RelicExtracted -= OnRelic; events.ItemPickedUp -= OnPickup;
            events.RelicSold -= OnSold; events.ResourceSold -= OnSold; events.CampFounded -= OnCamp;
            if (tutorials != null) tutorials.Shown -= OnTutorial;
        }

        /// <summary>Plays a feedback cue at the Effects volume.</summary>
        public void Play(Cue cue)
        {
            int i = (int)cue;
            if (effects == null || cues == null || i >= cues.Length || cues[i] == null) return;
            effects.PlayOneShot(cues[i], cueLevel * Volume(SettingsService.Channel.Effects));
        }

        private float Volume(SettingsService.Channel channel) => settings != null ? settings.GetVolume(channel) : 1f;
        private void OnNotification(string key)
        {
            switch (key)
            {
                case "quest.accepted": Play(Cue.QuestAccepted); break;
                case "quest.completed": Play(Cue.QuestCompleted); break;
                case "quest.ready": case "quest.new_available": Play(Cue.QuestReady); break;
            }
        }
        private void OnLevel(int level) => Play(Cue.LevelUp);
        private void OnRelic(string id) => Play(Cue.Relic);
        private void OnPickup(ItemPickup pickup) => Play(Cue.Pickup);
        private void OnSold(string id, int units, int coins) => Play(Cue.Coins);
        private void OnCamp(string id) => Play(Cue.CampFounded);
        private void OnTutorial() => Play(Cue.Tutorial);

        private void Update()
        {
            if (world == null) GameBootstrap.Instance.Services.TryGet(out world);
            if (flow == null) GameBootstrap.Instance.Services.TryGet(out flow);
            AudioClip target = Choose();
            float now = Time.unscaledTime, dt = Time.unscaledDeltaTime;
            if (target != wanted) { wanted = target; Swap(); }
            else if (wanted != null && !active.isPlaying)
            {
                if (wasPlaying) gapUntil = now + loopGap; // the loop ended: breathe before the next play
                else if (now >= gapUntil) active.Play();
            }
            wasPlaying = active.isPlaying;
            fade = Mathf.MoveTowards(fade, 1f, dt / crossfade);
            float level = musicLevel * Volume(SettingsService.Channel.Music);
            active.volume = level * fade; fading.volume = level * (1f - fade);
            if (fade >= 1f && fading.isPlaying) fading.Stop();
        }

        private AudioClip Choose()
        {
            if (flow == null) return titleMusic;
            GameState state = flow.State;
            if (state == GameState.Menu || state == GameState.Ending || state == GameState.Boot) return titleMusic;
            if (world == null || !world.IsReady) return wanted;
            int layer = world.State.LayerId;
            return layerMusic != null && layer >= 0 && layer < layerMusic.Length ? layerMusic[layer] : null;
        }

        private void Swap()
        {
            AudioSource previous = active; active = fading; fading = previous;
            fade = 0f; gapUntil = 0f;
            active.clip = wanted; active.loop = false; active.volume = 0f;
            if (wanted != null) active.Play();
            wasPlaying = active.isPlaying;
        }
    }
}
