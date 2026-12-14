using System.Collections.Generic;
using Abyss.AI;
using Abyss.Core;
using Abyss.Systems;
using UnityEditor;
using UnityEngine;
namespace Abyss.EditorTools
{
    public static partial class SOGenerators
    {
        /// <summary>Quest definition directory.</summary>
        public const string QuestPath = Constants.ProjectRoot + "/ScriptableObjects/Quests/";

        private struct QuestSpec
        {
            public string Id; public int Layer; public bool Main; public int Minutes; public string[] Pre; public int Level;
            public QuestObjective Objective; public string Target; public int Amount; public int Xp; public int Coins; public string RewardItem; public int RewardAmount;
            public QuestSpec(string id, int layer, bool main, int minutes, string[] pre, QuestObjective objective, string target, int amount, int xp, int coins, string rewardItem = null, int rewardAmount = 0, int level = 1)
            { Id = id; Layer = layer; Main = main; Minutes = minutes; Pre = pre; Objective = objective; Target = target; Amount = amount; Xp = xp; Coins = coins; RewardItem = rewardItem; RewardAmount = rewardAmount; Level = level; }
        }

        /// <summary>Elder quests for the Hub, Frost Gorge and Weeping Jungle (Batch 9 scope; ~11 h of the 24 h plan). Order = board order.</summary>
        private static readonly QuestSpec[] QuestSpecs =
        {
            // ---- Layer 0 / 1: the rookie's first descents (~5.5 h)
            new QuestSpec("q_return_home", 0, true, 15, new string[0], QuestObjective.ReturnToHub, "", 1, 80, 30),
            new QuestSpec("q_way_down", 0, true, 10, new[] { "q_return_home" }, QuestObjective.ReachPlace, "waystone_layer_1", 1, 90, 30), // layer 0 ends: the way down into the gorge
            new QuestSpec("q_first_relic", 1, true, 25, new[] { "q_way_down" }, QuestObjective.ExtractRelic, "layer_1_relic", 1, 150, 60),
            new QuestSpec("q_first_sale", 0, true, 10, new[] { "q_first_relic" }, QuestObjective.SellRelics, "", 1, 100, 40),
            new QuestSpec("q_firewood", 0, false, 15, new[] { "q_return_home" }, QuestObjective.DeliverItem, "wood", 10, 70, 40, "piton", 4),
            new QuestSpec("q_wolf_pelts", 1, false, 30, new[] { "q_return_home" }, QuestObjective.GatherItem, "wolf_pelt", 6, 140, 80),
            new QuestSpec("q_frostpine_coat", 1, true, 25, new[] { "q_first_sale", "q_wolf_pelts" }, QuestObjective.CraftItem, "frostpine_torso", 1, 180, 60),
            new QuestSpec("q_wolf_cull", 1, false, 30, new[] { "q_first_relic" }, QuestObjective.KillCreature, "frost_wolf", 3, 170, 90, "bandage", 3),
            new QuestSpec("q_harrier_skies", 1, false, 25, new[] { "q_wolf_cull" }, QuestObjective.KillCreature, "blizzard_harrier", 2, 190, 100),
            new QuestSpec("q_ram_path", 1, false, 25, new[] { "q_wolf_cull" }, QuestObjective.KillCreature, "crag_ram", 2, 190, 100, "cooked_meat", 4),
            new QuestSpec("q_quartz_lamps", 1, false, 20, new[] { "q_first_relic" }, QuestObjective.GatherItem, "quartz", 12, 110, 70),
            new QuestSpec("q_gorge_relics", 1, true, 40, new[] { "q_frostpine_coat" }, QuestObjective.ExtractRelic, "layer_1_relic", 3, 320, 150, "repair_kit", 2),
            new QuestSpec("q_bronze_echo", 1, false, 30, new[] { "q_gorge_relics" }, QuestObjective.ExtractRelic, "bronze_relic", 1, 220, 120),
            new QuestSpec("q_village_fund", 0, false, 35, new[] { "q_first_sale" }, QuestObjective.EarnCoins, "", 500, 230, 0, "piton", 6),
            new QuestSpec("q_gorge_floor", 1, true, 30, new[] { "q_gorge_relics" }, QuestObjective.ReachPlace, "passage_0", 1, 300, 140, level: 4), // layer 1 ends: the cave into the jungle
            // ---- Layer 2: the Weeping Jungle (~5.5 h)
            new QuestSpec("q_into_canopy", 2, true, 30, new[] { "q_gorge_floor" }, QuestObjective.FoundCamp, "camp_2", 1, 340, 160, level: 5),
            new QuestSpec("q_canopy_waystone", 2, false, 10, new[] { "q_gorge_floor" }, QuestObjective.ReachPlace, "waystone_layer_2", 1, 160, 60),
            new QuestSpec("q_true_axe", 2, false, 20, new[] { "q_into_canopy" }, QuestObjective.CraftItem, "axe", 1, 200, 80),
            new QuestSpec("q_jungle_timber", 2, false, 25, new[] { "q_true_axe" }, QuestObjective.GatherItem, "wood", 20, 240, 110, "piton", 4),
            new QuestSpec("q_resin_harvest", 2, false, 25, new[] { "q_into_canopy" }, QuestObjective.GatherItem, "resin", 10, 220, 100),
            new QuestSpec("q_resin_cloak", 2, true, 25, new[] { "q_resin_harvest" }, QuestObjective.CraftItem, "resin_torso", 1, 260, 90),
            new QuestSpec("q_canopy_relics", 2, true, 40, new[] { "q_into_canopy" }, QuestObjective.ExtractRelic, "layer_2_relic", 2, 380, 180),
            new QuestSpec("q_healer_herbs", 2, false, 20, new[] { "q_into_canopy" }, QuestObjective.DeliverItem, "herb", 15, 180, 90, "antidote", 3),
            new QuestSpec("q_insect_nest", 2, false, 30, new[] { "q_into_canopy" }, QuestObjective.KillCreature, "giant_insect", 3, 260, 130),
            new QuestSpec("q_weeping_toads", 2, false, 30, new[] { "q_insect_nest" }, QuestObjective.KillCreature, "weeping_toad", 3, 270, 130, "antidote", 2),
            new QuestSpec("q_moss_moths", 2, false, 25, new[] { "q_insect_nest" }, QuestObjective.KillCreature, "moss_moth", 2, 260, 130),
            new QuestSpec("q_stalker_hunt", 2, false, 35, new[] { "q_weeping_toads" }, QuestObjective.KillCreature, "tree_stalker", 2, 330, 170, level: 7),
            new QuestSpec("q_canopy_trade", 2, true, 40, new[] { "q_canopy_relics", "q_resin_cloak" }, QuestObjective.SellRelics, "layer_2_relic", 4, 420, 0),
            new QuestSpec("q_canopy_floor", 2, true, 35, new[] { "q_canopy_trade" }, QuestObjective.ReachPlace, "passage_1", 1, 520, 260, level: 8), // layer 2 ends: the breach into the basin
        };

