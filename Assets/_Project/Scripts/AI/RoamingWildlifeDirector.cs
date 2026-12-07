using Abyss.Core;
using UnityEngine;
namespace Abyss.AI
{
    /// <summary>Keeps a few creatures of the explorer's current layer roaming on real streamed terrain around them:
    /// spawns out of sight at a spaced distance, recycles far ones and respawns kills after a delay. Allocation-free.</summary>
    public sealed class RoamingWildlifeDirector : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Explorer root.")] private Transform player;
        [SerializeField, Tooltip("Main camera (spawns stay out of view).")] private Transform view;
        [SerializeField, Tooltip("Roaming tuning.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Prewarmed pool; each actor keeps its species definition.")] private WildlifeFSM[] pool = new WildlifeFSM[0];
        private readonly RaycastHit[] hits = new RaycastHit[4];
        private float[] availableAt;
        private bool[] active;
        private IAbyssWorldState world;
        private float nextSpawn;
        private int cursor;
        /// <summary>Pool size.</summary>
        public int PoolSize => pool.Length;
        /// <summary>Currently roaming creatures.</summary>
        public int ActiveCount { get { int n = 0; for (int i = 0; i < pool.Length; i++) if (active[i]) n++; return n; } }
        /// <summary>Wires the generated pool.</summary>
        public void Configure(Transform explorer, Transform camera, GameBalanceSO tuning, WildlifeFSM[] actors) { player = explorer; view = camera; balance = tuning; pool = actors; }
        private void Awake() { availableAt = new float[pool.Length]; active = new bool[pool.Length]; }
        private void OnEnable() { for (int i = 0; i < pool.Length; i++) if (pool[i] != null) pool[i].Died += OnDied; }
        private void OnDisable() { for (int i = 0; i < pool.Length; i++) if (pool[i] != null) pool[i].Died -= OnDied; }
        private void Start()
        {
            GameBootstrap.Instance.Services.TryGet(out world);
            for (int i = 0; i < pool.Length; i++) Park(i);
        }
        private void OnDied(WildlifeFSM actor)
        { for (int i = 0; i < pool.Length; i++) if (pool[i] == actor) availableAt[i] = Time.time + balance.RoamingRespawnSeconds; }
        private void Park(int i) { active[i] = false; pool[i].SetEncounterActive(false); pool[i].gameObject.SetActive(false); }
        private void Update()
        {
            if (world == null || !world.IsReady || Time.timeScale <= 0f) return;
            int layer = world.State.LayerId; Vector3 origin = player.position;
            float despawn = balance.RoamingDespawnDistance * balance.RoamingDespawnDistance;
            int running = 0;
            for (int i = 0; i < pool.Length; i++)
            {
                if (!active[i]) continue;
                WildlifeFSM actor = pool[i]; Vector3 offset = actor.transform.position - origin;
                bool wrongLayer = actor.Definition.Layer != layer;
                bool far = offset.sqrMagnitude > despawn && !InView(actor.transform.position);
                bool corpseGone = !actor.IsAlive && Time.time >= availableAt[i] - balance.RoamingRespawnSeconds * 0.5f && offset.sqrMagnitude > 900f;
                if (wrongLayer || far || corpseGone) { if (actor.IsAlive) availableAt[i] = 0f; Park(i); continue; }
                running++;
            }
            if (Time.time < nextSpawn || running >= balance.RoamingMaxActive || layer < 1 || layer > 5) return;
            nextSpawn = Time.time + balance.RoamingSpawnInterval;
            int pick = Pick(layer); if (pick < 0) return;
            if (!FindSpot(origin, out Vector3 spot)) return;
            WildlifeFSM chosen = pool[pick];
            chosen.gameObject.SetActive(true); chosen.SetEncounterActive(true); chosen.Relocate(spot, balance.RoamingTerritory); active[pick] = true;
        }
        private int Pick(int layer)
        {
            float total = 0f;
            for (int i = 0; i < pool.Length; i++) if (Eligible(i, layer)) total += pool[i].Definition.RoamWeight;
            if (total <= 0f) return -1;
            float roll = Random.value * total;
            for (int n = 0; n < pool.Length; n++)
            {
                int i = (cursor + n) % pool.Length; if (!Eligible(i, layer)) continue;
                roll -= pool[i].Definition.RoamWeight; if (roll <= 0f) { cursor = (i + 1) % pool.Length; return i; }
            }
            return -1;
        }
        private bool Eligible(int i, int layer) => !active[i] && Time.time >= availableAt[i] && pool[i].Definition.Layer == layer && pool[i].Definition.Roams;
        private bool FindSpot(Vector3 origin, out Vector3 spot)
        {
            float minSlope = Mathf.Cos(balance.RoamingMaxSlope * Mathf.Deg2Rad); float spacing = balance.RoamingSpacing * balance.RoamingSpacing;
            for (int attempt = 0; attempt < 6; attempt++)
            {
                Vector2 dir = Random.insideUnitCircle.normalized; float distance = Random.Range(balance.RoamingMinDistance, balance.RoamingMaxDistance);
                Vector3 probe = origin + new Vector3(dir.x, 0f, dir.y) * distance + Vector3.up * 40f;
                int count = Physics.RaycastNonAlloc(probe, Vector3.down, hits, 90f, (1 << Constants.GroundLayer) | (1 << Constants.ClimbableLayer), QueryTriggerInteraction.Ignore);
                if (count == 0) continue;
                int best = 0; for (int h = 1; h < count; h++) if (hits[h].distance < hits[best].distance) best = h;
                RaycastHit hit = hits[best];
                if (hit.normal.y < minSlope || hit.collider.gameObject.layer != Constants.GroundLayer || InView(hit.point)) continue;
                bool crowded = false;
                for (int i = 0; i < pool.Length && !crowded; i++) crowded = active[i] && (pool[i].transform.position - hit.point).sqrMagnitude < spacing;
                if (crowded) continue;
                spot = hit.point + Vector3.up * 0.05f; return true;
            }
            spot = default; return false;
        }
        private bool InView(Vector3 point)
        {
            if (view == null) return false;
            Vector3 to = point - view.position; float d = to.magnitude;
            return d < balance.RoamingMinDistance * 0.6f || Vector3.Dot(view.forward, to / Mathf.Max(d, 0.01f)) > 0.55f;
        }
    }
}
