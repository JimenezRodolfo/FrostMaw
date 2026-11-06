using Abyss.AI;
using Abyss.Core;
using Abyss.Systems;
using Abyss.UI;
using UnityEditor;
using UnityEngine;
namespace Abyss.EditorTools
{
    public static partial class SOGenerators
    {
        /// <summary>Species definition directory.</summary>
        public const string WildlifePath = Constants.ProjectRoot + "/ScriptableObjects/Wildlife/";
        /// <summary>Creates the nine GDD species and finite corpse resources while preserving authored species statistics.</summary>
        public static void GenerateWildlifeData()
        {
            string[] ids = { "frost_wolf", "white_raptor", "giant_insect", "tree_stalker", "rock_scorpion", "dune_worm", "mineral_golem", "sonic_bat", "floral_apex" };
            float[] health = { 60f, 45f, 75f, 70f, 90f, 100f, 160f, 55f, 140f };
            float[] speed = { 3.2f, 4f, 3.5f, 4f, 2.8f, 3.5f, 1.5f, 4.5f, 6f };
            float[] damage = { 12f, 10f, 14f, 15f, 18f, 20f, 28f, 10f, 22f };
            WildlifeSpecial[] specials = { WildlifeSpecial.None, WildlifeSpecial.None, WildlifeSpecial.PoisonAmbush, WildlifeSpecial.PoisonAmbush, WildlifeSpecial.BurrowArea, WildlifeSpecial.BurrowArea, WildlifeSpecial.Heavy, WildlifeSpecial.Sonic, WildlifeSpecial.FloralAmbush };
            for (int i = 0; i < ids.Length; i++)
            {
                string path = WildlifePath + ids[i] + ".asset"; if (AssetDatabase.LoadAssetAtPath<WildlifeDefinitionSO>(path) != null) continue;
                WildlifeDefinitionSO data = EnsureAsset<WildlifeDefinitionSO>(path); SerializedObject s = new SerializedObject(data);
                s.FindProperty("nameKey").stringValue = "fauna." + ids[i]; s.FindProperty("layer").intValue = i / 2 + 1;
                s.FindProperty("special").enumValueIndex = (int)specials[i]; s.FindProperty("health").floatValue = health[i]; s.FindProperty("speed").floatValue = speed[i]; s.FindProperty("damage").floatValue = damage[i];
                s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(data);
            }
            ItemDataSO pelt = Item<ItemDataSO>("wolf_pelt", 0.25f), hunter = Item<ItemDataSO>("apex_pelt", 0.2f), crystal = Item<ItemDataSO>("crystal_shard", 0.3f);
            Node("corpse_meat", AssetDatabase.LoadAssetAtPath<ItemDataSO>(ItemsPath + "raw_meat.asset"), ToolKind.Knife, 0, 1, 0f, "fauna.skin");
            Node("corpse_pelt", pelt, ToolKind.Knife, 0, 1, 0f, "fauna.skin"); Node("corpse_apex", hunter, ToolKind.Knife, 0, 1, 0f, "fauna.skin");
            Node("corpse_crystal", crystal, ToolKind.Pickaxe, 0, 1, 0f, "survival.mine");
            Node("crystal_shard", crystal, ToolKind.Pickaxe, 1, 20, 0f, "survival.mine");
            foreach (string id in new[] { "corpse_crystal", "crystal_shard" })
            {
                ResourceNodeSO node = AssetDatabase.LoadAssetAtPath<ResourceNodeSO>(NodesPath + id + ".asset");
                if (node.IsCrystal) continue;
                SerializedObject crystalNode = new SerializedObject(node); crystalNode.FindProperty("crystal").boolValue = true;
                crystalNode.FindProperty("durabilityMultiplier").floatValue = Mathf.Max(2f, node.DurabilityMultiplier);
                crystalNode.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(node);
            }
            newlyCreated.Clear(); AssetDatabase.SaveAssets();
        }
    }
    public static partial class BatchSceneBuilder
    {
        private static void AddWildlifeStrings()
        {
            LocalizationTableSO table = AssetDatabase.LoadAssetAtPath<LocalizationTableSO>(UIBuilder.StringsPath); SerializedObject s = new SerializedObject(table); SerializedProperty e = s.FindProperty("entries");
            string[] ids = { "frost_wolf", "white_raptor", "giant_insect", "tree_stalker", "rock_scorpion", "dune_worm", "mineral_golem", "sonic_bat", "floral_apex" };
            string[] es = { "Lobo de escarcha", "Rapaz blanca", "Insecto gigante", "Acechador arbóreo", "Escorpión de roca", "Gusano de duna", "Gólem mineral", "Murciélago sónico", "Depredador alfa floral" };
            string[] en = { "Frost wolf", "White raptor", "Giant insect", "Tree stalker", "Rock scorpion", "Dune worm", "Mineral golem", "Sonic bat", "Floral apex predator" };
            for (int i = 0; i < ids.Length; i++) AddEntry(e, "fauna." + ids[i], es[i], en[i]);
            AddEntry(e, "fauna.skin", "[E] Desollar cadáver", "[E] Skin carcass"); AddEntry(e, "combat.disoriented", "Desorientación sónica: movimiento reducido", "Sonic disorientation: movement slowed");
            AddEntry(e, "item.apex_pelt", "Piel de depredador alfa", "Apex pelt"); AddEntry(e, "description.apex_pelt", "Piel ligera para ropa resistente a hemorragias.", "Light pelt for bleeding-resistant clothing.");
            AddEntry(e, "item.crystal_shard", "Fragmento cristalino", "Crystal shard"); AddEntry(e, "description.crystal_shard", "Placa mineral para armadura cristalina.", "Mineral plate for crystal armor.");
            s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(table);
        }
    }
}
