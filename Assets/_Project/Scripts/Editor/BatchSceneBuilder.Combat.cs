using Abyss.Core;
using Abyss.Player;
using Abyss.Systems;
using Abyss.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
namespace Abyss.EditorTools
{
    public static partial class BatchSceneBuilder
    {
        private static void GenerateCombatData()
        {
            if (!System.IO.File.Exists(UIBuilder.ActionsPath)) UIBuilder.RebuildReady();
            SOGenerators.GenerateCombatData();
            InputActionAsset actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(UIBuilder.ActionsPath);
            InputActionMap map = actions.FindActionMap("Gameplay", true);
            if (map.FindAction("Attack") == null) { InputAction a = map.AddAction("Attack", InputActionType.Button); a.AddBinding("<Mouse>/rightButton"); a.AddBinding("<Gamepad>/rightTrigger"); }
            if (map.FindAction("CycleWeapon") == null) { InputAction a = map.AddAction("CycleWeapon", InputActionType.Button); a.AddBinding("<Keyboard>/r"); a.AddBinding("<Gamepad>/dpad/right"); }
            // Dark Souls-style roll: Q on the ground (Q only means Release while hanging), LB on gamepad (B is crouch).
            if (map.FindAction("Dodge") == null) { InputAction a = map.AddAction("Dodge", InputActionType.Button); a.AddBinding("<Keyboard>/q"); a.AddBinding("<Gamepad>/leftShoulder"); }
            InputAction attack = map.FindAction("Attack"), cycle = map.FindAction("CycleWeapon");
            for (int i = 0; i < attack.bindings.Count; i++) if (attack.bindings[i].path == "<Mouse>/leftButton") attack.ChangeBinding(i).WithPath("<Mouse>/rightButton");
            for (int i = 0; i < cycle.bindings.Count; i++) if (cycle.bindings[i].path == "<Keyboard>/q") cycle.ChangeBinding(i).WithPath("<Keyboard>/r");
            System.IO.File.WriteAllText(UIBuilder.ActionsPath, actions.ToJson()); AssetDatabase.ImportAsset(UIBuilder.ActionsPath);
        }
        private static void BuildCombat(GameObject generated, Transform player, GameBalanceSO balance, UIThemeSO theme)
        {
            InventoryComponent inventory = player.GetComponent<InventoryComponent>();
            SerializedObject pack = new SerializedObject(inventory); SerializedProperty starter = pack.FindProperty("starterItems");
            foreach (string id in new[] { "spear", "bow" })
            { int i = starter.arraySize++; starter.GetArrayElementAtIndex(i).FindPropertyRelative("item").objectReferenceValue = LoadItem(id); starter.GetArrayElementAtIndex(i).FindPropertyRelative("amount").intValue = 1; }
            pack.ApplyModifiedPropertiesWithoutUndo();
            int points = 0; foreach (SkillNodeSO node in SOGenerators.LoadSkills()) points += node.Cost;
            player.GetComponent<EconomyComponent>().ConfigureStartingResonance(points);
            LineRenderer[] arrows = new LineRenderer[balance.ArrowPoolSize]; Transform pool = new GameObject("ArrowPool").transform; pool.SetParent(generated.transform, false);
            for (int i = 0; i < arrows.Length; i++)
            {
                GameObject arrow = new GameObject("Arrow_" + i); arrow.transform.SetParent(pool, false); LineRenderer line = arrow.AddComponent<LineRenderer>();
                line.sharedMaterial = EnsureMaterial("Arrow", theme.Trail); line.positionCount = 2; line.startWidth = line.endWidth = 0.035f; line.useWorldSpace = true; line.enabled = false; arrows[i] = line;
            }
            Camera view = player.parent.GetComponentInChildren<Camera>(true);
            player.gameObject.AddComponent<PlayerCombatController>().Configure(balance, player.GetComponent<StaminaComponent>(), player.GetComponent<PlayerStatsModifier>(), player.GetComponent<ThirdPersonClimbController>(), AssetDatabase.LoadAssetAtPath<InputActionAsset>(UIBuilder.ActionsPath), view.transform, arrows);
            GameObject dummy = new GameObject("PracticeDummy"); dummy.transform.SetParent(generated.transform, false); dummy.transform.position = new Vector3(-11f, 0f, balance.ShaftRadius + 3f);
            CombatTrainingDummy target = dummy.AddComponent<CombatTrainingDummy>();
            GameObject body = Primitive("DummyBody", PrimitiveType.Capsule, dummy.transform, Vector3.up, new Vector3(0.6f, 1f, 0.6f), EnsureMaterial("Dummy", theme.Warning), Constants.EnemyLayer);
            BuildTargetMarker(dummy.transform, target, "combat.dummy", 150f, view.transform, theme);
            body.AddComponent<CombatHitbox>().Configure(target, body.GetComponent<Collider>());
            BuildWeaponVisuals(player, balance, theme);
            BuildCombatHud(player.parent.gameObject, player, theme);
        }
    }
    public static partial class SOGenerators
    {
        /// <summary>Creates ranged and crystal weapon definitions and repair/crafting recipes without resetting authored assets.</summary>
        public static void GenerateCombatData()
        {
            GenerateSurvivalData(); ItemDataSO wood = AssetDatabase.LoadAssetAtPath<ItemDataSO>(ItemsPath + "wood.asset"), quartz = AssetDatabase.LoadAssetAtPath<ItemDataSO>(ItemsPath + "quartz.asset");
            WeaponItemSO bow = Item<WeaponItemSO>("bow", 1f, 60f); SetNew(bow, s => { s.FindProperty("ranged").boolValue = true; s.FindProperty("damage").floatValue = 12f; });
            WeaponItemSO sword = Item<WeaponItemSO>("crystal_sword", 1.3f, 110f); SetNew(sword, s => s.FindProperty("damage").floatValue = 28f);
            Recipe("bow", bow, 1, CraftingStation.Camp, new Ingredient { item = wood, amount = 4 }, new Ingredient { item = quartz, amount = 1 });
            Recipe("crystal_sword", sword, 1, CraftingStation.Camp, new Ingredient { item = quartz, amount = 6 }, new Ingredient { item = wood, amount = 2 });
            newlyCreated.Clear(); AssetDatabase.SaveAssets();
        }
    }
}
