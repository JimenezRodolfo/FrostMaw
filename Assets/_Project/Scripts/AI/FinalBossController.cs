using UnityEngine;
namespace Abyss.AI
{
    /// <summary>Vibration-only Guardian with three health-driven pursuit and telegraphed slam phases; shaft remains open.</summary>
    public sealed class FinalBossController : BlindVibrationAI
    {
        /// <summary>Guardian health from the tuning hub.</summary>
        public override float MaximumHealth => balance.GuardianHealth;
        /// <summary>Current phase, increasing at the authored health thresholds.</summary>
        public int Phase => Health / MaximumHealth <= balance.GuardianThresholds.y ? 3 : Health / MaximumHealth <= balance.GuardianThresholds.x ? 2 : 1;
        /// <summary>Current phase pursuit speed.</summary>
        protected override float Speed => balance.GuardianSpeed[Phase - 1];
        /// <summary>Current phase slam damage.</summary>
        protected override float Damage => balance.GuardianDamage[Phase - 1];
        /// <summary>Current phase telegraph duration.</summary>
        protected override float Windup => balance.GuardianWindup[Phase - 1];
        /// <summary>Current phase area attack radius.</summary>
        protected override float AttackRange => balance.GuardianRange[Phase - 1];
        /// <summary>Publishes phase transitions and defeat after committed actual damage.</summary>
        public override float ReceiveDamage(float amount, Vector3 origin)
        {
            int previous = Phase; float actual = base.ReceiveDamage(amount, origin);
            if (actual > 0f)
            {
                if (!IsAlive) Abyss.Core.GameBootstrap.Instance.Events.RaiseNotification("guardian.defeated");
                else if (Phase != previous) Abyss.Core.GameBootstrap.Instance.Events.RaiseNotification(Phase == 3 ? "guardian.phase3" : "guardian.phase2");
            }
            return actual;
        }
        /// <summary>The Guardian never walks into the final shaft.</summary>
        protected override bool AvoidShaft => true;
    }
}