        /// <summary>Creates or updates every quest asset and returns them in board order.</summary>
        public static QuestSO[] GenerateQuests()
        {
            System.IO.Directory.CreateDirectory(QuestPath);
            Dictionary<string, QuestSO> made = new Dictionary<string, QuestSO>();
            foreach (QuestSpec spec in QuestSpecs) made[spec.Id] = EnsureAsset<QuestSO>(QuestPath + spec.Id + ".asset");
            QuestSO[] board = new QuestSO[QuestSpecs.Length];
            for (int i = 0; i < QuestSpecs.Length; i++)
            {
                QuestSpec spec = QuestSpecs[i]; QuestSO quest = made[spec.Id]; board[i] = quest;
                SerializedObject s = new SerializedObject(quest);
                s.FindProperty("questId").stringValue = spec.Id; s.FindProperty("titleKey").stringValue = "quest." + spec.Id; s.FindProperty("descriptionKey").stringValue = "quest." + spec.Id + ".desc";
                s.FindProperty("layer").intValue = spec.Layer; s.FindProperty("main").boolValue = spec.Main; s.FindProperty("estimatedMinutes").intValue = spec.Minutes;
                s.FindProperty("requiredLevel").intValue = spec.Level; s.FindProperty("objective").enumValueIndex = (int)spec.Objective;
                s.FindProperty("targetId").stringValue = spec.Target; s.FindProperty("amount").intValue = spec.Amount;
                s.FindProperty("rewardExperience").intValue = spec.Xp; s.FindProperty("rewardCoins").intValue = spec.Coins;
                SerializedProperty pre = s.FindProperty("prerequisites"); pre.arraySize = spec.Pre.Length;
                for (int p = 0; p < spec.Pre.Length; p++) pre.GetArrayElementAtIndex(p).objectReferenceValue = made[spec.Pre[p]];
                SerializedProperty items = s.FindProperty("rewardItems");
                ItemDataSO reward = string.IsNullOrEmpty(spec.RewardItem) ? null : AssetDatabase.LoadAssetAtPath<ItemDataSO>(ItemsPath + spec.RewardItem + ".asset");
                items.arraySize = reward != null ? 1 : 0;
                if (reward != null) { items.GetArrayElementAtIndex(0).FindPropertyRelative("item").objectReferenceValue = reward; items.GetArrayElementAtIndex(0).FindPropertyRelative("amount").intValue = spec.RewardAmount; }
                s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(quest);
            }
            AssetDatabase.SaveAssets(); return board;
        }

