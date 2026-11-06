using Abyss.AI;
using Abyss.Core;
using Abyss.Player;
using Abyss.Systems;
using Abyss.UI;
using UnityEditor;
using UnityEngine;
namespace Abyss.EditorTools
{
    public static partial class BatchSceneBuilder
    {
        private static void BuildWildlife(GameObject generated, Transform player, GameBalanceSO balance, UIThemeSO theme)
        {
            string[] ids = { "frost_wolf", "white_raptor", "giant_insect", "tree_stalker", "rock_scorpion", "dune_worm", "mineral_golem", "sonic_bat", "floral_apex", "floral_apex" };
            CampDefinitionSO[] camps = SOGenerators.LoadCamps();
            for (int layer = 1; layer <= 5; layer++)
            {
                GameObject encounter = new GameObject("WildlifeEncounter_" + layer); encounter.transform.SetParent(generated.transform, false);
                Vector3 center = new Vector3(0f, camps[layer].Position.y, balance.ShaftRadius - 9f); encounter.transform.position = center;
                GameObject arena = Primitive("EncounterGround", PrimitiveType.Cube, encounter.transform, Vector3.down * 0.3f, new Vector3(14f, 0.6f, 14f), EnsureMaterial("EncounterGround_" + layer, theme.LayerAccent(layer)), Constants.GroundLayer);
                WildlifeFSM[] actors = new WildlifeFSM[2];
                for (int n = 0; n < actors.Length; n++)
                {
                    WildlifeDefinitionSO data = AssetDatabase.LoadAssetAtPath<WildlifeDefinitionSO>(SOGenerators.WildlifePath + ids[(layer - 1) * 2 + n] + ".asset");
                    GameObject creature = new GameObject(ids[(layer - 1) * 2 + n]); creature.layer = Constants.EnemyLayer; creature.transform.SetParent(encounter.transform, false);
                    creature.transform.localPosition = new Vector3(n == 0 ? -3f : 3f, 0.05f, -2f); creature.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                    CharacterController capsule = creature.AddComponent<CharacterController>(); capsule.height = 2f; capsule.radius = 0.45f; capsule.center = Vector3.up;
                    actors[n] = layer == 5 ? creature.AddComponent<ApexPredatorAI>() : creature.AddComponent<WildlifeFSM>();
                    creature.AddComponent<CombatHitbox>().Configure(actors[n], capsule);
                    GameObject model = new GameObject("CreatureModel"); model.transform.SetParent(creature.transform, false);
                    Material body = EnsureMaterial("Fauna_" + data.name, theme.LayerAccent(layer));
                    GameObject torso = Primitive("FacetedBody", layer == 4 && n == 0 ? PrimitiveType.Cube : PrimitiveType.Capsule, model.transform, Vector3.up, layer == 5 ? new Vector3(0.9f, 0.75f, 1.2f) : new Vector3(0.75f, 0.8f, 0.75f), body, Constants.EnemyLayer); Object.DestroyImmediate(torso.GetComponent<Collider>());
                    GameObject snout = Primitive("FacingMuzzle", PrimitiveType.Cube, model.transform, new Vector3(0f, 1.1f, 0.6f), new Vector3(0.4f, 0.35f, 0.6f), body, Constants.EnemyLayer); Object.DestroyImmediate(snout.GetComponent<Collider>());
                    GameObject decoy = Primitive(layer == 5 ? "CamouflageFlowers" : "AmbushCover", PrimitiveType.Sphere, creature.transform, Vector3.up * 0.2f, new Vector3(1.4f, 0.4f, 1.4f), EnsureMaterial("Ambush_" + layer, theme.LayerAccent(layer)), Constants.InteractableLayer); Object.DestroyImmediate(decoy.GetComponent<Collider>());
                    if (layer == 5) for (int petal = 0; petal < 5; petal++)
                    {
                        GameObject flower = Primitive("Petal", PrimitiveType.Cube, decoy.transform, Quaternion.Euler(0f, petal * 72f, 0f) * Vector3.forward * 0.45f + Vector3.up * 0.3f, new Vector3(0.25f, 0.7f, 0.45f), EnsureMaterial("ApexPetal", theme.Warning), Constants.InteractableLayer); Object.DestroyImmediate(flower.GetComponent<Collider>());
                    }
                    ExtractableNode[] loot = new ExtractableNode[2];
                    for (int i = 0; i < loot.Length; i++)
                    {
                        string resource = layer == 4 && n == 0 ? "corpse_crystal" : i == 0 ? "corpse_meat" : layer == 5 ? "corpse_apex" : "corpse_pelt";
                        GameObject drop = Primitive("CorpseYield_" + i, PrimitiveType.Cube, creature.transform, new Vector3(i == 0 ? -0.55f : 0.55f, 0.2f, 0f), Vector3.one * 0.35f, EnsureMaterial("CorpseYield", theme.Trail), Constants.InteractableLayer);
                        loot[i] = drop.AddComponent<ExtractableNode>(); loot[i].Configure(AssetDatabase.LoadAssetAtPath<ResourceNodeSO>(SOGenerators.NodesPath + resource + ".asset"), drop.GetComponent<Renderer>());
                    }
                    actors[n].ConfigureMarker(BuildTargetMarker(creature.transform, actors[n], data.NameKey, data.Health, player.parent.GetComponentInChildren<Camera>(true).transform, theme));
                    actors[n].Configure(data, balance, player.GetComponent<VitalsComponent>(), player.GetComponent<PlayerStatsModifier>(), model, decoy, loot, center);
                }
                encounter.AddComponent<WildlifeSpawner>().Configure(player, balance, arena, actors);
            }
        }
    }
}
