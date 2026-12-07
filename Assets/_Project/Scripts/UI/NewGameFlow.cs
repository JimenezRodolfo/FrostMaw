using System.Collections;
using Abyss.Core;
using Abyss.Systems;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
namespace Abyss.UI
{
    /// <summary>Starts a new expedition: reloads a played scene if needed, fixes the difficulty, tells the intro over a black
    /// screen, drops the rookie at the shallow Layer 1 camp and opens the first tutorial. Also ends Extreme runs.</summary>
    public sealed class NewGameFlow : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Intro timings and tutorial camp.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Session flow.")] private GameStateManager flow;
        [SerializeField, Tooltip("Camps, saves and relocation.")] private ExpeditionController expedition;
        [SerializeField, Tooltip("Difficulty, experience and quests.")] private CampaignController campaign;
        [SerializeField, Tooltip("Black screen story.")] private IntroSequence intro;
        [SerializeField, Tooltip("Screen stack.")] private UIManager manager;
        private GameEvents events;
        private IAbyssWorldState world;
        private bool running;
        /// <summary>Whether the intro sequence is running.</summary>
        public bool Running => running;
        /// <summary>Wires the generated flow.</summary>
        public void Configure(GameBalanceSO tuning, GameStateManager state, ExpeditionController session, CampaignController progression, IntroSequence story, UIManager stack)
        { balance = tuning; flow = state; expedition = session; campaign = progression; intro = story; manager = stack; }
        private void Awake() => events = GameBootstrap.Instance.Events;
        private void OnEnable() => events.GameStateChanged += OnState;
        private void OnDisable() { if (events != null) events.GameStateChanged -= OnState; }
        private void OnState(GameState state) { if (state == GameState.Playing) SessionLaunch.SessionDirty = true; }
        private void Start()
        {
            GameBootstrap.Instance.Services.TryGet(out world);
            if (SessionLaunch.NewGamePending)
            {
                SessionLaunch.NewGamePending = false;
                StartCoroutine(Run(SessionLaunch.PendingDifficulty, SessionLaunch.PendingExtreme));
            }
            SessionLaunch.ReturnToTitle = false;
        }
        /// <summary>Begins a new expedition with a difficulty that can never change afterwards.</summary>
        public void StartNewExpedition(Difficulty difficulty, bool extreme)
        {
            if (running) return;
            if (SessionLaunch.SessionDirty) { Reload(difficulty, extreme); return; }
            StartCoroutine(Run(difficulty, extreme));
        }
        /// <summary>Ends an Extreme expedition: the save is already gone, the scene restarts on the title screen.</summary>
        public void EndExtremeRun()
        {
            expedition.DeleteSave(); SessionLaunch.ReturnToTitle = true; SessionLaunch.SessionDirty = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().path);
        }
        private static void Reload(Difficulty difficulty, bool extreme)
        {
            SessionLaunch.NewGamePending = true; SessionLaunch.PendingDifficulty = difficulty; SessionLaunch.PendingExtreme = extreme; SessionLaunch.SessionDirty = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().path);
        }
        private IEnumerator Run(Difficulty difficulty, bool extreme)
        {
            running = true; manager.CloseAll(); intro.Cover();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            campaign.BeginNew(difficulty, extreme); expedition.BeginNewProfile();
            int camp = Mathf.Clamp(balance.TutorialStartCamp, 0, expedition.CampCount - 1);
            expedition.FoundCampSilently(camp); expedition.RelocatePlayer(expedition.GetCamp(camp).SpawnPosition); // streaming starts under the black screen
            yield return intro.PlayLines(balance.IntroLineSeconds, balance.IntroFadeSeconds);
            while (world != null && !world.IsReady) yield return null;
            flow.BeginPlaying(); campaign.IntroDone = true;
            yield return null; yield return null;
            expedition.ForceSave();
            yield return intro.Reveal(balance.IntroFadeSeconds);
            events.RaiseTutorialRequested("tutorial.move"); events.RaiseTutorialRequested("tutorial.quest");
            running = false;
        }
    }
}
