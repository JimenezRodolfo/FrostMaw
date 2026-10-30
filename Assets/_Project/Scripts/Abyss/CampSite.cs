using Abyss.Core;
using UnityEngine;
namespace Abyss.Systems
{
    /// <summary>Streamed camp presentation delegates durable activation, stash and save state to the expedition.</summary>
    [DefaultExecutionOrder(100)]
    public sealed class CampSite : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Stable camp definition.")] private CampDefinitionSO definition;
        [SerializeField, Tooltip("Founded fire visual.")] private GameObject fire;
        [SerializeField, Tooltip("Cooking and camp repair permission.")] private CraftingStationPoint station;
        private ExpeditionController expedition;
        private GameEvents events;
        /// <summary>Persistent camp definition.</summary>
        public CampDefinitionSO Definition => definition;
        /// <summary>Wires generated camp visuals and permissions.</summary>
        public void Configure(CampDefinitionSO data, GameObject flame, CraftingStationPoint cooking)
        { definition = data; fire = flame; station = cooking; }
        private void OnEnable()
        {
            if (definition == null || GameBootstrap.Instance == null) return;
            events = GameBootstrap.Instance.Events; events.ExpeditionChanged += Refresh;
            GameBootstrap.Instance.Services.TryGet(out expedition); Refresh();
        }
        private void OnDisable() { if (events != null) events.ExpeditionChanged -= Refresh; }
        private void Refresh()
        {
            bool founded = expedition != null && expedition.IsCampFounded(definition.CampId);
            fire.SetActive(founded); station.enabled = founded;
        }
    }
}