        /// <summary>Batch 9 species: four new Meshy enemies, flying flags and roaming weights. The walking white raptor retires from roaming.</summary>
        public static void GenerateBatch9Wildlife()
        {
            string[] ids = { "blizzard_harrier", "crag_ram", "weeping_toad", "moss_moth" };
            int[] layers = { 1, 1, 2, 2 };
            float[] health = { 50f, 95f, 70f, 40f }, speed = { 6f, 4.2f, 2.6f, 4.6f }, damage = { 11f, 17f, 12f, 8f };
            WildlifeSpecial[] specials = { WildlifeSpecial.None, WildlifeSpecial.Heavy, WildlifeSpecial.PoisonAmbush, WildlifeSpecial.None };
            for (int i = 0; i < ids.Length; i++)
            {
                string path = WildlifePath + ids[i] + ".asset"; bool fresh = AssetDatabase.LoadAssetAtPath<WildlifeDefinitionSO>(path) == null;
                WildlifeDefinitionSO data = EnsureAsset<WildlifeDefinitionSO>(path); if (!fresh) continue;
                SerializedObject s = new SerializedObject(data);
                s.FindProperty("nameKey").stringValue = "fauna." + ids[i]; s.FindProperty("layer").intValue = layers[i]; s.FindProperty("special").enumValueIndex = (int)specials[i];
                s.FindProperty("health").floatValue = health[i]; s.FindProperty("speed").floatValue = speed[i]; s.FindProperty("damage").floatValue = damage[i];
                s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(data);
            }
            SetSpecies("blizzard_harrier", true, true, 1.2f); SetSpecies("moss_moth", true, true, 1f); SetSpecies("sonic_bat", true, true, 1.2f);
            SetSpecies("white_raptor", false, false, 0f); // birds fly now: the old walking raptor stays only as a legacy asset
            SetSpecies("frost_wolf", false, true, 1.4f); SetSpecies("crag_ram", false, true, 0.8f);
            SetSpecies("floral_apex", false, true, 0.7f); SetSpecies("mineral_golem", false, true, 0.6f);
            AssetDatabase.SaveAssets();
        }
        private static void SetSpecies(string id, bool flying, bool roams, float weight)
        {
            WildlifeDefinitionSO data = AssetDatabase.LoadAssetAtPath<WildlifeDefinitionSO>(WildlifePath + id + ".asset"); if (data == null) return;
            SerializedObject s = new SerializedObject(data);
            s.FindProperty("flying").boolValue = flying; s.FindProperty("roams").boolValue = roams; s.FindProperty("roamWeight").floatValue = weight;
            s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(data);
        }
    }
}
