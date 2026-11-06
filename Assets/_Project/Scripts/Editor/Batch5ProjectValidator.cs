using System.IO;
using Abyss.Systems;
using Abyss.AI;
using Abyss.Core;
using Abyss.Player;
using UnityEngine.InputSystem;
using Abyss.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace Abyss.EditorTools
{
    /// <summary>Checks generated Batch 5 progression and presentation references in the saved cumulative scene.</summary>
    public static class Batch5ProjectValidator
    {
        /// <summary>Validates the saved checkpoint without modifying authored scene data.</summary>
        public static int ValidateAssets()
        {
            if (!File.Exists(BatchSceneBuilder.Batch5ScenePath)) return 0;
            Scene previous = SceneManager.GetActiveScene(); Scene scene = SceneManager.GetSceneByPath(BatchSceneBuilder.Batch5ScenePath);
            bool opened = !scene.IsValid() || !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(BatchSceneBuilder.Batch5ScenePath, OpenSceneMode.Additive);
            int errors = 0, managers = 0, screens = 0, feedback = 0, tiles = 0, combat = 0, wildlife = 0, spawners = 0, apex = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (MonoBehaviour component in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (component is SkillTreeManager skills) { managers++; if (!skills.ValidDefinitions()) { errors++; Debug.LogError("Invalid Batch 5 skill definitions.", skills); } }
                    else if (component is SkillTreeUI) screens++;
                    else if (component is DamageFeedbackUI) feedback++;
                    else if (component is SkillNodeView) tiles++;
                    if (component is PlayerCombatController) combat++;
                    if (component is WildlifeFSM creature) { wildlife++; if (creature is ApexPredatorAI) apex++; }
                    if (component is WildlifeSpawner) spawners++;
                    bool encounterComponent = component is PlayerCombatController || component is WildlifeFSM || component is WildlifeSpawner || component is WeaponVisuals || component is CombatHUD || component is CombatHitbox || component is CombatTargetMarker;
                    if (!encounterComponent && !(component is SkillTreeManager) && !(component is SkillTreeUI) && !(component is DamageFeedbackUI) && !(component is SkillNodeView) && !(component is SkillShrineInteraction)) continue;
                    SerializedObject serialized = new SerializedObject(component); SerializedProperty p = serialized.GetIterator();
                    while (p.NextVisible(true))
                    {
                        if (p.propertyType == SerializedPropertyType.ObjectReference && p.objectReferenceValue == null)
                        { errors++; Debug.LogError("Missing Batch 5 reference: " + component.name + "." + p.propertyPath, component); }
                    }
                }
            }
            if (managers != 1 || screens != 1 || feedback != 1 || tiles != SkillTreeManager.NodeCount) { errors++; Debug.LogError("Batch 5 requires one skill owner, one graph, fifteen tiles and one damage overlay."); }
            if (combat != 1 || wildlife != 10 || spawners != 5 || apex != 2) { errors++; Debug.LogError("Batch 5 requires one combat owner, five spawners, ten creatures including two floral apex predators."); }
            InputActionAsset actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(UIBuilder.ActionsPath);
            if (actions == null || actions.FindAction("Gameplay/Attack") == null || actions.FindAction("Gameplay/CycleWeapon") == null) { errors++; Debug.LogError("Missing Batch 5 combat actions."); }
            foreach (string prefix in new[] { "crystal", "hunter" }) foreach (string slot in new[] { "head", "torso", "legs", "boots", "gloves" })
            {
                ArmorItemSO armor = AssetDatabase.LoadAssetAtPath<ArmorItemSO>(SOGenerators.ArmorPath + prefix + "_" + slot + ".asset");
                if (armor == null || armor.IntactMesh == null || armor.WornMesh == null || armor.Set == null) { errors++; Debug.LogError("Missing Batch 5 armor definition or variants: " + prefix + "_" + slot); }
            }
            if (opened) { EditorSceneManager.CloseScene(scene, true); if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous); }
            return errors;
        }
    }
}
