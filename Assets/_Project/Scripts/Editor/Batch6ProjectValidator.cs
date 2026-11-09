using System.IO;
using Abyss.AI;
using Abyss.Core;
using Abyss.Player;
using Abyss.Systems;
using Abyss.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace Abyss.EditorTools
{
    /// <summary>Validates cumulative endgame wiring, tier-six assets and the separately streamed open shaft.</summary>
    public static class Batch6ProjectValidator
    {
        /// <summary>Checks the saved endgame scene without changing authored data.</summary>
        public static int ValidateAssets()
        {
            if (!File.Exists(BatchSceneBuilder.Batch6ScenePath)) return 0;
            Scene previous = SceneManager.GetActiveScene(), scene = SceneManager.GetSceneByPath(BatchSceneBuilder.Batch6ScenePath); bool opened = !scene.IsValid() || !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(BatchSceneBuilder.Batch6ScenePath, OpenSceneMode.Additive);
            int errors = 0, pulses = 0, emitters = 0, hunters = 0, bosses = 0, endings = 0, rings = 0, captions = 0;
            foreach (GameObject root in scene.GetRootGameObjects()) foreach (MonoBehaviour component in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                bool required = true;
                if (component is HeartbeatPulseManager) pulses++;
                else if (component is VibrationEmitter) emitters++;
                else if (component is FinalBossController) bosses++;
                else if (component is BlindVibrationAI) hunters++;
                else if (component is FinalDescentEndingTrigger) endings++;
                else if (component is HeartbeatHUD) rings++;
                else if (component is EndingCinematicHUD) captions++;
                else required = false;
                if (required)
                {
                    SerializedObject serialized = new SerializedObject(component); SerializedProperty field = serialized.GetIterator();
                    while (field.NextVisible(true)) if (field.propertyType == SerializedPropertyType.ObjectReference && field.objectReferenceValue == null) Error("Missing endgame reference: " + component.name + "." + field.propertyPath, ref errors);
                }
                if (component is AbyssLayerManager manager)
                {
                    SerializedProperty segments = new SerializedObject(manager).FindProperty("segments"); string path = segments.GetArrayElementAtIndex(segments.arraySize - 1).FindPropertyRelative("scenePath").stringValue;
                    if (path != BatchSceneBuilder.WorldSegmentsPath + "batch6_final_segment.unity" || !File.Exists(path)) Error("Endgame requires its own streamed shaft collision.", ref errors);
                }
                if (component is HeartbeatPulseManager pulse)
                { AudioSource sound = pulse.GetComponent<AudioSource>(); if (sound == null || sound.clip == null) Error("Heartbeat sound is missing.", ref errors); }
            }
            if (pulses != 1 || emitters != 1 || hunters != 2 || bosses != 1 || endings != 1 || rings != 1 || captions != 1) Error("Endgame requires one pulse/emitter/ring/ending/caption, two blind hunters and one Guardian.", ref errors);
            foreach (string slot in new[] { "head", "torso", "legs", "boots", "gloves" })
            {
                ArmorItemSO armor = AssetDatabase.LoadAssetAtPath<ArmorItemSO>(SOGenerators.ArmorPath + "silent_" + slot + ".asset");
                if (armor == null || armor.Tier != 6 || armor.Set == null || armor.IntactMesh == null || armor.WornMesh == null) Error("Incomplete Silent armor: " + slot, ref errors);
            }
            if (opened) { EditorSceneManager.CloseScene(scene, true); if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous); }
            return errors;
        }
        private static void Error(string message, ref int errors) { errors++; Debug.LogError(message); }
    }
}
