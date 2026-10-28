using Abyss.Core;
using Abyss.Player;
using UnityEngine;

namespace Abyss.Systems
{
    /// <summary>Owns player health, food, hydration and fixed-interval survival conditions.</summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(-50)]
    public sealed partial class VitalsComponent : MonoBehaviour, IPlayerVitals, IPhysicalDamageReceiver, IDebugCheatTarget
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Central survival balance.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Cached player modifiers.")] private PlayerStatsModifier modifiers;
        [SerializeField, Tooltip("Stamina limited by starvation.")] private StaminaComponent stamina;
        [SerializeField, Tooltip("Traversal to incapacitate at zero health.")] private ThirdPersonClimbController movement;
        private readonly float[] remaining = new float[5];
        private readonly float[] severity = new float[5];
        private GameBootstrap bootstrap;
        private float health, hunger, thirst, elapsed;
        private float hungerMultiplier = 1f, thirstMultiplier = 1f, capacityMultiplier = 1f, regenerationMultiplier = 1f;
        /// <summary>Current absolute health.</summary>
        public float Health => health;
        /// <summary>Current food reserve.</summary>
        public float Hunger => hunger;
        /// <summary>Current hydration reserve.</summary>
        public float Thirst => thirst;
        /// <summary>Whether the player has zero health.</summary>
        public bool IsDead => health <= 0f;
        /// <summary>Wires all survival dependencies before Awake.</summary>
        public void Configure(GameBalanceSO tuning, PlayerStatsModifier stats, StaminaComponent resource, ThirdPersonClimbController locomotion)
        { balance = tuning; modifiers = stats; stamina = resource; movement = locomotion; }
        private void Awake()
        {
            if (balance == null || modifiers == null || stamina == null || movement == null) { enabled = false; return; }
            bootstrap = GameBootstrap.Instance;
            health = balance.MaxHealth; hunger = thirst = balance.MaxVital;
        }
        private void OnEnable()
        {
            if (bootstrap == null) return;
            bootstrap.Services.Register<IPlayerVitals>(this); bootstrap.Services.Register<IPhysicalDamageReceiver>(this); bootstrap.Services.Register<IDebugCheatTarget>(this);
        }
        private void OnDisable()
        {
            if (bootstrap == null) return;
            bootstrap.Services.Unregister<IPlayerVitals>(this); bootstrap.Services.Unregister<IPhysicalDamageReceiver>(this); bootstrap.Services.Unregister<IDebugCheatTarget>(this);
        }
        private void Start() { Publish(); PublishStatuses(); }
        private void Update() => Simulate(Time.deltaTime);
        /// <summary>Advances scaled survival time; paused frames do not tick.</summary>
        public void Simulate(float delta)
        {
            if (!enabled || balance == null || delta <= 0f || !float.IsFinite(delta) || IsDead) return;
            elapsed += delta;
            while (elapsed >= balance.SurvivalTick && !IsDead)
            { elapsed -= balance.SurvivalTick; Tick(balance.SurvivalTick); }
        }
        private void Tick(float duration)
        {
            bootstrap?.Events.RaiseSurvivalTickStarting(duration);
            float decay = modifiers.VitalDrainMultiplier * DifficultyProfileNow.survivalDrain * duration / 60f;
            hunger = Mathf.Max(0f, hunger - balance.HungerPerMinute * hungerMultiplier * decay);
            thirst = Mathf.Max(0f, thirst - balance.ThirstPerMinute * thirstMultiplier * decay);
            float damage = thirst <= 0f ? balance.DehydrationDamage * duration : 0f;
            for (int i = 0; i < remaining.Length; i++)
            {
                float activeTime = Mathf.Min(remaining[i], duration);
                if (i == (int)SurvivalStatus.Bleeding) damage += activeTime * severity[i] * balance.BleedingDamage;
                else if (i == (int)SurvivalStatus.Poison) damage += activeTime * severity[i] * balance.PoisonDamage;
                else if (i == (int)SurvivalStatus.Hypothermia && severity[i] >= 1f) damage += activeTime * balance.HypothermiaDamage;
                else if (i == (int)SurvivalStatus.HeatStroke && severity[i] >= 1f) damage += activeTime * balance.HeatStrokeDamage;
                if (remaining[i] <= 0f) continue;
                remaining[i] = Mathf.Max(0f, remaining[i] - duration);
                if (remaining[i] <= 0f) severity[i] = 0f;
                PublishStatus(i);
            }
            ApplyDamage(damage); Publish();
        }
        private IDifficultySource difficulty;
        private DifficultyProfile DifficultyProfileNow
        { get { if (difficulty == null) bootstrap?.Services.TryGet(out difficulty); return difficulty != null ? difficulty.Profile : DifficultyProfile.Neutral; } }
        /// <summary>Applies finite positive damage once, respecting development god mode.</summary>
        public float ApplyDamage(float amount) => ApplyDamageInternal(amount, Vector3.zero, false);
        private float ApplyDamageInternal(float amount, Vector3 origin, bool hasOrigin)
        {
            if (!enabled || amount <= 0f || !float.IsFinite(amount) || IsDead) return 0f;
            if (bootstrap != null && bootstrap.Services.TryGet(out DebugCheatState cheats) && cheats.GodMode) return 0f;
            amount *= DifficultyProfileNow.damageTaken;
            float previous = health; health = Mathf.Max(0f, health - amount);
            Publish(); bootstrap?.Events.RaiseDamageReceived(new DamageFeedback(previous - health, origin, hasOrigin));
            if (IsDead) bootstrap?.Events.RaisePlayerDied();
            return previous - health;
        }
        /// <summary>Applies diminishing armor defense to physical impacts and broadcasts durability wear on an actual hit.</summary>
        public float ApplyPhysicalDamage(float amount) => ApplyPhysicalDamageInternal(amount, Vector3.zero, false);
        /// <summary>Applies armor-mitigated physical damage with directional hit provenance.</summary>
        public float ApplyPhysicalDamage(float amount, Vector3 origin) => ApplyPhysicalDamageInternal(amount, origin, true);
        private IEvasionState evasion;
        private float ApplyPhysicalDamageInternal(float amount, Vector3 origin, bool hasOrigin)
        {
            if (!float.IsFinite(amount) || amount <= 0f) return 0f;
            if (evasion == null) bootstrap?.Services.TryGet(out evasion);
            if (evasion != null && evasion.IsInvulnerable) { bootstrap?.Events.RaiseDodgeEvaded(hasOrigin ? origin : transform.position); return 0f; } // roll i-frames
            float applied = ApplyDamageInternal(amount * balance.DefenseScale / (balance.DefenseScale + modifiers.Defense), origin, hasOrigin);
            if (applied > 0f) bootstrap?.Events.RaisePhysicalDamageApplied(amount);
            return applied;
        }
        /// <summary>Restores finite nonnegative health, food and hydration, including revival.</summary>
        public void Restore(float healing, float food, float water)
        {
            bool dead = IsDead;
            if (float.IsFinite(healing)) health = Mathf.Clamp(health + Mathf.Max(0f, healing), 0f, balance.MaxHealth);
            if (float.IsFinite(food)) hunger = Mathf.Clamp(hunger + Mathf.Max(0f, food), 0f, balance.MaxVital);
            if (float.IsFinite(water)) thirst = Mathf.Clamp(thirst + Mathf.Max(0f, water), 0f, balance.MaxVital);
            if (dead && !IsDead) { elapsed = 0f; bootstrap?.Events.RaisePlayerRevived(); }
            Publish();
        }
        /// <summary>Eats hunger points for an effort such as waystone travel; false (and nothing spent) when there are not enough.</summary>
        public bool SpendHunger(float amount)
        {
            if (!float.IsFinite(amount) || amount < 0f || hunger < amount || IsDead) return false;
            if (amount > 0f) { hunger -= amount; Publish(); }
            return true;
        }
        /// <summary>Applies or refreshes a bounded timed condition.</summary>
        public void ApplyStatus(SurvivalStatus status, float seconds, float intensity = 1f)
        {
            int index = (int)status;
            if ((uint)index >= remaining.Length || !float.IsFinite(seconds) || !float.IsFinite(intensity) || seconds <= 0f || intensity <= 0f || IsDead) return;
            if (status == SurvivalStatus.Bleeding && modifiers != null) intensity *= 1f - modifiers.BleedResist;
            if (intensity <= 0f) return;
            remaining[index] = Mathf.Max(remaining[index], seconds); severity[index] = Mathf.Max(severity[index], Mathf.Clamp01(intensity));
            PublishStatus(index);
        }
        /// <summary>Removes a condition immediately, for example with medicine.</summary>
        public void ClearStatus(SurvivalStatus status)
        {
            int index = (int)status; if ((uint)index >= remaining.Length) return;
            remaining[index] = severity[index] = 0f; PublishStatus(index);
        }
        internal void SetClimateStatus(SurvivalStatus status, float intensity, float duration)
        {
            if (status != SurvivalStatus.Hypothermia && status != SurvivalStatus.HeatStroke) return;
            int index = (int)status;
            severity[index] = Mathf.Clamp01(intensity);
            remaining[index] = intensity > 0f ? duration + balance.SurvivalTick : 0f;
            PublishStatus(index);
        }
        /// <summary>Returns a value-only snapshot for UI initialization.</summary>
        public StatusSnapshot GetStatus(SurvivalStatus status)
        {
            int index = (int)status;
            return (uint)index < remaining.Length ? new StatusSnapshot(status, remaining[index], severity[index]) : default;
        }
        /// <summary>Sets environmental decay and stamina limits while preserving starvation.</summary>
        public void SetEnvironment(float foodDrain, float waterDrain, float capacity, float regeneration)
        {
            if (!float.IsFinite(foodDrain) || !float.IsFinite(waterDrain) || !float.IsFinite(capacity) || !float.IsFinite(regeneration)) return;
            hungerMultiplier = Mathf.Max(0f, foodDrain); thirstMultiplier = Mathf.Max(0f, waterDrain);
            capacityMultiplier = Mathf.Clamp01(capacity); regenerationMultiplier = Mathf.Max(0f, regeneration); Publish();
        }
        /// <summary>Delegates catalog grants to the registered inventory.</summary>
        public bool GiveItem(string itemId, int amount)
            => bootstrap != null && bootstrap.Services.TryGet(out IItemGiver inventory) && inventory.GiveItem(itemId, amount);
        /// <summary>Sets health, hunger, thirst, stamina, bleeding or poison for development.</summary>
        public bool SetStat(string statId, float value)
        {
            if (!enabled || !float.IsFinite(value)) return false;
            bool dead = IsDead;
            switch (statId)
            {
                case "health": health = Mathf.Clamp(value, 0f, balance.MaxHealth); break;
                case "hunger": hunger = Mathf.Clamp(value, 0f, balance.MaxVital); break;
                case "thirst": thirst = Mathf.Clamp(value, 0f, balance.MaxVital); break;
                case "stamina": stamina.SetCurrent(value); return true;
                case "bleeding": SetDebugStatus(SurvivalStatus.Bleeding, value); return true;
                case "poison": SetDebugStatus(SurvivalStatus.Poison, value); return true;
                case "armor":
                    if (bootstrap == null || !bootstrap.Services.TryGet(out EquipmentComponent armor)) return false;
                    armor.SetCondition(value / 100f); return true;
                case "wet": SetDebugStatus(SurvivalStatus.Wet, value); return true;
                default: return false;
            }
            Publish();
            if (dead && !IsDead) { elapsed = 0f; bootstrap?.Events.RaisePlayerRevived(); }
            else if (!dead && IsDead) bootstrap?.Events.RaisePlayerDied();
            return true;
        }
        private void SetDebugStatus(SurvivalStatus status, float value)
        { if (value <= 0f) ClearStatus(status); else ApplyStatus(status, balance.StatusDuration, value); }
        private void Publish()
        {
            if (balance == null) return;
            stamina.SetSurvivalLimits((hunger <= 0f ? balance.StarvingStaminaFraction : 1f) * capacityMultiplier, regenerationMultiplier);
            movement.SetIncapacitated(IsDead);
            bootstrap?.Events.RaiseStatChanged("health", health / balance.MaxHealth);
            bootstrap?.Events.RaiseStatChanged("hunger", hunger / balance.MaxVital);
            bootstrap?.Events.RaiseStatChanged("thirst", thirst / balance.MaxVital);
        }
        private void PublishStatuses() { for (int i = 0; i < remaining.Length; i++) PublishStatus(i); }
        private void PublishStatus(int index) => bootstrap?.Events.RaiseStatusChanged(new StatusSnapshot((SurvivalStatus)index, remaining[index], severity[index]));
    }
}

