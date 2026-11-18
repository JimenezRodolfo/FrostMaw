using Abyss.Core;
using Abyss.Player;
using Abyss.Systems;
using UnityEngine;
namespace Abyss.AI
{
    /// <summary>Colossus behaviour states.</summary>
    public enum TitanState { Roam, Alert, Chase, Windup, Recover, Dead }
    /// <summary>Giant per-layer predator confined to its arena platform: roams, roars when it sees the player, chases, and
    /// commits to a telegraphed area slam at the player's position (dodge out of the ring or roll through it). Slams knock
    /// the explorer back; recovery after each slam is the opening to punish.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class TitanAI : MonoBehaviour, IDamageable
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Species data.")] private TitanDefinitionSO definition;
        [SerializeField, Tooltip("Shared tuning.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Explorer vitals (slam recipient).")] private VitalsComponent player;
        [SerializeField, Tooltip("Explorer movement (knockback).")] private ThirdPersonClimbController mover;
        [SerializeField, Tooltip("Visible body.")] private GameObject model;
        [SerializeField, Tooltip("Health marker.")] private GameObject marker;
        [SerializeField, Tooltip("Slam ring shown during the windup.")] private GameObject telegraph;
        [SerializeField, Tooltip("Finite corpse resources.")] private ExtractableNode[] loot;
        [SerializeField, Tooltip("Arena platform centre.")] private Vector3 arenaCenter;
        [SerializeField, Tooltip("Half extents the body centre may roam (x, z).")] private Vector2 arenaHalf = new Vector2(8f, 4f);
        private CharacterController capsule;
        private GameEvents events;
        private IAbyssWorldState world;
        private GameStateManager flow;
        private Vector3 waypoint, strikePoint;
        private float health, timer, roamTimer;
        private bool activeEncounter;

        /// <summary>Species data.</summary>
        public TitanDefinitionSO Definition => definition;
        /// <summary>Current state.</summary>
        public TitanState State { get; private set; }
        /// <summary>Whether health remains.</summary>
        public bool IsAlive => health > 0f;
        /// <summary>Remaining health.</summary>
        public float Health => health;
        /// <summary>Colossi count as fauna for fauna melee skills.</summary>
        public bool IsWildlife => true;
        /// <summary>Combat trace centre.</summary>
        public Vector3 HitPosition => transform.position + Vector3.up * (capsule != null ? capsule.height * 0.5f : 2f);
        /// <summary>Facing for rear-attack checks.</summary>
        public Vector3 Forward => transform.forward;
        /// <summary>World origin of the last hit taken (death ragdoll direction).</summary>
        public Vector3 LastHitOrigin { get; private set; }
        /// <summary>Whether the player is on this layer near the arena.</summary>
        public bool EncounterActive => activeEncounter;
        /// <summary>Committed slam centre (valid during Windup).</summary>
        public Vector3 StrikePoint => strikePoint;
        /// <summary>A roaming colossus has not noticed anyone.</summary>
        public bool IsAwareOf(Transform target) => activeEncounter && IsAlive && State != TitanState.Roam;

        /// <summary>Wires the generated encounter; called by BatchSceneBuilder.</summary>
        public void Configure(TitanDefinitionSO data, GameBalanceSO tuning, VitalsComponent recipient, ThirdPersonClimbController movement, GameObject body, GameObject healthMarker, GameObject warning, ExtractableNode[] drops, Vector3 center, Vector2 halfExtents)
        { definition = data; balance = tuning; player = recipient; mover = movement; model = body; marker = healthMarker; telegraph = warning; loot = drops; arenaCenter = center; arenaHalf = halfExtents; }

        private void Awake() { capsule = GetComponent<CharacterController>(); events = GameBootstrap.Instance.Events; health = definition.Health; waypoint = transform.position; }

        private void Start()
        {
            GameServices services = GameBootstrap.Instance.Services; services.TryGet(out world); services.TryGet(out flow);
            SetEncounterActive(false);
        }

        private void Update()
        {
            bool resident = world != null && world.IsReady && world.State.LayerId == definition.Layer
                && Mathf.Abs(player.transform.position.y - arenaCenter.y) <= balance.EncounterVerticalWindow;
            if (resident != activeEncounter) SetEncounterActive(resident);
            Simulate(Time.deltaTime);
        }

        /// <summary>Gates simulation, collision and loot by residency without resetting health or corpse charges.</summary>
        public void SetEncounterActive(bool value)
        {
            activeEncounter = value; capsule.enabled = value && IsAlive; model.SetActive(value);
            marker.SetActive(value && IsAlive); telegraph.SetActive(value && IsAlive && State == TitanState.Windup);
            for (int i = 0; i < loot.Length; i++) loot[i].SetWorldVisible(value && !IsAlive);
            if (!value && IsAlive) { State = TitanState.Roam; timer = 0f; telegraph.SetActive(false); }
        }

