using System;
using UnityEngine;
namespace Abyss.Core
{
    /// <summary>Session flow states shared by gameplay and presentation.</summary>
    public enum GameState { Boot, Menu, Playing, Paused, Dead, Ending }
    public sealed partial class GameEvents
    {
        /// <summary>Raised after a session flow transition.</summary>
        public event Action<GameState> GameStateChanged;
        /// <summary>Requests pause when Cancel is pressed without an open menu.</summary>
        public event Action PauseRequested;
        /// <summary>Publishes the committed flow state.</summary>
        public void RaiseGameStateChanged(GameState value) => GameStateChanged?.Invoke(value);
        /// <summary>Requests the gameplay pause screen.</summary>
        public void RaisePauseRequested() => PauseRequested?.Invoke();
    }
    /// <summary>Owns session flow and scaled-time suspension without depending on presentation.</summary>
    [DefaultExecutionOrder(-800)]
    public sealed class GameStateManager : MonoBehaviour
    {
        private GameEvents events;
        private float previousTime;
        /// <summary>Current session flow state.</summary>
        public GameState State { get; private set; } = GameState.Boot;
        private void Awake() { previousTime = Time.timeScale; events = GameBootstrap.Instance.Events; GameBootstrap.Instance.Services.Register(this); }
        private void OnEnable() { events.PlayerDied += Die; events.PlayerRevived += Revive; events.PauseRequested += Pause; }
        private void Start() { if (State == GameState.Boot) ShowMenu(); }
        private void OnDisable()
        {
            if (events == null) return;
            events.PlayerDied -= Die; events.PlayerRevived -= Revive; events.PauseRequested -= Pause;
            GameBootstrap.Instance?.Services.Unregister(this); Time.timeScale = previousTime;
        }
        private void Set(GameState next)
        { if (State == next) return; State = next; Time.timeScale = next == GameState.Menu || next == GameState.Paused || next == GameState.Ending ? 0f : 1f; events.RaiseGameStateChanged(next); }
        /// <summary>Starts or resumes the current live expedition without replacing its state.</summary>
        public void BeginPlaying() { if (State == GameState.Menu || State == GameState.Boot || State == GameState.Paused) Set(GameState.Playing); }
        /// <summary>Pauses a currently playing expedition.</summary>
        public void Pause() { if (State == GameState.Playing) Set(GameState.Paused); }
        /// <summary>Returns a live expedition to its main menu without deleting its state or save.</summary>
        public void ShowMenu() { if (State != GameState.Dead) Set(GameState.Menu); }
        /// <summary>Commits victory and suspends gameplay for the unscaled ending sequence.</summary>
        public void BeginEnding() { if (State == GameState.Playing) Set(GameState.Ending); }
        private void Die() { if (State != GameState.Ending) Set(GameState.Dead); }
        private void Revive() { if (State == GameState.Dead) Set(GameState.Playing); }
    }
}
