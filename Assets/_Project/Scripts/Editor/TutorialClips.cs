using System;
using System.Collections.Generic;
using System.IO;
using Abyss.Core;
using Abyss.EditorTools.World;
using Abyss.Player;
using Abyss.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Abyss.EditorTools
{
    /// <summary>Action clips of the tutorial cards: the real skinned explorer (with its gear) is posed from its own animation
    /// clips on a small low-poly stage above the world and rendered frame by frame into Sprites/Tutorials. Rendered once;
    /// Tools/Abyss/Render Tutorial Clips renders them again.</summary>
    public static class TutorialClips
    {
        /// <summary>Output folder of the clip frames.</summary>
        public const string Folder = Constants.ProjectRoot + "/Sprites/Tutorials/";
        /// <summary>Frames per clip.</summary>
        public const int Frames = 8;
        private const int Width = 480, Height = 272;
        private const string PropMaterialPath = Constants.ProjectRoot + "/Materials/WorldV2/Prop_LowPoly.mat";
        private static readonly Vector3 Stage = new Vector3(0f, 2600f, 0f); // high above the crater: open sky, nothing else around
        private static readonly Color Sky = new Color(0.66f, 0.77f, 0.88f), Ambient = new Color(0.5f, 0.56f, 0.66f), Sun = new Color(1f, 0.95f, 0.88f);

        private enum Pose { Run, Idle, Climb, Hang, Fall, Swing, Spear }

        private struct Shot
        {
            public string Key, Tool, Weapon; public Pose Pose; public Vector3 Camera, Look; public string[] Props; public float Lift;
            public Shot(string key, Pose pose, string tool, string weapon, Vector3 camera, Vector3 look, float lift, params string[] props)
            { Key = key; Pose = pose; Tool = tool; Weapon = weapon; Camera = camera; Look = look; Lift = lift; Props = props; }
        }

        // camera and look are relative to the explorer's feet (the explorer faces +Z); props are placed by name below
        private static readonly Shot[] Shots =
        {
            new Shot("tutorial.move", Pose.Run, null, null, new Vector3(3.4f, 1.6f, -2.4f), new Vector3(0f, 1f, 0.6f), 0f, "snow", "pines"),
            new Shot("tutorial.climb", Pose.Climb, null, null, new Vector3(2.6f, 1.2f, -3.2f), new Vector3(0f, 1.9f, 0.4f), 0.7f, "snow", "cliff"),
            new Shot("tutorial.stamina", Pose.Hang, null, null, new Vector3(-2.4f, 1.6f, -3f), new Vector3(0f, 1.8f, 0.4f), 0.7f, "snow", "cliff"),
            new Shot("tutorial.piton", Pose.Hang, null, null, new Vector3(2.2f, 1.9f, -2.6f), new Vector3(0f, 1.9f, 0.4f), 0.7f, "snow", "cliff", "piton"),
            new Shot("tutorial.slide", Pose.Fall, null, null, new Vector3(3.6f, 1.3f, 0.2f), new Vector3(0f, 0.9f, 0f), 0.2f, "slope"),
            new Shot("tutorial.gather", Pose.Swing, "pickaxe", "spear", new Vector3(2.8f, 1.5f, -1.4f), new Vector3(0f, 0.9f, 0.8f), 0f, "snow", "ore"),
            new Shot("tutorial.relic", Pose.Swing, "pickaxe", "spear", new Vector3(-2.7f, 1.5f, -1.3f), new Vector3(0f, 0.9f, 0.9f), 0f, "snow", "relic"),
            new Shot("tutorial.chop", Pose.Swing, "axe", "spear", new Vector3(4.2f, 1.25f, -0.7f), new Vector3(0f, 1.1f, 0.9f), 0f, "snow", "tree", "pines"),
            new Shot("tutorial.combat", Pose.Spear, "pickaxe", "spear", new Vector3(3.2f, 1.6f, -1.6f), new Vector3(0f, 0.9f, 1.3f), 0f, "snow", "wolf", "pines"),
            new Shot("tutorial.camp", Pose.Idle, null, "spear", new Vector3(2.8f, 1.9f, 4.6f), new Vector3(0.3f, 0.8f, 0.4f), 0f, "snow", "camp"),
            new Shot("tutorial.cold", Pose.Idle, null, "spear", new Vector3(-0.6f, 1.6f, 3.2f), new Vector3(0f, 1.2f, 0f), 0f, "snow", "pines"),
            new Shot("tutorial.inventory", Pose.Idle, "pickaxe", "spear", new Vector3(1.6f, 1.7f, -2.6f), new Vector3(0f, 1.2f, 0f), 0f, "snow", "pines"),
            new Shot("tutorial.compass", Pose.Idle, null, "spear", new Vector3(0.9f, 1.9f, -3.4f), new Vector3(0f, 1.5f, 4f), 0f, "snow", "pines", "beacon_far"),
            new Shot("tutorial.travel", Pose.Idle, null, "spear", new Vector3(2.4f, 1.7f, -2.8f), new Vector3(0.6f, 1.5f, 1.2f), 0f, "snow", "waystone"),
            new Shot("tutorial.level", Pose.Idle, null, "spear", new Vector3(3.2f, 2.1f, -3.4f), new Vector3(0f, 1.6f, 2.6f), 0f, "snow", "shrine", "pines"),
        };

        private static readonly Dictionary<Pose, string[]> ClipNames = new Dictionary<Pose, string[]>
        {
            { Pose.Run, new[] { "Run", "Sprint", "Jog", "Walk" } },
            { Pose.Idle, new[] { "Idle", "CatchBreath" } },
            { Pose.Climb, new[] { "ClimbUp", "Climb", "ClimbDashUp", "ClimbIdleL" } },
            { Pose.Hang, new[] { "ClimbIdleL", "ClimbIdle", "ClimbRest", "ClimbStaminaOut" } },
            { Pose.Fall, new[] { "Slide", "Fall", "Jump" } },
            { Pose.Swing, new[] { "PickaxeSwing", "Mine" } },
            { Pose.Spear, new[] { "SpearAttack3", "SpearAttack1", "Attack1" } },
        };

        /// <summary>Tutorial keys that have a clip, in frame order.</summary>
        public static string[] Keys { get { string[] keys = new string[Shots.Length]; for (int i = 0; i < keys.Length; i++) keys[i] = Shots[i].Key; return keys; } }

        private static string FramePath(string key, int frame) => Folder + "tut_" + key.Substring(key.IndexOf('.') + 1) + "_" + frame + ".png";

        /// <summary>Renders the clips again from the open scene's explorer.</summary>
        [MenuItem("Tools/Abyss/Render Tutorial Clips")]
        public static void RenderFromMenu()
        {
            ThirdPersonClimbController player = Object.FindAnyObjectByType<ThirdPersonClimbController>(FindObjectsInactive.Include);
            if (player == null) { Debug.LogError("Abyss: open the Batch 9 scene first (no explorer in the open scene)."); return; }
            Render(player.transform);
            TutorialModal modal = Object.FindAnyObjectByType<TutorialModal>(FindObjectsInactive.Include);
            if (modal != null) { Assign(modal); EditorUtility.SetDirty(modal); }
        }

        /// <summary>Renders missing clips and stores every frame on the tutorial card.</summary>
        public static void Bind(TutorialModal modal, GameObject generated)
        {
            bool missing = false;
            foreach (Shot shot in Shots) for (int f = 0; f < Frames; f++) if (!File.Exists(FramePath(shot.Key, f))) missing = true;
            if (missing)
            {
                ThirdPersonClimbController player = generated.GetComponentInChildren<ThirdPersonClimbController>(true);
                Render(player.transform);
            }
            Assign(modal);
        }

        private static void Assign(TutorialModal modal)
        {
            List<string> keys = new List<string>(); List<int> starts = new List<int>(), lengths = new List<int>(); List<Sprite> frames = new List<Sprite>();
            foreach (Shot shot in Shots)
            {
                int start = frames.Count;
                for (int f = 0; f < Frames; f++) { Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(FramePath(shot.Key, f)); if (sprite != null) frames.Add(sprite); }
                if (frames.Count == start) continue;
                keys.Add(shot.Key); starts.Add(start); lengths.Add(frames.Count - start);
            }
            modal.ConfigureClips(keys.ToArray(), starts.ToArray(), lengths.ToArray(), frames.ToArray());
        }

        // ------------------------------------------------------------------------------------------- rendering
        private static void Render(Transform player)
        {
            Directory.CreateDirectory(Folder);
            Transform source = player.Find("ExplorerSkinned");
            if (source == null) { Debug.LogError("Abyss: ExplorerSkinned not found, tutorial clips skipped."); return; }
            GameObject stage = new GameObject("TutorialStage");
            GameObject cameraObject = new GameObject("TutorialCamera");
            RenderTexture target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            Studio lighting = null;
            Texture2D read = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            try
            {
                Camera camera = cameraObject.AddComponent<Camera>();
                camera.fieldOfView = 42f; camera.nearClipPlane = 0.05f; camera.farClipPlane = 600f; camera.targetTexture = target;
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Sky;
                UniversalAdditionalCameraData data = cameraObject.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = false; // the layer grading belongs to the depths, not to a lesson card
                lighting = Studio.Enter(stage.transform);
                GameObject body = Object.Instantiate(source.gameObject, stage.transform);
                body.name = "Explorer"; body.transform.localScale = source.lossyScale;
                Animator animator = body.GetComponent<Animator>();
                SkinnedMeshRenderer[] skins = body.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                foreach (SkinnedMeshRenderer skin in skins) skin.forceMatrixRecalculationPerRender = true;
                Transform hand = Find(body.transform, "RightHandSocket"), weaponBack = Find(body.transform, "BackSocketWeapon"), toolBack = Find(body.transform, "BackSocketTool");
                Transform weapons = Find(body.transform, "WeaponHolder"), tools = Find(body.transform, "ToolHolder");
                Material material = AssetDatabase.LoadAssetAtPath<Material>(PropMaterialPath);
                foreach (Shot shot in Shots)
                {
                    Transform set = new GameObject(shot.Key).transform; set.SetParent(stage.transform, false); set.position = Stage;
                    foreach (string prop in shot.Props) BuildProp(prop, set, material);
                    Quaternion lean = shot.Pose == Pose.Fall ? Quaternion.Euler(-18f, 0f, 0f) : Quaternion.identity; // sliding leans down the slope
                    body.transform.SetPositionAndRotation(Stage + Vector3.up * shot.Lift + lean * source.localPosition, lean * source.localRotation); // the explorer faces +Z like the player root
                    if (weapons != null) { Show(weapons, shot.Weapon); Attach(weapons, shot.Pose == Pose.Spear ? hand : weaponBack); }
                    if (tools != null) { Show(tools, shot.Tool); Attach(tools, shot.Pose == Pose.Swing ? hand : toolBack); }
                    AnimationClip clip = Clip(animator, shot.Pose);
                    cameraObject.transform.position = Stage + shot.Camera; cameraObject.transform.LookAt(Stage + shot.Look);
                    for (int f = 0; f < Frames; f++)
                    {
                        if (clip != null) clip.SampleAnimation(body, clip.length * f / Frames);
                        camera.Render(); camera.Render(); // the first render refreshes skinning for the sampled pose
                        RenderTexture.active = target; read.ReadPixels(new Rect(0, 0, Width, Height), 0, 0); read.Apply(); RenderTexture.active = null;
                        File.WriteAllBytes(FramePath(shot.Key, f), read.EncodeToPNG());
                    }
                    Object.DestroyImmediate(set.gameObject);
                    if (clip == null) Debug.LogWarning("Abyss: no clip for " + shot.Pose + " (" + shot.Key + ").");
                }
            }
            finally
            {
                lighting?.Exit();
                RenderTexture.active = null;
                Object.DestroyImmediate(stage); Object.DestroyImmediate(cameraObject); Object.DestroyImmediate(read);
                target.Release(); Object.DestroyImmediate(target);
            }
            AssetDatabase.Refresh();
            foreach (Shot shot in Shots) for (int f = 0; f < Frames; f++) AssetDatabase.ImportAsset(FramePath(shot.Key, f), ImportAssetOptions.ForceUpdate);
        }

        // the scene's own light follows the current layer (dark below, dusk at night): the clips get a fixed clear-day key light
        private sealed class Studio
        {
            private Light[] lights; private bool[] wasOn; private bool fog; private Color fogColor; private FogMode fogMode; private float fogStart, fogEnd;
            private UnityEngine.Rendering.SphericalHarmonicsL2 probe; private UnityEngine.Rendering.AmbientMode ambientMode;

            public static Studio Enter(Transform stage)
            {
                Studio s = new Studio();
                s.lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                s.wasOn = new bool[s.lights.Length];
                for (int i = 0; i < s.lights.Length; i++) { s.wasOn[i] = s.lights[i].enabled; if (s.lights[i].type == LightType.Directional) s.lights[i].enabled = false; }
                s.fog = RenderSettings.fog; s.fogColor = RenderSettings.fogColor; s.fogMode = RenderSettings.fogMode; s.fogStart = RenderSettings.fogStartDistance; s.fogEnd = RenderSettings.fogEndDistance;
                s.probe = RenderSettings.ambientProbe; s.ambientMode = RenderSettings.ambientMode;
                RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = Sky; RenderSettings.fogStartDistance = 18f; RenderSettings.fogEndDistance = 90f;
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Custom;
                UnityEngine.Rendering.SphericalHarmonicsL2 ambient = new UnityEngine.Rendering.SphericalHarmonicsL2(); ambient.AddAmbientLight(Ambient); RenderSettings.ambientProbe = ambient;
                Light key = new GameObject("TutorialKeyLight").AddComponent<Light>(); key.transform.SetParent(stage, false);
                key.type = LightType.Directional; key.color = Sun; key.intensity = 1.15f; key.shadows = LightShadows.Soft; key.transform.rotation = Quaternion.Euler(42f, -35f, 0f);
                return s;
            }

            public void Exit()
            {
                for (int i = 0; i < lights.Length; i++) if (lights[i] != null) lights[i].enabled = wasOn[i];
                RenderSettings.fog = fog; RenderSettings.fogColor = fogColor; RenderSettings.fogMode = fogMode; RenderSettings.fogStartDistance = fogStart; RenderSettings.fogEndDistance = fogEnd;
                RenderSettings.ambientMode = ambientMode; RenderSettings.ambientProbe = probe;
            }
        }

        private static AnimationClip Clip(Animator animator, Pose pose)
        {
            if (animator == null || animator.runtimeAnimatorController == null) return null;
            AnimationClip[] clips = animator.runtimeAnimatorController.animationClips;
            foreach (string name in ClipNames[pose])
                foreach (AnimationClip clip in clips) if (clip != null && clip.name == name) return clip;
            return null;
        }

        private static void Show(Transform holder, string id)
        {
            foreach (Transform child in holder) child.gameObject.SetActive(id != null && child.name == "item_" + id + "_intact");
        }

        private static void Attach(Transform holder, Transform socket)
        {
            if (socket == null) return;
            holder.SetParent(socket, false); holder.localPosition = Vector3.zero; holder.localRotation = Quaternion.identity;
        }

        private static Transform Find(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform child in root) { Transform found = Find(child, name); if (found != null) return found; }
            return null;
        }

        // ------------------------------------------------------------------------------------------- stage props
        private static void BuildProp(string prop, Transform set, Material material)
        {
            switch (prop)
            {
                case "snow": Prop(set, "stage_snow", material, Vector3.zero, 0f, 1f); break;
                case "slope": Prop(set, "stage_snow", material, Vector3.down * 0.4f, 0f, 1f).transform.rotation = Quaternion.Euler(-18f, 0f, 0f); break;
                case "cliff": Prop(set, "stage_cliff", material, new Vector3(0f, 0f, 0.95f), 0f, 1f); break;
                case "pines":
                    Prop(set, "pine_a", material, new Vector3(-5f, 0f, 7f), 20f, 1.1f); Prop(set, "pine_b", material, new Vector3(4.5f, 0f, 9f), 70f, 1f);
                    Prop(set, "pine_c", material, new Vector3(-9f, 0f, 14f), 140f, 1.2f); Prop(set, "pine_frost", material, new Vector3(8f, 0f, 16f), 200f, 1.3f);
                    break;
                case "tree": Prop(set, "pine_b", material, new Vector3(0.2f, 0f, 1.6f), 40f, 0.55f); break;
                case "ore": Prop(set, "ore_quartz", material, new Vector3(0.1f, 0f, 1.5f), 140f, 0.95f); break; // Meshy rock: taller, crystals turned to the camera
                case "relic": Prop(set, "relic_geode", material, new Vector3(0.1f, 0f, 1.35f), 200f, 1.2f); break;
                case "piton": Prop(set, "stage_piton", material, new Vector3(0.45f, 2.3f, 0.72f), 0f, 1.6f); break;
                case "waystone":
                    Prop(set, "waystone", material, new Vector3(1.3f, 0f, 1.8f), 15f, 1f); Prop(set, "waystone_beacon", material, new Vector3(1.3f, 0f, 1.8f), 15f, 1f);
                    break;
                case "beacon_far": Prop(set, "waystone_beacon", material, new Vector3(0.5f, -1.2f, 9f), 0f, 1.6f); break;
                case "wolf": Model(set, "Models/Creatures/frost_wolf", new Vector3(0.2f, 0f, 2.7f), 180f); break;
                case "shrine": Model(set, "Models/Village/bld_resonance_shrine", new Vector3(0f, 0f, 4.2f), 180f); break; // the village altar
                case "camp":
                    Model(set, "Models/Camps/camp_campfire", new Vector3(0.9f, 0f, 1.4f), 0f);
                    Model(set, "Models/Camps/camp_windbreak", new Vector3(-1.8f, 0f, -1.6f), 30f);
                    break;
            }
        }

        private static GameObject Prop(Transform set, string id, Material material, Vector3 local, float yaw, float scale)
        {
            GameObject go = new GameObject(id, typeof(MeshFilter), typeof(MeshRenderer));
            Mesh mesh = MeshyDeposits.Resolve(id, out float fit); // the same deposit model the world uses
            go.transform.SetParent(set, false); go.transform.localPosition = local; go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f); go.transform.localScale = Vector3.one * (scale * fit);
            go.GetComponent<MeshFilter>().sharedMesh = mesh; go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        // Meshy models keep their own base colour texture (a throwaway material: these renders are never saved in a scene)
        private static void Model(Transform set, string path, Vector3 local, float yaw)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(Constants.ProjectRoot + "/" + path + ".fbx");
            if (asset == null) return;
            GameObject wrapper = new GameObject(Path.GetFileName(path)); wrapper.transform.SetParent(set, false);
            wrapper.transform.localPosition = local; wrapper.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            GameObject model = Object.Instantiate(asset, wrapper.transform); model.transform.localPosition = Vector3.zero;
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(Constants.ProjectRoot + "/" + path + ".mat");
            Material material = existing;
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Constants.ProjectRoot + "/" + path + "_base_color.png");
                if (texture != null) material.SetTexture("_BaseMap", texture);
            }
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = material;
        }
    }
}
