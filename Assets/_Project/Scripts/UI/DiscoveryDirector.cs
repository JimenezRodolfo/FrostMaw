using System;
using Abyss.Core;
using Abyss.Systems;
using TMPro;
using UnityEngine;

namespace Abyss.UI
{
    /// <summary>BotW-style arrival pop-ups: when the explorer actually reaches a named place (the village, a camp) its title
    /// fades in at the top of the screen, and the place's tutorial card (Hub tour stop, camp help) is queued the first time.
    /// Places are checked by horizontal radius plus a height band, so standing on the cliff under the village does not count.
    /// Allocation-free polling.</summary>
    public sealed class DiscoveryDirector : MonoBehaviour
    {
        /// <summary>A place that triggers on arrival.</summary>
        [Serializable]
        public struct Place
        {
            [Tooltip("Title key (empty: no title, tutorial card only).")] public string nameKey;
            [Tooltip("Subtitle key under the title.")] public string subtitleKey;
            [Tooltip("Tutorial card queued on first arrival (empty: none).")] public string tutorialKey;
            [Tooltip("Optional moving anchor (an NPC); overrides Position.")] public Transform anchor;
            [Tooltip("World position when no anchor is set.")] public Vector3 position;
            [Tooltip("Horizontal arrival radius (m).")] public float radius;
            [Tooltip("Vertical band above/below the place that still counts (m).")] public float height;
        }

        [Header("Generated bindings")]
        [SerializeField, Tooltip("Intro state and saved discovery flags.")] private CampaignController campaign;
        [SerializeField, Tooltip("Explorer whose position is tested.")] private Transform player;
        [SerializeField, Tooltip("Tutorial cards.")] private TutorialDirector tutorials;
        [SerializeField, Tooltip("Title card group.")] private CanvasGroup card;
        [SerializeField, Tooltip("Place title and subtitle.")] private TMP_Text title, subtitle;
        [SerializeField, Tooltip("Places checked on arrival.")] private Place[] places = Array.Empty<Place>();
        [Header("Tuning")]
        [SerializeField, Tooltip("Seconds between position checks."), Range(0.05f, 1f)] private float pollInterval = 0.25f;
        [SerializeField, Tooltip("Seconds the title stays fully visible."), Range(1f, 10f)] private float titleSeconds = 3.5f;
        [SerializeField, Tooltip("Title fade speed (alpha per second)."), Range(0.5f, 8f)] private float fadeSpeed = 1.6f;
        [SerializeField, Tooltip("Leaving needs this multiple of the radius/band (no flicker on the edge)."), Range(1f, 2f)] private float exitMargin = 1.3f;
        [SerializeField, Tooltip("Minimum seconds before the same title shows again."), Range(0f, 600f)] private float repeatCooldown = 120f;
        [SerializeField, Tooltip("Gap after a title before the next one may show (s)."), Range(0f, 5f)] private float titleGap = 1f;

        private bool[] inside;
        private float[] lastTitle;
        private float poll, titleUntil;
        private AudioDirector audioDirector;

        /// <summary>Wires the generated title card and places.</summary>
        public void Configure(CampaignController progression, Transform explorer, TutorialDirector cards, CanvasGroup group, TMP_Text heading, TMP_Text caption, Place[] arrivals)
        { campaign = progression; player = explorer; tutorials = cards; card = group; title = heading; subtitle = caption; places = arrivals; }

        private void Awake()
        {
            inside = new bool[places.Length]; lastTitle = new float[places.Length];
            for (int i = 0; i < lastTitle.Length; i++) lastTitle[i] = float.NegativeInfinity;
            if (card != null) card.alpha = 0f;
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            if (card != null) card.alpha = Mathf.MoveTowards(card.alpha, now < titleUntil && Time.timeScale > 0f ? 1f : 0f, Time.unscaledDeltaTime * fadeSpeed);
            if (now < poll || Time.timeScale <= 0f || player == null || campaign == null || !campaign.IntroDone) return;
            poll = now + pollInterval;
            Vector3 at = player.position;
            for (int i = 0; i < places.Length; i++)
            {
                Vector3 centre = places[i].anchor != null ? places[i].anchor.position : places[i].position;
                float dx = at.x - centre.x, dz = at.z - centre.z, dy = Mathf.Abs(at.y - centre.y);
                float flat = dx * dx + dz * dz, r = places[i].radius, h = places[i].height;
                if (!inside[i])
                {
                    if (flat <= r * r && dy <= h && Enter(i, now)) inside[i] = true;
                }
                else if (flat > r * r * exitMargin * exitMargin || dy > h * exitMargin) inside[i] = false;
            }
        }

        /// <summary>Shows the place's title (unless shown recently) and queues its tutorial. Returns false to retry later
        /// when another title is still on screen.</summary>
        private bool Enter(int i, float now)
        {
            Place place = places[i];
            if (!string.IsNullOrEmpty(place.nameKey) && now - lastTitle[i] >= repeatCooldown)
            {
                if (now < titleUntil + titleGap) return false; // one title at a time
                lastTitle[i] = now; titleUntil = now + titleSeconds;
                title.text = Loc.Get(place.nameKey);
                subtitle.text = string.IsNullOrEmpty(place.subtitleKey) ? string.Empty : Loc.Get(place.subtitleKey);
                bool first = campaign.MarkTutorial("discover." + place.nameKey);
                if (first && (audioDirector != null || (GameBootstrap.Instance != null && GameBootstrap.Instance.Services.TryGet(out audioDirector))))
                    audioDirector.Play(AudioDirector.Cue.QuestReady);
            }
            if (!string.IsNullOrEmpty(place.tutorialKey) && tutorials != null) tutorials.Request(place.tutorialKey);
            return true;
        }
    }
}
