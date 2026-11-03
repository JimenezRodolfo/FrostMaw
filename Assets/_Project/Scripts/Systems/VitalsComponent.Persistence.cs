using Abyss.Core;
namespace Abyss.Systems
{
    public sealed partial class VitalsComponent
    {
        /// <summary>Captures the fixed status array outside per-frame simulation.</summary>
        public StatusRecord[] CaptureStatuses()
        { StatusRecord[] result = new StatusRecord[remaining.Length]; for (int i = 0; i < result.Length; i++) result[i] = new StatusRecord { seconds = remaining[i], severity = severity[i] }; return result; }
        /// <summary>Checks the complete vital/status payload before any restore mutation.</summary>
        public bool CanRestoreState(ExpeditionSaveData data)
        {
            if (data == null || !Bounded(data.health, 0f, balance.MaxHealth) || data.health <= 0f || !Bounded(data.hunger, 0f, balance.MaxVital) || !Bounded(data.thirst, 0f, balance.MaxVital) || !float.IsFinite(data.stamina) || data.stamina < 0f) return false;
            if (!Bounded(data.hypothermia, 0f, 1f) || !Bounded(data.heatStroke, 0f, 1f) || data.statuses == null || data.statuses.Length != remaining.Length) return false;
            for (int i = 0; i < remaining.Length; i++)
                if (!float.IsFinite(data.statuses[i].seconds) || data.statuses[i].seconds < 0f || !Bounded(data.statuses[i].severity, 0f, 1f) || (data.statuses[i].seconds == 0f && data.statuses[i].severity != 0f)) return false;
            return true;
        }
        private static bool Bounded(float value, float minimum, float maximum) => float.IsFinite(value) && value >= minimum && value <= maximum;
        /// <summary>Restores validated vitals and conditions with a fresh survival clock.</summary>
        public bool TryRestoreState(ExpeditionSaveData data)
        {
            if (!CanRestoreState(data)) return false;
            bool dead = IsDead; health = data.health; hunger = data.hunger; thirst = data.thirst; elapsed = 0f;
            for (int i = 0; i < remaining.Length; i++) { remaining[i] = data.statuses[i].seconds; severity[i] = data.statuses[i].severity; }
            Publish(); PublishStatuses(); if (dead) bootstrap?.Events.RaisePlayerRevived(); return true;
        }
        /// <summary>Resets conditions and restores survival resources at a safe respawn destination.</summary>
        public void ResetForRespawn()
        {
            bool dead = IsDead; health = balance.MaxHealth; hunger = thirst = balance.MaxVital; elapsed = 0f;
            for (int i = 0; i < remaining.Length; i++) remaining[i] = severity[i] = 0f;
            Publish(); PublishStatuses(); if (dead) bootstrap?.Events.RaisePlayerRevived();
        }
    }
}
