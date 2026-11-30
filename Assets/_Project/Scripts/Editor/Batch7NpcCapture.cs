using System;
using System.IO;
using Abyss.Systems;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace Abyss.EditorTools
{
    /// <summary>Review renders of every Hub trader in the generated scene: front 3/4 view at two moments of its loop.</summary>
    public static class Batch7NpcCapture
    {
        private const string OutFolder = "Tools/Validation/NpcCapture";

        /// <summary>Editor menu entry.</summary>
        [MenuItem("Tools/Abyss/Capture Trader Review")]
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
                GameObject camObject = new GameObject("NpcCaptureCamera");
                Camera cam = camObject.AddComponent<Camera>();
                cam.fieldOfView = 30f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.55f, 0.62f, 0.72f);
                cam.nearClipPlane = 0.05f; cam.farClipPlane = 30f;
                RenderTexture rt = new RenderTexture(420, 520, 24); cam.targetTexture = rt;
                Texture2D read = new Texture2D(420, 520, TextureFormat.RGB24, false);
                int count = 0;
                foreach (GameObject root in scene.GetRootGameObjects())
                    foreach (NpcAmbience npc in root.GetComponentsInChildren<NpcAmbience>(true))
                    {
                        AnimationClip clip = npc.GetComponent<Animator>().runtimeAnimatorController.animationClips[0];
                        SkinnedMeshRenderer[] skins = npc.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                        Transform t = npc.transform; Vector3 target = t.position + Vector3.up * 1.05f;
                        for (int shot = 0; shot < 2; shot++)
                        {
                            clip.SampleAnimation(npc.gameObject, clip.length * (shot == 0 ? 0.15f : 0.55f));
                            foreach (SkinnedMeshRenderer s in skins) s.forceMatrixRecalculationPerRender = true;
                            Vector3 dir = Quaternion.AngleAxis(shot == 0 ? 25f : -35f, Vector3.up) * t.forward;
                            camObject.transform.position = target + dir * 4.2f + Vector3.up * 0.5f; camObject.transform.LookAt(target);
                            cam.Render(); cam.Render();
                            RenderTexture.active = rt; read.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); read.Apply(); RenderTexture.active = null;
                            File.WriteAllBytes(Path.Combine(OutFolder, t.parent.name + "_" + shot + ".png"), read.EncodeToPNG());
                            count++;
                        }
                    }
                UnityEngine.Object.DestroyImmediate(camObject);
                File.WriteAllText(Path.Combine(OutFolder, "capture.txt"), "PASS: " + count + " trader captures\n");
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
