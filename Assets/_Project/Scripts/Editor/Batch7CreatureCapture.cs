using System;
using System.Collections.Generic;
using System.IO;
using Abyss.AI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace Abyss.EditorTools
{
    /// <summary>Review renders of every generated creature in the Batch 6 scene: idle and attack poses, 3/4 view.</summary>
    public static class Batch7CreatureCapture
    {
        private const string OutFolder = "Tools/Validation/CreatureCapture";

        /// <summary>Editor menu entry.</summary>
        [MenuItem("Tools/Abyss/Capture Creature Review")]
        public static void CaptureFromMenu() => Capture(false);

        /// <summary>Batchmode entry (graphics required).</summary>
        public static void Run() => Capture(true);

        private static void Capture(bool exit)
        {
            try
            {
                if (!exit && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                Scene scene = EditorSceneManager.OpenScene(BatchSceneBuilder.Batch6ScenePath, OpenSceneMode.Single);
                Directory.CreateDirectory(OutFolder);
                GameObject camObject = new GameObject("CreatureCaptureCamera");
                Camera cam = camObject.AddComponent<Camera>();
                cam.fieldOfView = 30f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.55f, 0.62f, 0.72f);
                cam.nearClipPlane = 0.05f; cam.farClipPlane = 80f;
                RenderTexture rt = new RenderTexture(420, 420, 24); cam.targetTexture = rt;
                Texture2D read = new Texture2D(420, 420, TextureFormat.RGB24, false);
                HashSet<string> done = new HashSet<string>(); int count = 0;
                foreach (GameObject root in scene.GetRootGameObjects())
                    foreach (CreatureAnimator driver in root.GetComponentsInChildren<CreatureAnimator>(true))
                    {
                        Animator animator = new SerializedObject(driver).FindProperty("animator").objectReferenceValue as Animator;
                        if (animator == null || !done.Add(driver.name)) continue;
                        for (Transform t = animator.transform; t != null; t = t.parent) t.gameObject.SetActive(true);
                        Bounds bounds = new Bounds(animator.transform.position, Vector3.zero);
                        SkinnedMeshRenderer[] skins = animator.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                        foreach (SkinnedMeshRenderer s in skins) { s.forceMatrixRecalculationPerRender = true; bounds.Encapsulate(s.bounds); }
                        float size = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
                        foreach (string clipName in new[] { "Idle", "Attack" })
                        {
                            AnimationClip clip = Array.Find(animator.runtimeAnimatorController.animationClips, c => c.name == clipName);
                            if (clip == null) continue;
                            clip.SampleAnimation(animator.gameObject, clip.length * (clipName == "Attack" ? 0.5f : 0.1f));
                            Vector3 target = bounds.center;
                            Vector3 dir = Quaternion.AngleAxis(40f, Vector3.up) * driver.transform.forward;
                            camObject.transform.position = target + dir * size * 2.4f + Vector3.up * size * 0.35f; camObject.transform.LookAt(target);
                            cam.Render(); cam.Render();
                            RenderTexture.active = rt; read.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); read.Apply(); RenderTexture.active = null;
                            File.WriteAllBytes(Path.Combine(OutFolder, driver.name + "_" + clipName + ".png"), read.EncodeToPNG());
                            count++;
                        }
                    }
                UnityEngine.Object.DestroyImmediate(camObject);
                File.WriteAllText(Path.Combine(OutFolder, "capture.txt"), "PASS: " + count + " creature captures\n");
                if (exit) EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Directory.CreateDirectory(OutFolder);
                File.WriteAllText(Path.Combine(OutFolder, "capture.txt"), "FAIL: " + exception + "\n");
                if (exit) EditorApplication.Exit(1);
            }
        }
    }
}
