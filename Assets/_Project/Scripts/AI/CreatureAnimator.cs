using Abyss.Core;
using UnityEngine;
namespace Abyss.AI
{
    /// <summary>Drives a creature's Animator from its existing AI (no behaviour changes): wildlife FSM states or blind
    /// hunter states pick the looping base clip (Idle/Walk/Run/Alert/Windup by state and measured ground speed); attacks,
    /// hits (health drops) and death play as one-shots. Survives the model being hidden during ambush concealment.</summary>
    public sealed class CreatureAnimator : MonoBehaviour
    {
        private static readonly int Idle = Animator.StringToHash("Idle"), Walk = Animator.StringToHash("Walk"), Run = Animator.StringToHash("Run");
        private static readonly int Alert = Animator.StringToHash("Alert"), Attack = Animator.StringToHash("Attack"), Hit = Animator.StringToHash("Hit");
        private static readonly int Death = Animator.StringToHash("Death"), Windup = Animator.StringToHash("Windup");
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Creature model animator.")] private Animator animator;
        [SerializeField, Tooltip("Wildlife brain (layers 1-5), or null.")] private WildlifeFSM wildlife;
        [SerializeField, Tooltip("Blind hunter / Guardian brain (layer 6), or null.")] private BlindVibrationAI blind;
        [SerializeField, Tooltip("One-shot lengths: Attack, Hit, Death (s).")] private float[] durations = { 0.75f, 0.4f, 1.2f };
        [SerializeField, Tooltip("Whether the controller has a Windup loop.")] private bool hasWindup;
        [SerializeField, Tooltip("Death ragdoll baked on the creature rig (optional).")] private RagdollRig ragdoll;
        [SerializeField, Tooltip("Colossus brain (layers 1-5), or null.")] private TitanAI titan;
        [SerializeField, Tooltip("Ground speed covered by one Walk / Run cycle at 1x (m/s); 0 = no speed sync.")] private Vector2 cycleSpeeds;
        [Header("Tuning")]
        [SerializeField, Tooltip("Ground speed above which the walk/run cycle plays (m/s)."), Range(0.01f, 2f)] private float moveThreshold = 0.2f;
        [SerializeField, Tooltip("Base-state cross-fade (s)."), Range(0f, 0.5f)] private float crossFade = 0.18f;
        [SerializeField, Tooltip("Seconds between idle look-around fidgets (min, max).")] private Vector2 fidgetInterval = new Vector2(5f, 11f);
        [SerializeField, Tooltip("Seconds a look-around fidget lasts."), Range(0.3f, 4f)] private float fidgetSeconds = 1.4f;
        [SerializeField, Tooltip("Per-creature playback speed variance (+/-)."), Range(0f, 0.3f)] private float tempoVariance = 0.08f;
        private float nextFidget, fidgetUntil, tempo = 1f;
        private int current;
        private float oneShotUntil, lastHealth, speed, limpAt;
        private Vector3 lastPosition, velocity;
        private bool deathPlayed;
        private BlindState lastBlind;
        private TitanState lastTitan;

        /// <summary>Hash of the state last requested (tests and validation).</summary>
        public int CurrentState => current;

        /// <summary>Wires the generated model; called by BatchSceneBuilder.</summary>
        public void Configure(Animator target, WildlifeFSM fauna, BlindVibrationAI hunter, float[] oneShotSeconds, bool windup)
        { animator = target; wildlife = fauna; blind = hunter; durations = oneShotSeconds; hasWindup = windup; }

        /// <summary>Wires the death ragdoll; called by BatchSceneBuilder.</summary>
        public void ConfigureRagdoll(RagdollRig rig) => ragdoll = rig;

        /// <summary>Wires a colossus brain; called by BatchSceneBuilder.</summary>
        public void ConfigureTitan(TitanAI brain) => titan = brain;

        /// <summary>Sets the authored Walk/Run ground speeds so playback matches real movement (no foot sliding).</summary>
        public void ConfigureCycleSpeeds(float walk, float run) => cycleSpeeds = new Vector2(walk, run);

        /// <summary>The creature's ragdoll, or null.</summary>
        public RagdollRig Ragdoll => ragdoll;

        private void OnEnable()
        {
            if (wildlife != null) wildlife.Attacked += OnAttack;
            lastPosition = transform.position; lastHealth = Health; current = 0;
            tempo = 1f + Random.Range(-tempoVariance, tempoVariance); nextFidget = Time.time + Random.Range(fidgetInterval.x, fidgetInterval.y);
            if (animator != null && animator.isActiveAndEnabled) animator.Play(Idle, 0, Random.value); // herds never move in lockstep
        }

        private void OnDisable() { if (wildlife != null) wildlife.Attacked -= OnAttack; }

        private float Health => wildlife != null ? wildlife.Health : blind != null ? blind.Health : titan != null ? titan.Health : 0f;
        private bool Alive => wildlife != null ? wildlife.IsAlive : blind != null ? blind.IsAlive : titan != null && titan.IsAlive;

