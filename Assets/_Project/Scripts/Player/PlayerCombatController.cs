using Abyss.Core;
using UnityEngine;
using UnityEngine.InputSystem;
namespace Abyss.Player
{
    /// <summary>Stamina-gated melee volumes and pooled ballistic arrows with exact-instance weapon wear.</summary>
    public sealed partial class PlayerCombatController : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Combat tuning.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Cached stamina owner.")] private StaminaComponent stamina;
        [SerializeField, Tooltip("Cached GDD skill aggregate.")] private PlayerStatsModifier modifiers;
        [SerializeField, Tooltip("Traversal action gates.")] private ThirdPersonClimbController movement;
        [SerializeField, Tooltip("Generated attack and cycle actions.")] private InputActionAsset actions;
        [SerializeField, Tooltip("Camera aiming reference.")] private Transform view;
        [SerializeField, Tooltip("Prewarmed arrow line renderers.")] private LineRenderer[] arrowVisuals;
        private readonly Collider[] contacts = new Collider[32];
        private readonly RaycastHit[] rays = new RaycastHit[32];
        private readonly IDamageable[] damaged = new IDamageable[32];
        private ICombatLoadout loadout;
        private IPlayerVitals vitals;
        private CombatTargetRegistry registry;
        private GameEvents events;
        private IAbyssWorldState world;
        private InputAction attack, cycle;
        private float nextAttack;
        private bool menus;
        private const int CollisionMask = (1 << Constants.EnemyLayer) | (1 << Constants.GroundLayer) | (1 << Constants.ClimbableLayer);
        /// <summary>Whether a cooldown-free live attack is currently permitted.</summary>
        public bool CanAttack => enabled && !menus && Time.timeScale > 0f && Time.time >= nextAttack && vitals != null && vitals.Health > 0f
            && (movement.Mode == TraversalMode.Grounded || movement.Mode == TraversalMode.Airborne) && (world == null || world.IsReady) && loadout.Weapon.Usable && !movement.IsDodging && !movement.IsExhausted;
        /// <summary>Wires combat without creating a Systems dependency in Player.</summary>
        public void Configure(GameBalanceSO tuning, StaminaComponent resource, PlayerStatsModifier stats, ThirdPersonClimbController traversal,
            InputActionAsset input, Transform cameraView, LineRenderer[] arrows)
        { balance = tuning; stamina = resource; modifiers = stats; movement = traversal; actions = input; view = cameraView; arrowVisuals = arrows; }
        private void Awake()
        {
            loadout = GetComponent<ICombatLoadout>(); events = GameBootstrap.Instance.Events;
            attack = actions.FindAction("Gameplay/Attack", true); cycle = actions.FindAction("Gameplay/CycleWeapon", true);
            projectiles = new Arrow[arrowVisuals.Length];
            for (int i = 0; i < arrowVisuals.Length; i++) arrowVisuals[i].enabled = false;
        }
        private void Start()
        {
            GameBootstrap.Instance.Services.TryGet(out vitals); GameBootstrap.Instance.Services.TryGet(out world);
            GameBootstrap.Instance.Services.Register<IAimReadout>(this);
            if (!GameBootstrap.Instance.Services.TryGet(out registry)) { registry = new CombatTargetRegistry(); GameBootstrap.Instance.Services.Register(registry); }
        }
        private void OnEnable() { events.InputModeChanged += OnMenus; events.PlayerDied += ClearArrows; events.PlayerTeleported += OnTeleport; events.WeaponChanged += CancelAim; events.DodgeStarted += OnDodge; }
        private void OnDisable() { if (events != null) { events.InputModeChanged -= OnMenus; events.PlayerDied -= ClearArrows; events.PlayerTeleported -= OnTeleport; events.WeaponChanged -= CancelAim; events.DodgeStarted -= OnDodge; } CancelAim(); ClearArrows(); }
        private void OnDodge(Vector3 direction) => CancelAim(); // rolling lowers the crossbow
        private void OnDestroy() { if (GameBootstrap.Instance != null) GameBootstrap.Instance.Services.Unregister<IAimReadout>(this); }
        private void OnMenus(bool value) { menus = value; if (value) CancelAim(); }
        private void OnTeleport(Vector3 position) => ClearArrows();
        private void Update()
        {
            if (!menus && Time.deltaTime > 0f && vitals != null && vitals.Health > 0f)
            {
                if (cycle.WasPressedThisFrame()) loadout.CycleWeapon();
                HandleAttackInput();
            }
            else CancelAim();
            TickFeel();
            SimulateArrows(Time.deltaTime);
        }
        private Vector3 AimDirection()
        {
            Vector3 origin = transform.position + Vector3.up * balance.AttackHeight;
            float range = balance.ArrowSpeed * balance.ArrowLifetime;
            Vector3 point = NearestHit(view.position, view.forward, range, out RaycastHit hit) ? hit.point : view.position + view.forward * range;
            return (point - origin).normalized;
        }
        /// <summary>Attempts one complete attack, spending stamina even on a miss but wear only on non-execution hits.</summary>
        public bool TryAttack(Vector3 direction)
        {
            if (!CanAttack || registry == null || !float.IsFinite(direction.x) || !float.IsFinite(direction.y) || !float.IsFinite(direction.z) || direction.sqrMagnitude < Mathf.Epsilon) return false;
            CombatWeapon weapon = loadout.Weapon; if (weapon.Ranged && !loaded) return false;
            int arrow = weapon.Ranged ? FreeArrow() : -1;
            if (weapon.Ranged && arrow < 0) return false;
            if (!stamina.TrySpend(balance.AttackStamina)) return false;
            events.RaiseVibrationAction(VibrationAction.Combat, transform.position);
            events.RaiseAttackPerformed(weapon.Ranged);
            direction.Normalize(); nextAttack = Time.time + balance.AttackCooldown;
            Vector3 flat = direction; flat.y = 0f; if (flat.sqrMagnitude > Mathf.Epsilon) transform.rotation = Quaternion.LookRotation(flat);
            Vector3 origin = transform.position + Vector3.up * balance.AttackHeight;
            if (weapon.Ranged) { LaunchArrow(arrow, origin, direction, weapon); OnBoltReleased(); }
            else
            {
                // the strike follows the camera: the body turns to the aim and the thrust tilts up or down with it
                Vector3 strike = PitchedStrike(direction);
                movement.HoldAttackFacing(balance.AttackFacingSeconds); attackPitchUntil = Time.time + balance.AttackFacingSeconds;
                int step = NextComboStep(); events.RaiseMeleeSwing(step); Lunge(step); StrikeMelee(origin, strike, weapon, step);
            }
            return true;
        }
        private float attackPitchUntil;
        /// <summary>Pitch of the last melee strike in degrees (positive = up).</summary>
        public float AttackPitch { get; private set; }
        /// <summary>Whether the last melee strike pose is still shown.</summary>
        public bool AttackPitchActive => Time.time < attackPitchUntil;
        /// <summary>Aim direction limited to the melee pitch range, around the body's facing.</summary>
        private Vector3 PitchedStrike(Vector3 direction)
        {
            Vector3 flat = direction; flat.y = 0f;
            flat = flat.sqrMagnitude > 1e-4f ? flat.normalized : transform.forward;
            float pitch = Mathf.Asin(Mathf.Clamp(direction.y, -1f, 1f)) * Mathf.Rad2Deg;
            AttackPitch = Mathf.Clamp(pitch, -balance.MeleeMaxPitchDown, balance.MeleeMaxPitchUp);
            float r = AttackPitch * Mathf.Deg2Rad;
            return flat * Mathf.Cos(r) + Vector3.up * Mathf.Sin(r);
        }
        private void StrikeMelee(Vector3 origin, Vector3 forward, CombatWeapon weapon, int step)
        {
            int count = Physics.OverlapCapsuleNonAlloc(origin, origin + forward * balance.MeleeReach, balance.MeleeRadius, contacts, 1 << Constants.EnemyLayer, QueryTriggerInteraction.Ignore);
            int unique = 0; bool wear = false;
            for (int i = 0; i < count; i++)
            {
                if (!registry.TryGet(contacts[i], out IDamageable target) || !target.IsAlive) continue;
                bool repeated = false; for (int j = 0; j < unique; j++) if (ReferenceEquals(damaged[j], target)) { repeated = true; break; }
                if (repeated || !HasLineOfSight(origin, target.HitPosition, target)) continue;
                damaged[unique++] = target;
                float applied = ApplyHit(target, weapon, out bool execution);
                if (applied > 0f && !execution) wear = true;
                if (applied > 0f) QueueImpact(new CombatImpact(target.HitPosition, -forward, applied, ImpactSurface.Target, false, execution, !target.IsAlive, step == FinisherStep));
            }
            for (int i = 0; i < unique; i++) damaged[i] = null;
            if (wear) loadout.WearWeapon(weapon, balance.WeaponWear);
        }
        private bool HasLineOfSight(Vector3 origin, Vector3 end, IDamageable expected)
        {
            Vector3 delta = end - origin;
            if (!NearestHit(origin, delta.normalized, delta.magnitude, out RaycastHit hit)) return true;
            return registry.TryGet(hit.collider, out IDamageable target) && ReferenceEquals(expected, target);
        }
        private bool NearestHit(Vector3 origin, Vector3 direction, float distance, out RaycastHit nearest)
        {
            int count = Physics.RaycastNonAlloc(origin, direction, rays, distance, CollisionMask, QueryTriggerInteraction.Ignore);
            nearest = default; float closest = float.PositiveInfinity;
            for (int i = 0; i < count; i++) if (rays[i].distance < closest) { nearest = rays[i]; closest = nearest.distance; }
            return closest < float.PositiveInfinity;
        }
        private float ApplyHit(IDamageable target, CombatWeapon weapon, out bool execution)
        {
            Vector3 towardAttacker = transform.position - target.HitPosition; towardAttacker.y = 0f;
            bool behind = towardAttacker.sqrMagnitude > Mathf.Epsilon && Vector3.Dot(target.Forward, towardAttacker.normalized) <= balance.RearAttackDot;
            execution = modifiers.ExecutionMultiplier > 1f && (behind || !target.IsAwareOf(transform));
            float amount = weapon.Damage * modifiers.DamageMultiplier;
            if (!weapon.Ranged && target.IsWildlife) amount *= modifiers.FaunaMeleeMultiplier;
            if (execution) amount *= modifiers.ExecutionMultiplier;
            float applied = target.ReceiveDamage(amount, transform.position);
            if (applied > 0f) events.RaiseCombatHit(applied); return applied;
        }
    }
}
