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
        /// <summary>Colossi, one per layer 1-5 (models from Tools/AssetWork/Batch7/creatures).</summary>
        public static readonly string[] TitanIds = { "frost_mammoth", "canopy_serpent", "sand_leviathan", "crystal_spider", "corolla_stag" };
        private static readonly string[] TitanLootByLayer = { "corpse_pelt", "corpse_pelt", "corpse_pelt", "corpse_crystal", "corpse_apex" };

        /// <summary>Builds one colossus arena per layer at mid-depth, on the side of the shaft away from camps and rest ledges,
        /// so the climbing line stays open. Idempotent: the Batch 6 root is rebuilt from scratch each run.</summary>
        private static void BuildTitans(GameObject generated, Transform player, GameBalanceSO balance, UIThemeSO theme)
        {
            SOGenerators.GenerateTitanData();
            AbyssLayerSO[] layers = SOGenerators.LoadWorldLayers();
            Transform view = player.parent.GetComponentInChildren<Camera>(true).transform;
            Vector2 size = balance.TitanArenaSize;
            foreach (string id in TitanIds)
            {
                TitanDefinitionSO data = AssetDatabase.LoadAssetAtPath<TitanDefinitionSO>(SOGenerators.TitansPath + id + ".asset");
                if (data == null) continue;
                AbyssLayerSO layer = layers[data.Layer];
                Vector3 center = new Vector3(0f, Mathf.Round((layer.UpperY + layer.LowerY) * 0.5f), -(balance.ShaftRadius - size.y * 0.5f));
                GameObject encounter = new GameObject("TitanEncounter_" + data.Layer); encounter.transform.SetParent(generated.transform, false); encounter.transform.position = center;
                Primitive("TitanArenaGround", PrimitiveType.Cube, encounter.transform, Vector3.down * 0.3f, new Vector3(size.x, 0.6f, size.y), EnsureMaterial("TitanArena_" + data.Layer, theme.LayerAccent(data.Layer)), Constants.GroundLayer);
                GameObject actor = new GameObject(id); actor.layer = Constants.EnemyLayer; actor.transform.SetParent(encounter.transform, false);
                actor.transform.localPosition = Vector3.up * 0.05f; actor.transform.rotation = Quaternion.identity; // faces the open shaft
                CharacterController capsule = actor.AddComponent<CharacterController>();
                capsule.radius = data.CapsuleRadius; capsule.height = Mathf.Max(data.CapsuleHeight, data.CapsuleRadius * 2f + 0.1f);
                capsule.center = Vector3.up * capsule.height * 0.5f; capsule.stepOffset = Mathf.Min(0.6f, capsule.height * 0.3f); capsule.skinWidth = 0.08f;
                TitanAI ai = actor.AddComponent<TitanAI>();
                actor.AddComponent<CombatHitbox>().Configure(ai, capsule);
                GameObject model = new GameObject("CreatureModel"); model.transform.SetParent(actor.transform, false);
                GameObject body = Primitive("FacetedBody", PrimitiveType.Capsule, model.transform, capsule.center, new Vector3(capsule.radius * 2f, capsule.height * 0.5f, capsule.radius * 2f), EnsureMaterial("Titan_" + id, theme.LayerAccent(data.Layer)), Constants.EnemyLayer);
                Object.DestroyImmediate(body.GetComponent<Collider>()); // placeholder until the generated model is attached
                GameObject warning = Primitive("SlamTelegraph", PrimitiveType.Cylinder, encounter.transform, Vector3.up * 0.04f, Vector3.one, EnsureMaterial("SlamTelegraph", theme.Warning), Constants.InteractableLayer);
                Object.DestroyImmediate(warning.GetComponent<Collider>()); warning.SetActive(false);
                ExtractableNode[] loot = new ExtractableNode[3];
                for (int i = 0; i < loot.Length; i++)
                {
                    string resource = i < 2 ? "corpse_meat" : TitanLootByLayer[data.Layer - 1];
                    Vector3 spot = new Vector3((i - 1) * 1.6f, 0.25f, -capsule.radius - 0.6f);
                    GameObject drop = Primitive("TitanCorpseYield_" + i, PrimitiveType.Cube, actor.transform, spot, Vector3.one * 0.45f, EnsureMaterial("CorpseYield", theme.Trail), Constants.InteractableLayer);
                    loot[i] = drop.AddComponent<ExtractableNode>(); loot[i].Configure(AssetDatabase.LoadAssetAtPath<ResourceNodeSO>(SOGenerators.NodesPath + resource + ".asset"), drop.GetComponent<Renderer>());
                }
                GameObject marker = BuildTargetMarker(actor.transform, ai, data.NameKey, data.Health, view, theme);
                marker.transform.localPosition = Vector3.up * (capsule.height + 1f);
                Vector2 half = new Vector2(Mathf.Max(0.5f, size.x * 0.5f - capsule.radius - 0.5f), Mathf.Max(0.5f, size.y * 0.5f - capsule.radius - 0.5f));
                ai.Configure(data, balance, player.GetComponent<VitalsComponent>(), player.GetComponent<ThirdPersonClimbController>(), model, marker, warning, loot, center, half);
            }
            AddTitanStrings();
        }

        private static void AddTitanStrings()
        {
            LocalizationTableSO table = AssetDatabase.LoadAssetAtPath<LocalizationTableSO>(UIBuilder.StringsPath); SerializedObject s = new SerializedObject(table); SerializedProperty e = s.FindProperty("entries");
            string[] es = { "Mamut de escarcha antiguo", "Serpiente del dosel", "Leviatán de las arenas", "Araña de prisma", "Ciervo corola" };
            string[] en = { "Ancient frost mammoth", "Canopy serpent", "Sand leviathan", "Prism spider", "Corolla stag" };
            for (int i = 0; i < TitanIds.Length; i++) AddEntry(e, "titan." + TitanIds[i], es[i], en[i]);
            s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(table);
        }
    }
}
