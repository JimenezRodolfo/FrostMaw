using Abyss.Core;
using Abyss.Player;
using Abyss.Systems;
using UnityEngine;
namespace Abyss.AI
{
    /// <summary>Wildlife finite states including concealed biome ambushes and persistent death.</summary>
    public enum WildlifeState { Patrol, Alert, Chase, Attack, Flee, Dead }
    /// <summary>Bounded CharacterController wildlife with cached sight probes, telegraphs and real loot extraction.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class WildlifeFSM : MonoBehaviour, IDamageable, IObjectiveTarget, IObjectiveYield
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Species data.")] private WildlifeDefinitionSO definition;
        [SerializeField, Tooltip("Shared behavior tuning.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Living target.")] private VitalsComponent player;
        [SerializeField, Tooltip("Player mitigation.")] private PlayerStatsModifier modifiers;
        [SerializeField, Tooltip("Visible creature body.")] private GameObject model;
        [SerializeField, Tooltip("Concealment decoy, mound or flowers.")] private GameObject camouflage;
        [SerializeField, Tooltip("Prebuilt meat and material nodes.")] private ExtractableNode[] loot;
        [SerializeField, Tooltip("Arena center at floor level.")] private Vector3 arenaCenter;
        [SerializeField, Tooltip("Walkable arena half extents."), Min(1f)] private float arenaHalfSize = 6f;
        [SerializeField, Tooltip("Generated species and health marker.")] private GameObject marker;
        /// <summary>Raised when the creature commits an attack (animation hook).</summary>
        public event System.Action Attacked;
        /// <summary>Wires the optional world marker before Awake.</summary>
        public void ConfigureMarker(GameObject value) => marker = value;
        private readonly RaycastHit[] sightHits = new RaycastHit[16];
        private CharacterController capsule;
        private Vector3 home, waypoint;
        private float health, alertUntil, nextAttack;
        private int patrolPoint;
        private bool activeEncounter, aware;
        private float recoverUntil, orbit;
        /// <summary>Raised once when the creature dies (roaming director bookkeeping).</summary>
        public event System.Action<WildlifeFSM> Died;
        /// <summary>Raised on every hit taken: damage dealt and whether it killed.</summary>
        public event System.Action<float, bool> Damaged;
        private Vector3 knockback;
        private float windupStart, windupUntil;
        /// <summary>Whether a bite is being wound up (telegraph showing).</summary>
        public bool IsWindingUp => windupUntil > 0f;
        /// <summary>Wind-up progress 0-1.</summary>
        public float WindupProgress => windupUntil > windupStart ? Mathf.Clamp01((Time.time - windupStart) / (windupUntil - windupStart)) : 0f;
        /// <summary>Current finite state.</summary>
        public WildlifeState State { get; private set; }
        /// <summary>Authored species.</summary>
        public WildlifeDefinitionSO Definition => definition;
        /// <summary>Remaining health.</summary>
        public float Health => health;
        /// <summary>Whether the creature can still take damage.</summary>
        public bool IsAlive => health > 0f;
        /// <summary>World origin of the last hit taken (death ragdoll direction).</summary>
        public Vector3 LastHitOrigin { get; private set; }
        /// <summary>All instances are wildlife targets.</summary>
        public bool IsWildlife => true;
        /// <summary>Body-center target point.</summary>
        public Vector3 HitPosition => transform.position + Vector3.up;
        /// <summary>Facing for rear attacks.</summary>
        public Vector3 Forward => transform.forward;
        /// <summary>Whether a specific player is currently detected.</summary>
        public bool IsAwareOf(Transform attacker) => aware && player != null && attacker == player.transform;
        /// <summary>Configures an entire encounter before Awake.</summary>
        public void Configure(WildlifeDefinitionSO species, GameBalanceSO tuning, VitalsComponent target, PlayerStatsModifier stats,
            GameObject body, GameObject decoy, ExtractableNode[] drops, Vector3 center)
        { definition = species; balance = tuning; player = target; modifiers = stats; model = body; camouflage = decoy; loot = drops; arenaCenter = center; }
        protected virtual void Awake()
        {
            capsule = GetComponent<CharacterController>(); home = transform.position; waypoint = home;
            health = definition.Health; State = WildlifeState.Patrol;
        }
        private void Start() => SetEncounterActive(activeEncounter);
        /// <inheritdoc/>
        public string ObjectiveId => definition != null ? definition.name : string.Empty;
        /// <inheritdoc/>
        public bool ObjectiveOpen => IsAlive && isActiveAndEnabled;
        /// <inheritdoc/>
        public Vector3 ObjectivePosition => transform.position;
        /// <summary>Whether this creature's corpse yields the item (pelts, meat, chitin...).</summary>
        public bool Yields(string itemId)
        {
            if (loot == null) return false;
            for (int i = 0; i < loot.Length; i++) if (loot[i] != null && string.Equals(loot[i].ObjectiveId, itemId, System.StringComparison.Ordinal)) return true;
            return false;
        }
        private void OnEnable() => ObjectiveTargets.Register(this);
        private void OnDisable() => ObjectiveTargets.Unregister(this);
        /// <summary>Gates distant simulation, collision and corpse yields without resetting health or loot charges.</summary>
        public void SetEncounterActive(bool value)
        {
            activeEncounter = value; if (capsule != null) capsule.enabled = value && IsAlive;
            bool concealed = IsAlive && State == WildlifeState.Patrol && IsAmbusher;
            if (marker != null) marker.SetActive(value && IsAlive && !concealed);
            model.SetActive(value && !concealed); camouflage.SetActive(value && concealed);
            for (int i = 0; i < loot.Length; i++) loot[i].SetWorldVisible(value && !IsAlive);
        }
        private IDifficultySource difficulty;
        private DifficultyProfile Difficulty
        { get { if (difficulty == null) GameBootstrap.Instance.Services.TryGet(out difficulty); return difficulty != null ? difficulty.Profile : DifficultyProfile.Neutral; } }
        private bool IsAmbusher => definition.Special == WildlifeSpecial.PoisonAmbush || definition.Special == WildlifeSpecial.BurrowArea || definition.Special == WildlifeSpecial.FloralAmbush;
        private void Update() => Simulate(Time.deltaTime);
        /// <summary>Advances one bounded, allocation-free wildlife behavior tick.</summary>
        public void Simulate(float delta)
        {
            if (!activeEncounter || !IsAlive || player == null || delta <= 0f) return;
            if (player.IsDead) { aware = false; ChangeState(WildlifeState.Patrol); return; }
            Vector3 toward = player.transform.position - transform.position; toward.y = 0f; float distance = toward.magnitude;
            float vertical = definition.Flying ? balance.FlightCruiseHeight + balance.WildlifeAttackRange * 2f : balance.WildlifeAttackRange;
            bool visible = Mathf.Abs(player.transform.position.y - transform.position.y) < vertical && distance <= balance.WildlifeSight && HasSight();
            if (definition.Flying) { SimulateFlight(toward, distance, visible, delta); return; }
            if (knockback.sqrMagnitude > 0.0025f) // shoved back by the explorer's hit
            {
                capsule.Move(knockback * delta + Vector3.down * (balance.GroundSnapSpeed * delta));
                knockback *= Mathf.Exp(-balance.WildlifeKnockbackDrag * delta);
            }
            if (!visible && State != WildlifeState.Patrol && distance > balance.WildlifeSight) { aware = false; ChangeState(WildlifeState.Patrol); }
            if (health / definition.Health <= balance.WildlifeFleeFraction && State != WildlifeState.Flee) ChangeState(WildlifeState.Flee);
            if (State == WildlifeState.Patrol)
            {
                if (visible) { aware = true; alertUntil = Time.time + balance.WildlifeAlertSeconds; ChangeState(WildlifeState.Alert); }
                else if (!IsAmbusher) Patrol(delta);
            }
            else if (State == WildlifeState.Alert)
            { Face(toward); if (Time.time >= alertUntil) ChangeState(WildlifeState.Chase); }
            else if (State == WildlifeState.Chase || State == WildlifeState.Attack)
            {
                float range = definition.Special == WildlifeSpecial.BurrowArea ? balance.WildlifeAttackRange * 1.5f : balance.WildlifeAttackRange;
                if (windupUntil > 0f) // committed: the bite lands where the explorer stands when the wind-up ends
                {
                    ChangeState(WildlifeState.Attack); Face(toward);
                    if (Time.time >= windupUntil)
                    {
                        windupUntil = 0f;
                        if (distance <= range * balance.WildlifeStrikeReach && visible) AttackPlayer();
                        else nextAttack = Time.time + balance.WildlifeAttackCooldown * 0.5f; // dodged: a short recovery
                    }
                }
                else if (distance <= range && visible)
                { ChangeState(WildlifeState.Attack); Face(toward); if (Time.time >= nextAttack) BeginStrike(); }
                else { ChangeState(WildlifeState.Chase); Move(toward, definition.Speed, delta); }
            }
            else if (State == WildlifeState.Flee) Move(-toward, definition.Speed, delta);
        }
        private void SimulateFlight(Vector3 toward, float distance, bool visible, float delta)
        {
            Vector3 target = player.transform.position + Vector3.up;
            if (health / definition.Health <= balance.WildlifeFleeFraction && State != WildlifeState.Flee) ChangeState(WildlifeState.Flee);
            switch (State)
            {
                case WildlifeState.Patrol:
                    if (visible) { aware = true; alertUntil = Time.time + balance.WildlifeAlertSeconds * 0.5f; ChangeState(WildlifeState.Alert); }
                    orbit += delta * definition.Speed * 0.5f / Mathf.Max(1f, balance.FlightCircleRadius);
                    Fly(home + new Vector3(Mathf.Cos(orbit), 0f, Mathf.Sin(orbit)) * balance.FlightCircleRadius + Vector3.up * balance.FlightCruiseHeight, definition.Speed * 0.6f, delta, true);
                    break;
                case WildlifeState.Alert:
                    Fly(target + Vector3.up * balance.FlightCruiseHeight - toward.normalized * 4f, definition.Speed * 0.5f, delta, false); Face(toward);
                    if (Time.time >= alertUntil) ChangeState(WildlifeState.Chase);
                    break;
                case WildlifeState.Chase:
                case WildlifeState.Attack:
                    if (!visible && distance > balance.WildlifeSight) { aware = false; ChangeState(WildlifeState.Patrol); break; }
                    if (Time.time < recoverUntil) { Fly(target + Vector3.up * balance.FlightCruiseHeight + transform.forward * 6f, definition.Speed, delta, true); break; } // climb away after a strike
                    ChangeState(WildlifeState.Chase);
                    Fly(target, definition.Speed * balance.FlightDiveMultiplier, delta, false);
                    if ((target - HitPosition).sqrMagnitude <= balance.WildlifeAttackRange * balance.WildlifeAttackRange && Time.time >= nextAttack)
                    { ChangeState(WildlifeState.Attack); AttackPlayer(); recoverUntil = Time.time + balance.FlightRecoverSeconds; }
                    break;
                case WildlifeState.Flee:
                    Fly(transform.position - toward.normalized * 10f + Vector3.up * balance.FlightCruiseHeight * 1.5f, definition.Speed, delta, true);
                    break;
            }
        }
        private void Fly(Vector3 destination, float speed, float delta, bool faceTravel)
        {
            Vector3 step = destination - HitPosition; float length = step.magnitude; if (length < 0.05f) return;
            Vector3 move = step / length * Mathf.Min(length, speed * delta);
            Vector3 next = transform.position + move;
            float half = arenaHalfSize + balance.FlightCircleRadius;
            next.x = Mathf.Clamp(next.x, arenaCenter.x - half, arenaCenter.x + half); next.z = Mathf.Clamp(next.z, arenaCenter.z - half, arenaCenter.z + half);
            capsule.Move(next - transform.position);
            if (faceTravel) Face(move);
        }
        /// <summary>Moves a recycled roaming creature to a new territory and fully revives it.</summary>
        public void Relocate(Vector3 position, float territory)
        {
            bool wasEnabled = capsule != null && capsule.enabled; if (capsule != null) capsule.enabled = false;
            transform.position = position + (definition.Flying ? Vector3.up * balance.FlightCruiseHeight : Vector3.zero);
            transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            home = position; waypoint = home; arenaCenter = position; arenaHalfSize = territory; orbit = Random.Range(0f, 6.28f);
            health = definition.Health; aware = false; recoverUntil = 0f; nextAttack = 0f; diedRaised = false; State = WildlifeState.Patrol;
            windupUntil = 0f; windupStart = 0f; knockback = Vector3.zero;
            for (int i = 0; i < loot.Length; i++) loot[i].Refill();
            if (capsule != null) capsule.enabled = wasEnabled && IsAlive;
            SetEncounterActive(activeEncounter);
        }
        private bool diedRaised;
        private void Patrol(float delta)
        {
            if ((waypoint - transform.position).sqrMagnitude < 0.25f)
            {
                patrolPoint++;
                Vector2 wander = Random.insideUnitCircle * Mathf.Max(balance.WildlifePatrolRadius, arenaHalfSize * 0.8f);
                waypoint = patrolPoint % 3 == 0 ? home : home + new Vector3(wander.x, 0f, wander.y); // wander, return home now and then
            }
            Move(waypoint - transform.position, definition.Speed * 0.4f, delta);
        }
        private void Move(Vector3 direction, float speed, float delta)
        {
            direction.y = 0f; if (direction.sqrMagnitude > 1f) direction.Normalize(); Face(direction);
            Vector3 destination = transform.position + direction * (speed * delta);
            destination.x = Mathf.Clamp(destination.x, arenaCenter.x - arenaHalfSize, arenaCenter.x + arenaHalfSize);
            destination.z = Mathf.Clamp(destination.z, arenaCenter.z - arenaHalfSize, arenaCenter.z + arenaHalfSize);
            capsule.Move(destination - transform.position + Vector3.down * (balance.GroundSnapSpeed * delta));
        }
        private void Face(Vector3 direction) { direction.y = 0f; if (direction.sqrMagnitude > Mathf.Epsilon) transform.rotation = Quaternion.LookRotation(direction); }
        private bool HasSight()
        {
            Vector3 origin = HitPosition, delta = player.transform.position + Vector3.up - origin;
            int count = Physics.RaycastNonAlloc(origin, delta.normalized, sightHits, delta.magnitude, (1 << Constants.GroundLayer) | (1 << Constants.ClimbableLayer), QueryTriggerInteraction.Ignore);
            return count == 0;
        }
        // the attack clip starts with the wind-up, so its strike frame meets the damage
        private void BeginStrike()
        {
            if (balance.WildlifeWindupSeconds <= 0f) { AttackPlayer(); return; }
            windupStart = Time.time; windupUntil = Time.time + balance.WildlifeWindupSeconds; nextAttack = windupUntil;
            Attacked?.Invoke();
        }
        private void AttackPlayer()
        {
            bool wound = windupStart > 0f && Time.time - windupStart < balance.WildlifeWindupSeconds + 0.5f;
            nextAttack = Time.time + balance.WildlifeAttackCooldown; windupStart = 0f;
            if (!wound) Attacked?.Invoke(); // flyers dive straight in
            float amount = definition.Damage * (definition.Layer == 5 ? modifiers.MeadowDamageMultiplier : 1f) * Difficulty.enemyDamage;
            if (player.ApplyPhysicalDamage(amount, transform.position) <= 0f) return;
            if (definition.Special == WildlifeSpecial.PoisonAmbush) player.ApplyStatus(SurvivalStatus.Poison, balance.WildlifeStatusSeconds);
            if (definition.Special == WildlifeSpecial.FloralAmbush) player.ApplyStatus(SurvivalStatus.Bleeding, balance.WildlifeStatusSeconds);
            if (definition.Special == WildlifeSpecial.Sonic)
            { modifiers.ApplyDisorientation(balance.SonicSlowSeconds, balance.SonicSlowMultiplier); GameBootstrap.Instance.Events.RaiseNotification("combat.disoriented"); }
        }
        private void ChangeState(WildlifeState state) { if (State == state) return; State = state; if (state != WildlifeState.Attack && state != WildlifeState.Chase) windupUntil = 0f; SetEncounterActive(activeEncounter); GameBootstrap.Instance.Events.RaiseCombatTargetChanged(this); }
        /// <summary>Receives one hit, interrupts ambushes and exposes finite corpse resources exactly once.</summary>
        public float ReceiveDamage(float amount, Vector3 origin)
        {
            if (!activeEncounter || !IsAlive || !float.IsFinite(amount) || amount <= 0f) return 0f;
            float actual = Mathf.Min(health, amount / Mathf.Max(0.1f, Difficulty.enemyHealth)); health -= actual; aware = true; LastHitOrigin = origin;
            if (!IsAlive) windupUntil = 0f;
            Vector3 away = transform.position - origin; away.y = 0f;
            if (away.sqrMagnitude > 1e-4f && !definition.Flying) knockback = away.normalized * (IsAlive ? balance.WildlifeKnockback : balance.WildlifeKillKnockback);
            ChangeState(IsAlive ? WildlifeState.Chase : WildlifeState.Dead); GameBootstrap.Instance.Events.RaiseCombatTargetChanged(this);
            Damaged?.Invoke(actual, !IsAlive);
            if (!IsAlive && !diedRaised) { diedRaised = true; GameBootstrap.Instance.Events.RaiseCreatureKilled(definition.name); Died?.Invoke(this); }
            return actual;
        }
    }
}
