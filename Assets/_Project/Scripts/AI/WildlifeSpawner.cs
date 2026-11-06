using Abyss.Core;
using UnityEngine;
namespace Abyss.AI
{
    /// <summary>Prewarmed biome encounter preserving deaths and loot through streaming-window changes.</summary>
    public sealed class WildlifeSpawner : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Explorer outside streamed terrain.")] private Transform player;
        [SerializeField, Tooltip("Encounter activation tuning.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Prebuilt arena collision and model.")] private GameObject arena;
        [SerializeField, Tooltip("Prewarmed wildlife.")] private WildlifeFSM[] actors;
        private IAbyssWorldState world;
        private bool active;
        /// <summary>Number of persistent actors in this encounter.</summary>
        public int ActorCount => actors.Length;
        /// <summary>Reads a generated creature.</summary>
        public WildlifeFSM GetActor(int index) => (uint)index < actors.Length ? actors[index] : null;
        /// <summary>Wires bounded collision, player and prewarmed actors.</summary>
        public void Configure(Transform target, GameBalanceSO tuning, GameObject ground, WildlifeFSM[] wildlife) { player = target; balance = tuning; arena = ground; actors = wildlife; }
        private void Start() { GameBootstrap.Instance.Services.TryGet(out world); Apply(false); }
        private void Update()
        {
            bool near = world != null && world.IsReady && Mathf.Abs(player.position.y - transform.position.y) <= balance.EncounterVerticalWindow;
            if (near != active) Apply(near);
        }
        private void Apply(bool value) { active = value; arena.SetActive(value); for (int i = 0; i < actors.Length; i++) actors[i].SetEncounterActive(value); }
    }
}
