using System;
using System.IO;
using Abyss.Core;
using Abyss.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace Abyss.EditorTools
{
    /// <summary>Ground-truth review renders from the real Unity scene: samples animator clips on the skinned explorer
    /// with held items placed on their sockets and writes PNGs to Tools/Validation/HeldCapture.</summary>
    public static class Batch7HeldItemCapture
    {
        private const string OutFolder = "Tools/Validation/HeldCapture";

        private struct Shot
        {
            public string label, clip, weapon, tool; public float time, yaw; public bool weaponInHand, toolInHand;
            public Shot(string label, string clip, float time, string weapon, bool weaponInHand, string tool, bool toolInHand, float yaw)
            { this.label = label; this.clip = clip; this.time = time; this.weapon = weapon; this.weaponInHand = weaponInHand; this.tool = tool; this.toolInHand = toolInHand; this.yaw = yaw; }
        }

        private static readonly Shot[] Shots =
        {
            new Shot("01_idle_sheathed_back", "Idle", 0f, "spear", false, "pickaxe", false, 180f),
            new Shot("02_idle_sheathed_side", "Idle", 0f, "spear", false, "pickaxe", false, 110f),
            new Shot("03_spear_jab", "SpearAttack1", 0.5f, "spear", true, "pickaxe", false, 60f),
            new Shot("04_sword_attack2", "Attack2", 0.5f, "crystal_sword", true, "pickaxe", false, 40f),
            new Shot("05_knife_mining_swing", "PickaxeSwing", 0.55f, "spear", false, "knife", true, 60f),
            new Shot("06_pickaxe_swing_windup", "PickaxeSwing", 0.35f, "spear", false, "pickaxe", true, 70f),
            new Shot("07_pickaxe_swing_strike", "PickaxeSwing", 0.6f, "spear", false, "pickaxe", true, 70f),
            new Shot("08_crossbow_aim_side", "CrossbowAim", 0f, "bow", true, "pickaxe", false, 90f),
            new Shot("09_crossbow_aim_front", "CrossbowAim", 0f, "bow", true, "pickaxe", false, 30f),
            new Shot("14_crossbow_fire_kick", "CrossbowFire", 0.25f, "bow", true, "pickaxe", false, 90f),
            new Shot("15_crossbow_reload_pull", "CrossbowReload", 0.38f, "bow", true, "pickaxe", false, 50f),
            new Shot("16_crossbow_reload_seat", "CrossbowReload", 0.68f, "bow", true, "pickaxe", false, 50f),
            new Shot("17_roll_tuck", "DodgeRoll", 0.2f, "spear", false, "pickaxe", false, 90f),
            new Shot("18_roll_inverted", "DodgeRoll", 0.4f, "spear", false, "pickaxe", false, 90f),
            new Shot("19_roll_rise", "DodgeRoll", 0.75f, "spear", false, "pickaxe", false, 90f),
            new Shot("20_climb_dash_up", "ClimbDashUp", 0.5f, "spear", false, "pickaxe", false, 200f),
            new Shot("21_climb_dash_right", "ClimbDashRight", 0.5f, "spear", false, "pickaxe", false, 180f),
            new Shot("22_catch_breath_side", "CatchBreath", 0.25f, "spear", false, "pickaxe", false, 90f),
            new Shot("23_catch_breath_front", "CatchBreath", 0.25f, "spear", false, "pickaxe", false, 20f),
            new Shot("24_fall_front", "Fall", 0.3f, "spear", false, "pickaxe", false, 15f),
            new Shot("25_fall_side", "Fall", 0.6f, "spear", false, "pickaxe", false, 90f),
            new Shot("26_hard_landing", "KnockDown", 0.3f, "spear", false, "pickaxe", false, 60f),
            new Shot("27_stamina_out_peel", "ClimbStaminaOut", 0.6f, "spear", false, "pickaxe", false, 140f),
            new Shot("10_walk_sheathed", "Walk", 0.25f, "bow", false, "pickaxe", false, 140f),
            new Shot("11_spear_guard", "SpearAttack1", 0f, "spear", true, "pickaxe", false, 35f),
            new Shot("12_spear_lunge_side", "SpearAttack3", 0.55f, "spear", true, "pickaxe", false, 90f),
            new Shot("13_spear_lunge_front", "SpearAttack3", 0.55f, "spear", true, "pickaxe", false, 15f),
        };

        /// <summary>Editor menu entry: renders the review PNGs without closing the editor.</summary>
        [MenuItem("Tools/Abyss/Capture Held Item Review")]
        public static void CaptureFromMenu() => Capture(false);

        /// <summary>Batchmode entry (graphics required: do not pass -nographics).</summary>
        public static void Run() => Capture(true);

        private static void Capture(bool exit)
        {
            try
            {
                if (!exit && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                Scene scene = EditorSceneManager.OpenScene(BatchSceneBuilder.Batch6ScenePath, OpenSceneMode.Single);
                ThirdPersonClimbController controller = null;
                foreach (GameObject root in scene.GetRootGameObjects()) { controller = root.GetComponentInChildren<ThirdPersonClimbController>(true); if (controller != null) break; }
                if (controller == null) throw new InvalidOperationException("Player not found.");
                Transform player = controller.transform, body = player.Find("ExplorerSkinned");
                Animator animator = body.GetComponent<Animator>();
                Transform hand = Find(body, "RightHandSocket"), weaponBack = Find(body, "BackSocketWeapon"), toolBack = Find(body, "BackSocketTool");
                Transform weapons = Find(body, "WeaponHolder"), tools = Find(body, "ToolHolder");
                Directory.CreateDirectory(OutFolder);
                GameObject camObject = new GameObject("CaptureCamera");
                Camera cam = camObject.AddComponent<Camera>();
                cam.orthographic = true; cam.orthographicSize = 1.15f; cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.55f, 0.62f, 0.72f); cam.cullingMask = 1 << Constants.PlayerLayer; cam.nearClipPlane = 0.05f; cam.farClipPlane = 20f;
                RenderTexture rt = new RenderTexture(480, 560, 24); cam.targetTexture = rt;
                Texture2D read = new Texture2D(480, 560, TextureFormat.RGB24, false);
                SkinnedMeshRenderer[] skins = body.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                Transform handBone = Find(body, "RightHand"), spineBone = Find(body, "Spine");
                System.Text.StringBuilder log = new System.Text.StringBuilder();
                log.Append("bind: handSocket-hand ").Append((hand.position - handBone.position).magnitude.ToString("F3"))
                   .Append(" local ").Append(hand.localPosition.ToString("F3")).Append(" lossy ").Append(hand.lossyScale.ToString("F3"))
                   .Append(" | socketAxes(player space) X").Append((Quaternion.Inverse(player.rotation) * hand.right).ToString("F2")).Append(" Y").Append((Quaternion.Inverse(player.rotation) * hand.up).ToString("F2")).Append(" Z").Append((Quaternion.Inverse(player.rotation) * hand.forward).ToString("F2"))
                   .Append(" pos").Append(player.InverseTransformPoint(hand.position).ToString("F3"))
                   .Append(" | toolBack X").Append((Quaternion.Inverse(player.rotation) * toolBack.right).ToString("F2")).Append(" Z").Append((Quaternion.Inverse(player.rotation) * toolBack.forward).ToString("F2"))
                   .Append(" | weaponBack-spine ").Append((weaponBack.position - spineBone.position).magnitude.ToString("F3")).Append('\n');
                foreach (Shot shot in Shots)
                {
                    AnimationClip clip = FindClip(animator, shot.clip);
                    clip.SampleAnimation(body.gameObject, clip.length * shot.time);
                    Show(weapons, shot.weapon); Show(tools, shot.tool);
                    Place(weapons, shot.weaponInHand ? hand : weaponBack); Place(tools, shot.toolInHand ? hand : toolBack);
                    Vector3 centre = player.position + Vector3.up * 1.0f;
                    Vector3 dir = Quaternion.AngleAxis(shot.yaw, Vector3.up) * player.forward;
                    camObject.transform.position = centre + dir * 4f; camObject.transform.LookAt(centre);
                    log.Append(shot.label).Append(": hand ").Append(handBone.position.ToString("F3")).Append(" socket ").Append(hand.position.ToString("F3"))
                       .Append(" dist ").Append((hand.position - handBone.position).magnitude.ToString("F3")).Append(" itemCentreInSocket ").Append(ItemCentre(shot.weaponInHand ? weapons : shot.toolInHand ? tools : null, hand)).Append('\n');
                    foreach (SkinnedMeshRenderer skin in skins) skin.forceMatrixRecalculationPerRender = true;
                    cam.Render(); cam.Render(); // first render refreshes skinning for the freshly sampled pose
                    RenderTexture.active = rt; read.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); read.Apply(); RenderTexture.active = null;
                    File.WriteAllBytes(Path.Combine(OutFolder, shot.label + ".png"), read.EncodeToPNG());
                }
                UnityEngine.Object.DestroyImmediate(camObject);
                File.WriteAllText(Path.Combine(OutFolder, "capture.txt"), "PASS: " + Shots.Length + " captures from " + BatchSceneBuilder.Batch6ScenePath + "\n" + log);
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Directory.CreateDirectory(OutFolder);
                File.WriteAllText(Path.Combine(OutFolder, "capture.txt"), "FAIL: " + exception + "\n");
                EditorApplication.Exit(1);
            }
        }

        private static AnimationClip FindClip(Animator animator, string name)
        {
            foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips) if (clip.name == name) return clip;
            throw new InvalidOperationException("Clip not found: " + name);
        }

        private static void Show(Transform holder, string id)
        {
            foreach (Transform child in holder) child.gameObject.SetActive(id != null && child.name == "item_" + id + "_intact");
        }

        private static void Place(Transform holder, Transform socket)
        {
            holder.SetParent(socket, false); holder.localPosition = Vector3.zero; holder.localRotation = Quaternion.identity;
        }

        private static string ItemCentre(Transform holder, Transform socket)
        {
            if (holder == null) return "-";
            foreach (Renderer r in holder.GetComponentsInChildren<Renderer>(false))
            {
                Mesh mesh = r is MeshRenderer ? r.GetComponent<MeshFilter>().sharedMesh : null;
                if (mesh == null) continue;
                Vector3 c = socket.InverseTransformPoint(r.transform.TransformPoint(mesh.bounds.center));
                Vector3 far = Vector3.zero; foreach (Vector3 v in mesh.vertices) { Vector3 p = socket.InverseTransformPoint(r.transform.TransformPoint(v)); if (p.sqrMagnitude > far.sqrMagnitude) far = p; }
                return r.name + " centre" + c.ToString("F2") + " tip" + far.ToString("F2");
            }
            return "none";
        }

        private static Transform Find(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            throw new InvalidOperationException("Missing " + name);
        }
    }
}
