using UnityEngine;
namespace Abyss.Core
{
    public sealed partial class GameBalanceSO
    {
        [Header("Titans")]
        [SerializeField, Tooltip("Roar / stare before a colossus starts chasing (s)."), Range(0f, 5f)] private float titanAlertSeconds = 1.6f;
        [SerializeField, Tooltip("Turn rate of colossi (deg/s)."), Range(10f, 360f)] private float titanTurnSpeed = 70f;
        [SerializeField, Tooltip("Roaming speed as a fraction of chase speed."), Range(0.1f, 1f)] private float titanRoamFactor = 0.35f;
        [SerializeField, Tooltip("Seconds between roaming waypoints."), Range(1f, 20f)] private float titanRoamInterval = 6f;
        [SerializeField, Tooltip("Horizontal knockback from a landed slam (m/s)."), Range(0f, 30f)] private float titanKnockback = 11f;
        [SerializeField, Tooltip("Camera trauma at the slam centre."), Range(0f, 1f)] private float titanSlamShake = 0.65f;
        [SerializeField, Tooltip("Camera trauma of a roar."), Range(0f, 1f)] private float titanRoarShake = 0.3f;
        [SerializeField, Tooltip("Distance over which slam/roar shake fades out (m)."), Range(5f, 100f)] private float titanShakeRange = 35f;
        [SerializeField, Tooltip("Vertical tolerance for a slam to hit (m)."), Range(0.5f, 10f)] private float titanSlamHeight = 3f;
        [SerializeField, Tooltip("Arena platform size (x, z) in metres; kept clear of the camp side of the shaft.")] private Vector2 titanArenaSize = new Vector2(22f, 14f);

        /// <summary>Alert duration before a chase (s).</summary>
        public float TitanAlertSeconds => titanAlertSeconds;
        /// <summary>Turn rate (deg/s).</summary>
        public float TitanTurnSpeed => titanTurnSpeed;
        /// <summary>Roam speed fraction.</summary>
        public float TitanRoamFactor => titanRoamFactor;
        /// <summary>Seconds between roam waypoints.</summary>
        public float TitanRoamInterval => titanRoamInterval;
        /// <summary>Slam knockback (m/s).</summary>
        public float TitanKnockback => titanKnockback;
        /// <summary>Slam shake at the centre.</summary>
        public float TitanSlamShake => titanSlamShake;
        /// <summary>Roar shake.</summary>
        public float TitanRoarShake => titanRoarShake;
        /// <summary>Shake falloff distance (m).</summary>
        public float TitanShakeRange => titanShakeRange;
        /// <summary>Slam vertical tolerance (m).</summary>
        public float TitanSlamHeight => titanSlamHeight;
        /// <summary>Arena platform size (m).</summary>
        public Vector2 TitanArenaSize => titanArenaSize;
    }
}
