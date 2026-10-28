using UnityEngine;

namespace Abyss.Core
{
    /// <summary>Owns the single active session and its lightweight services.</summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class GameBootstrap : MonoBehaviour
    {
        [Header("Session")]
        [SerializeField, Tooltip("Central balance asset.")] private GameBalanceSO balance;
        /// <summary>Current session holder.</summary>
        public static GameBootstrap Instance { get; private set; }
        /// <summary>Session services.</summary>
        public GameServices Services { get; private set; }
        /// <summary>Session events.</summary>
        public GameEvents Events { get; private set; }
        /// <summary>Current tuning data.</summary>
        public GameBalanceSO Balance => balance;
        /// <summary>Assigns generated tuning data before play.</summary>
        public void Configure(GameBalanceSO value) => balance = value;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession() => Instance = null;
        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            Services = new GameServices();
            Events = new GameEvents();
            Services.Register(Events);
            if (balance != null) Services.Register(balance);
        }
        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
