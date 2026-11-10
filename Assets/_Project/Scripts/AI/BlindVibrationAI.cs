using Abyss.Core;
using Abyss.Systems;
using UnityEngine;
namespace Abyss.AI
{
    /// <summary>Blind behavior driven exclusively by audible events and fixed last-heard positions.</summary>
    public enum BlindState { Idle, Investigating, Windup, Recovering, Dead }
    /// <summary>Bounded vibration-only hunter; player position is read solely to resolve an already telegraphed impact.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class BlindVibrationAI : MonoBehaviour, IDamageable
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Shared behavior tuning.")] protected GameBalanceSO balance;
        [SerializeField, Tooltip("Potential impact recipient; never used as a navigation target.")] private VitalsComponent player;
        [SerializeField, Tooltip("Visible body.")] private GameObject model;
        [SerializeField, Tooltip("Health marker.")] private GameObject marker;
        [SerializeField, Tooltip("Prebuilt attack telegraph.")] private GameObject telegraph;
        [SerializeField, Tooltip("Finite corpse resources.")] private ExtractableNode[] loot;
        [SerializeField, Tooltip("Center of its bounded arena.")] private Vector3 arenaCenter;
        [SerializeField, Tooltip("Arena half width."), Min(1f)] private float arenaHalfSize = 6f;
        protected CharacterController capsule;
        private GameEvents events;
        private IAbyssWorldState world;
        private GameStateManager flow;
        private Vector3 heard, strikePoint;
        private float memory, timer, health, strikeRange, strikeDamage;
        private bool activeEncounter;
        /// <summary>Maximum health defined by shared balance.</summary>
        public virtual float MaximumHealth => balance.BlindHealth;
        /// <summary>Current pursuit speed.</summary>
        protected virtual float Speed => balance.BlindSpeed;
        /// <summary>Damage of the next impact.</summary>
        protected virtual float Damage => balance.BlindDamage;
        /// <summary>Telegraph duration before impact.</summary>
        protected virtual float Windup => balance.BlindWindup;
        /// <summary>Impact and approach radius.</summary>
        protected virtual float AttackRange => balance.WildlifeAttackRange;
        /// <summary>Whether this creature must avoid the open central shaft.</summary>
        protected virtual bool AvoidShaft => false;
        /// <summary>Current allocation-free state.</summary>
        public BlindState State { get; private set; }
        /// <summary>Most recent audible location, independent of later player movement.</summary>
        public Vector3 LastHeardPosition => heard;
        /// <summary>Whether this live hunter is currently resident.</summary>
        public bool EncounterActive => activeEncounter;
        /// <summary>Whether health remains.</summary>
        public bool IsAlive => health > 0f;
        /// <summary>World origin of the last hit taken (death ragdoll direction).</summary>
        public Vector3 LastHitOrigin { get; private set; }
        /// <summary>Remaining health.</summary>
        public float Health => health;
        /// <summary>Blind fauna qualify for fauna-specific melee skills.</summary>
        public bool IsWildlife => true;
        /// <summary>Center used by combat traces.</summary>
        public Vector3 HitPosition => transform.position + Vector3.up * (capsule != null ? capsule.height * 0.5f : 1f);
        /// <summary>Facing used for stealth execution checks.</summary>
        public Vector3 Forward => transform.forward;
        /// <summary>Awareness exists only while a heard position remains in memory.</summary>
        public bool IsAwareOf(Transform target) => activeEncounter && IsAlive && memory > 0f;
        /// <summary>Wires all prebuilt behavior, collision, presentation and finite loot.</summary>
        public void Configure(GameBalanceSO tuning, VitalsComponent recipient, GameObject body, GameObject healthMarker, GameObject warning, ExtractableNode[] drops, Vector3 center, float halfSize)
        { balance = tuning; player = recipient; model = body; marker = healthMarker; telegraph = warning; loot = drops; arenaCenter = center; arenaHalfSize = halfSize; }
        protected virtual void Awake() { capsule = GetComponent<CharacterController>(); events = GameBootstrap.Instance.Events; health = MaximumHealth; }
        private void OnEnable() { events.VibrationEmitted += Hear; }
        private void Start()
        { GameServices s = GameBootstrap.Instance.Services; s.TryGet(out world); s.TryGet(out flow); SetEncounterActive(false); }
        private void OnDisable() { if (events != null) events.VibrationEmitted -= Hear; }
        private void Update()
        {
            bool resident = world != null && world.IsReady && world.State.LayerId == 6 && Mathf.Abs(player.transform.position.y - arenaCenter.y) <= balance.EncounterVerticalWindow;
            if (resident != activeEncounter) SetEncounterActive(resident);
            Simulate(Time.deltaTime);
        }
        /// <summary>Gates distant collision and loot without resetting health, death or extraction charges.</summary>
        public void SetEncounterActive(bool value)
        {
            activeEncounter = value; capsule.enabled = value && IsAlive; model.SetActive(value); marker.SetActive(value && IsAlive);
            telegraph.SetActive(value && IsAlive && State == BlindState.Windup);
            for (int i = 0; i < loot.Length; i++) loot[i].SetWorldVisible(value && !IsAlive);
            if (!value) { memory = 0f; timer = 0f; if (IsAlive) State = BlindState.Idle; }
        }
        private void Hear(Vector3 origin, float radius)
        {
            if (!activeEncounter || !IsAlive || player.IsDead || Time.timeScale <= 0f || (flow != null && flow.State != GameState.Playing)
                || !float.IsFinite(radius) || radius <= 0f || !float.IsFinite(origin.x) || !float.IsFinite(origin.y) || !float.IsFinite(origin.z)
                || (origin - transform.position).sqrMagnitude > radius * radius) return;
            heard = origin; memory = balance.VibrationMemory;
            if (State == BlindState.Idle || State == BlindState.Investigating) State = BlindState.Investigating;
        }
        /// <summary>Advances last-heard pursuit and fixed-location telegraphed attacks without sight or transform tracking.</summary>
        public void Simulate(float delta)
        {
            if (!activeEncounter || !IsAlive || !capsule.enabled || delta <= 0f || !float.IsFinite(delta) || Time.timeScale <= 0f || player.IsDead || (flow != null && flow.State != GameState.Playing)) return;
            memory = Mathf.Max(0f, memory - delta);
            if (State == BlindState.Windup)
            {
                timer -= delta; if (timer > 0f) return;
                // Victim overlap resolves a committed hit; it never updates the navigation destination.
                Vector3 victim = player.transform.position - strikePoint;
                if (Mathf.Abs(victim.y) < balance.WildlifeAttackRange && victim.x * victim.x + victim.z * victim.z <= strikeRange * strikeRange)
                    player.ApplyPhysicalDamage(strikeDamage, transform.position);
                State = BlindState.Recovering; timer = balance.BlindRecovery; telegraph.SetActive(false); return;
            }
            if (State == BlindState.Recovering) { timer -= delta; if (timer > 0f) return; State = memory > 0f ? BlindState.Investigating : BlindState.Idle; }
            if (memory <= 0f) { State = BlindState.Idle; return; }
            Vector3 direction = heard - transform.position; direction.y = 0f;
            if (direction.sqrMagnitude <= AttackRange * AttackRange && Mathf.Abs(heard.y - transform.position.y) < balance.WildlifeAttackRange)
            {
                State = BlindState.Windup; timer = Windup; strikePoint = heard; strikeRange = AttackRange; strikeDamage = Damage;
                telegraph.transform.position = strikePoint + Vector3.up * 0.04f; telegraph.transform.localScale = new Vector3(AttackRange * 2f, 0.05f, AttackRange * 2f); telegraph.SetActive(true); return;
            }
            Move(direction, delta);
        }
        private void Move(Vector3 direction, float delta)
        {
            Vector3 destination = transform.position + Vector3.ClampMagnitude(direction, 1f) * (Speed * delta);
            destination.x = Mathf.Clamp(destination.x, arenaCenter.x - arenaHalfSize, arenaCenter.x + arenaHalfSize);
            destination.z = Mathf.Clamp(destination.z, arenaCenter.z - arenaHalfSize, arenaCenter.z + arenaHalfSize);
            if (AvoidShaft)
            {
                float edge = balance.FinalShaftHalfWidth + capsule.radius + capsule.skinWidth;
                Vector3 local = destination - arenaCenter;
                if (Mathf.Abs(local.x) < edge && Mathf.Abs(local.z) < edge)
                {
                    // Walk the nearest side of the hole instead of crossing unsupported collision.
                    if (Mathf.Abs(transform.position.x - arenaCenter.x) >= edge) destination.x = arenaCenter.x + Mathf.Sign(transform.position.x - arenaCenter.x) * edge;
                    else destination.z = arenaCenter.z + Mathf.Sign(transform.position.z - arenaCenter.z) * edge;
                }
            }
            Vector3 travel = destination - transform.position;
            if (travel.sqrMagnitude > Mathf.Epsilon) transform.rotation = Quaternion.LookRotation(travel);
            capsule.Move(travel + Vector3.down * (balance.GroundSnapSpeed * delta));
        }
        /// <summary>Applies finite actual damage without revealing an attacker position to this blind creature.</summary>
        public virtual float ReceiveDamage(float amount, Vector3 origin)
        {
            if (!activeEncounter || !IsAlive || !float.IsFinite(amount) || amount <= 0f) return 0f;
            float actual = Mathf.Min(health, amount); health -= actual; LastHitOrigin = origin;
            if (!IsAlive) { State = BlindState.Dead; telegraph.SetActive(false); SetEncounterActive(activeEncounter); }
            events.RaiseCombatTargetChanged(this); return actual;
        }
    }
}