        /// <summary>Advances the behaviour by <paramref name="delta"/> seconds (allocation-free).</summary>
        public void Simulate(float delta)
        {
            if (!activeEncounter || !IsAlive || !capsule.enabled || delta <= 0f || !float.IsFinite(delta) || Time.timeScale <= 0f || player.IsDead
                || (flow != null && flow.State != GameState.Playing)) return;
            Vector3 position = transform.position, target = player.transform.position;
            Vector3 toPlayer = target - position; toPlayer.y = 0f;
            bool inArena = Mathf.Abs(target.x - arenaCenter.x) <= arenaHalf.x + definition.Reach && Mathf.Abs(target.z - arenaCenter.z) <= arenaHalf.y + definition.Reach
                && Mathf.Abs(target.y - arenaCenter.y) <= balance.TitanSlamHeight * 2f;
            bool seen = inArena && toPlayer.sqrMagnitude <= definition.DetectRadius * definition.DetectRadius;
            switch (State)
            {
                case TitanState.Roam:
                    if (seen) { Awaken(); return; }
                    roamTimer -= delta;
                    Vector3 toWaypoint = waypoint - position; toWaypoint.y = 0f;
                    if (roamTimer <= 0f || toWaypoint.sqrMagnitude < 1f)
                    {
                        roamTimer = balance.TitanRoamInterval;
                        Vector2 offset = Random.insideUnitCircle;
                        waypoint = arenaCenter + new Vector3(offset.x * arenaHalf.x, 0f, offset.y * arenaHalf.y);
                    }
                    Step(toWaypoint, definition.Speed * balance.TitanRoamFactor, delta);
                    return;
                case TitanState.Alert:
                    Face(toPlayer, delta); timer -= delta;
                    if (timer <= 0f) State = TitanState.Chase;
                    return;
                case TitanState.Chase:
                    if (!inArena) { State = TitanState.Roam; roamTimer = 0f; return; }
                    if (toPlayer.sqrMagnitude <= definition.Reach * definition.Reach) { BeginSlam(target); return; }
                    if (definition.Speed > 0f) Step(toPlayer, definition.Speed, delta); else Face(toPlayer, delta);
                    return;
                case TitanState.Windup:
                    Vector3 toStrike = strikePoint - position; toStrike.y = 0f; Face(toStrike, delta);
                    timer -= delta; if (timer > 0f) return;
                    Slam(target);
                    return;
                case TitanState.Recover:
                    timer -= delta; if (timer <= 0f) State = TitanState.Chase;
                    return;
            }
        }

        private void Awaken()
        {
            State = TitanState.Alert; timer = balance.TitanAlertSeconds;
            events.RaiseTitanAwakened(transform.position); events.RaiseCombatTargetChanged(this);
        }

        private void BeginSlam(Vector3 target)
        {
            State = TitanState.Windup; timer = definition.Windup; strikePoint = target; // committed: moving away is the counterplay
            strikePoint.x = Mathf.Clamp(strikePoint.x, arenaCenter.x - arenaHalf.x - definition.Reach, arenaCenter.x + arenaHalf.x + definition.Reach);
            strikePoint.z = Mathf.Clamp(strikePoint.z, arenaCenter.z - arenaHalf.y - definition.Reach, arenaCenter.z + arenaHalf.y + definition.Reach);
            telegraph.transform.position = new Vector3(strikePoint.x, arenaCenter.y + 0.04f, strikePoint.z);
            telegraph.transform.localScale = new Vector3(definition.SlamRadius * 2f, 0.05f, definition.SlamRadius * 2f);
            telegraph.SetActive(true);
        }

        private void Slam(Vector3 target)
        {
            telegraph.SetActive(false);
            Vector3 victim = target - strikePoint;
            if (Mathf.Abs(victim.y) <= balance.TitanSlamHeight && victim.x * victim.x + victim.z * victim.z <= definition.SlamRadius * definition.SlamRadius
                && player.ApplyPhysicalDamage(definition.Damage, transform.position) > 0f)
            {
                if (definition.AppliesStatus) player.ApplyStatus(definition.Status, definition.StatusSeconds);
                Vector3 push = target - transform.position; push.y = 0f;
                if (mover != null && push.sqrMagnitude > 1e-4f) mover.AddImpulse(push.normalized * balance.TitanKnockback);
            }
            events.RaiseTitanSlammed(strikePoint, definition.SlamRadius);
            State = TitanState.Recover; timer = definition.Recover;
        }

        private void Face(Vector3 direction, float delta)
        {
            if (direction.sqrMagnitude < 1e-4f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), balance.TitanTurnSpeed * delta);
        }

        private void Step(Vector3 direction, float speed, float delta)
        {
            Face(direction, delta);
            if (speed <= 0f || direction.sqrMagnitude < 1e-4f) return;
            Vector3 forward = transform.forward;
            float alignment = Mathf.Clamp01(Vector3.Dot(forward, direction.normalized)); // giants turn before they stride
            Vector3 destination = transform.position + forward * (speed * alignment * delta);
            destination.x = Mathf.Clamp(destination.x, arenaCenter.x - arenaHalf.x, arenaCenter.x + arenaHalf.x);
            destination.z = Mathf.Clamp(destination.z, arenaCenter.z - arenaHalf.y, arenaCenter.z + arenaHalf.y);
            capsule.Move(destination - transform.position + Vector3.down * (balance.GroundSnapSpeed * delta));
        }

        /// <summary>Takes a hit: a roaming titan wakes up; a lethal blow leaves a lootable corpse.</summary>
        public float ReceiveDamage(float amount, Vector3 origin)
        {
            if (!activeEncounter || !IsAlive || !float.IsFinite(amount) || amount <= 0f) return 0f;
            float actual = Mathf.Min(health, amount); health -= actual; LastHitOrigin = origin;
            if (!IsAlive) { State = TitanState.Dead; telegraph.SetActive(false); SetEncounterActive(activeEncounter); }
            else if (State == TitanState.Roam) Awaken();
            events.RaiseCombatTargetChanged(this); return actual;
        }
    }
}