        private void OnAttack() { if (Alive) PlayOneShot(Attack, durations[0]); }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (animator == null || dt <= 0f) return;
            Vector3 position = transform.position, travel = position - lastPosition; travel.y = 0f; lastPosition = position;
            float blend = 1f - Mathf.Exp(-10f * dt);
            speed = Mathf.Lerp(speed, travel.magnitude / dt, blend); velocity = Vector3.Lerp(velocity, travel / dt, blend);
            if (!Alive)
            {
                if (!deathPlayed)
                {
                    deathPlayed = true; PlayOneShot(Death, durations[2]);
                    GameBalanceSO balance = GameBootstrap.Instance != null ? GameBootstrap.Instance.Balance : null;
                    limpAt = Time.time + (balance != null ? balance.CreatureRagdollDelay : 0.14f); // short stagger, then physics
                }
                if (limpAt > 0f && Time.time >= limpAt) { limpAt = 0f; GoLimp(); }
                return;
            }
            if (deathPlayed && ragdoll != null) ragdoll.Deactivate();
            deathPlayed = false; limpAt = 0f;
            if (!animator.isActiveAndEnabled) { current = 0; return; } // concealed ambusher: re-sync when the model returns
            float health = Health;
            bool committed = titan != null && titan.State == TitanState.Windup; // a colossus never flinches out of its slam
            if (health < lastHealth - 0.01f && Time.time >= oneShotUntil && !committed) PlayOneShot(Hit, durations[1]);
            lastHealth = health;
            if (blind != null)
            {
                BlindState state = blind.State;
                if (lastBlind == BlindState.Windup && state == BlindState.Recovering) PlayOneShot(Attack, durations[0]); // the committed slam lands
                lastBlind = state;
            }
            if (titan != null)
            {
                TitanState state = titan.State;
                if (lastTitan == TitanState.Windup && state == TitanState.Recover) PlayOneShot(Attack, durations[0]); // the slam lands
                lastTitan = state;
            }
            if (Time.time < oneShotUntil - 0.08f) { animator.speed = 1f; return; } // the base state blends in over the clip's tail
            int desired = DesiredBase();
            if (desired != current)
            {
                GameBalanceSO tuning = GameBootstrap.Instance != null ? GameBootstrap.Instance.Balance : null;
                animator.CrossFadeInFixedTime(desired, tuning != null ? tuning.CreatureCrossFade : crossFade, 0); current = desired; // softer gait changes
            }
            float cycle = current == Walk ? cycleSpeeds.x : current == Run ? cycleSpeeds.y : 0f;
            animator.speed = (cycle > 0.01f ? Mathf.Clamp(speed / cycle, 0.6f, 1.8f) : 1f) * tempo; // stride matches ground speed
        }

        private int DesiredBase()
        {
            bool moving = speed > moveThreshold;
            if (wildlife != null)
            {
                switch (wildlife.State)
                {
                    case WildlifeState.Chase:
                    case WildlifeState.Flee: return moving ? Run : Alert;
                    case WildlifeState.Alert:
                    case WildlifeState.Attack: return Alert;
                    default:
                        if (moving) return Walk;
                        if (Time.time >= nextFidget) { fidgetUntil = Time.time + fidgetSeconds; nextFidget = fidgetUntil + Random.Range(fidgetInterval.x, fidgetInterval.y); }
                        return Time.time < fidgetUntil ? Alert : Idle; // sniffs the air / looks around now and then
                }
            }
            if (titan != null)
            {
                switch (titan.State)
                {
                    case TitanState.Roam: return moving ? Walk : Idle;
                    case TitanState.Chase: return moving ? Run : Alert;
                    case TitanState.Windup: return hasWindup ? Windup : Alert;
                    case TitanState.Alert: return Alert;
                    default: return Idle;
                }
            }
            if (blind == null) return Idle;
            switch (blind.State)
            {
                case BlindState.Windup: return hasWindup ? Windup : Alert;
                case BlindState.Investigating: return moving ? Walk : Alert;
                default: return Idle;
            }
        }

        private void GoLimp()
        {
            if (ragdoll == null || ragdoll.IsActive || ragdoll.Root == null || !ragdoll.isActiveAndEnabled) return;
            Vector3 centre = ragdoll.Root.worldCenterOfMass;
            Vector3 origin = wildlife != null ? wildlife.LastHitOrigin : blind != null ? blind.LastHitOrigin : titan != null ? titan.LastHitOrigin : centre;
            Vector3 away = centre - origin; away.y = 0f;
            if (away.sqrMagnitude < 1e-4f) away = transform.forward;
            GameBalanceSO balance = GameBootstrap.Instance != null ? GameBootstrap.Instance.Balance : null;
            float impulse = balance != null ? balance.CreatureDeathImpulse : 2.6f;
            ragdoll.Activate(velocity, (away.normalized + Vector3.up * 0.4f).normalized * impulse, origin);
        }

        private void PlayOneShot(int state, float seconds)
        {
            if (animator == null || !animator.isActiveAndEnabled) return;
            animator.speed = 1f; animator.CrossFadeInFixedTime(state, 0.06f, 0, 0f);
            current = state; oneShotUntil = Time.time + seconds;
        }
    }
}
