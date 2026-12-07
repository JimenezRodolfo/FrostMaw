using System;
using System.Collections;
using System.IO;
using System.Text;
using Abyss.Core;
using Abyss.EditorTools;
using Abyss.EditorTools.World;
using Abyss.Player;
using Abyss.Systems;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Abyss.Tests
{
    /// <summary>Plays the real terrain with the real controller: walks the main descent from the village and drops the
    /// explorer on steep slopes all over the abyss, measuring fall-animation flicker and stuck time.</summary>
    public sealed partial class Batch7TraversalTests
    {
        private static readonly int FallState = Animator.StringToHash("Fall"), SlideState = Animator.StringToHash("Slide");
        private Scene original, scene;
        private AbyssLayerManager world;
        private ThirdPersonClimbController movement;
        private CameraRig rig;
        private Animator animator;
        private Keyboard keyboard;
        private float capture;
        private DebugCheatState cheats;
        private bool hadGodMode;
        private InputSettings.UpdateMode oldUpdate;
        private InputSettings.BackgroundBehavior oldBackground;
        private InputSettings.EditorInputBehaviorInPlayMode oldEditor;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            capture = Time.captureDeltaTime; Time.captureDeltaTime = 1f / 60f; original = SceneManager.GetActiveScene();
            oldUpdate = InputSystem.settings.updateMode; oldBackground = InputSystem.settings.backgroundBehavior; oldEditor = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>(); InputSystem.EnableDevice(keyboard);
            yield return SceneManager.LoadSceneAsync(BatchSceneBuilder.Batch7ScenePath, LoadSceneMode.Additive);
            scene = SceneManager.GetSceneByPath(BatchSceneBuilder.Batch7ScenePath);
            Object.FindAnyObjectByType<GameStateManager>().BeginPlaying();
            movement = Object.FindAnyObjectByType<ThirdPersonClimbController>();
            world = Object.FindAnyObjectByType<AbyssLayerManager>();
            rig = Object.FindAnyObjectByType<CameraRig>();
            animator = movement.GetComponentInChildren<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            Object.FindAnyObjectByType<ExpeditionController>().SetSavePath(Path.GetFullPath(Path.Combine(Application.dataPath, "../ExpeditionTestSaves/" + Guid.NewGuid().ToString("N") + "/save.json")));
            if (!GameBootstrap.Instance.Services.TryGet(out cheats)) { cheats = new DebugCheatState(); GameBootstrap.Instance.Services.Register(cheats); }
            hadGodMode = cheats.GodMode; cheats.GodMode = true;
            yield return Ready();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Keys(); cheats.GodMode = hadGodMode;
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.updateMode = oldUpdate; InputSystem.settings.backgroundBehavior = oldBackground; InputSystem.settings.editorInputBehaviorInPlayMode = oldEditor;
            Time.captureDeltaTime = capture;
            if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
            if (scene.IsValid() && scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
            float end = Time.realtimeSinceStartup + 20f;
            while (HasSegments() && Time.realtimeSinceStartup < end) yield return null;
        }

        private static bool HasSegments()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                string path = SceneManager.GetSceneAt(i).path;
                if (path.StartsWith(BatchSceneBuilder.WorldSegmentsPath, StringComparison.Ordinal) || path.StartsWith(BatchSceneBuilder.WorldSegmentsV2Path, StringComparison.Ordinal)) return true;
            }
            return false;
        }

        private IEnumerator Ready()
        { float end = Time.realtimeSinceStartup + 20f; while (!world.IsSettled && Time.realtimeSinceStartup < end) yield return null; Assert.That(world.IsReady, Is.True); } // the whole preload window, as after a real descent

        private void Keys(params Key[] keys) { InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys)); InputSystem.Update(); }

        private void Teleport(Vector3 position)
        {
            CharacterController c = movement.GetComponent<CharacterController>(); c.enabled = false; movement.transform.position = position; c.enabled = true;
            GameBootstrap.Instance.Events.RaisePlayerTeleported(position); world.Refresh();
        }

        private static void Report(string name, string text)
        {
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../Tools/Validation/Batch7World"));
            Directory.CreateDirectory(folder); File.WriteAllText(Path.Combine(folder, name), text);
        }

        /// <summary>Saves what the gameplay camera sees right now.</summary>
        private static void CaptureView(string file)
        {
            Camera view = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();
            RenderTexture target = RenderTexture.GetTemporary(1280, 720, 24), previous = view.targetTexture;
            view.targetTexture = target; view.Render(); view.Render(); view.targetTexture = previous;
            RenderTexture active = RenderTexture.active; RenderTexture.active = target;
            Texture2D read = new Texture2D(1280, 720, TextureFormat.RGB24, false); read.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); read.Apply();
            RenderTexture.active = active; RenderTexture.ReleaseTemporary(target);
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../Tools/Validation/Batch7World"));
            File.WriteAllBytes(Path.Combine(folder, file), read.EncodeToPNG()); Object.Destroy(read);
        }

        private bool ShowingFall() => animator.GetCurrentAnimatorStateInfo(0).shortNameHash == FallState;

        /// <summary>Walking and sprinting down the apron below the village stays on foot: no fall animation, no fall loop.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator MainDescentFromTheVillageStaysOnFoot()
        {
            StringBuilder log = new StringBuilder("lane sprint | reached y | air entries | air s | fall-anim s | slide s | seconds | first air at\n");
            float[] lanes = { -5f, 0f, 3f, -40f, 40f }; // the gate; the training rock stands at x 5-9
            int failures = 0;
            foreach (bool sprint in new[] { false, true })
                foreach (float lane in lanes)
                {
                    Keys();
                    float z = Mathf.Abs(lane) < 7f ? AbyssCrater.VillageRim + 6f : AbyssCrater.VillageRim - 3f; // through the gate, or already past the fence
                    Teleport(new Vector3(lane, 1.2f, z)); yield return Ready();
                    float settle = Time.realtimeSinceStartup + 4f;
                    while (movement.Mode != TraversalMode.Grounded && Time.realtimeSinceStartup < settle) yield return null;
                    movement.GetComponent<StaminaComponent>().SetCurrent(100f); // every lane starts rested
                    rig.SetView(180f, 14f); movement.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                    yield return null;
                    if (sprint) Keys(Key.W, Key.LeftShift); else Keys(Key.W);
                    int airEntries = 0, moving = 0, stride = 0; float air = 0f, fall = 0f, slide = 0f, t = 0f; TraversalMode last = movement.Mode; Vector3 firstAir = Vector3.zero;
                    float limit = sprint ? 18f : 28f;
                    while (t < limit && movement.transform.position.y > -22f)
                    {
                        yield return null;
                        float dt = Time.deltaTime; t += dt;
                        if (movement.Mode == TraversalMode.Airborne) { air += dt; if (last != TraversalMode.Airborne) { if (airEntries == 0) firstAir = movement.transform.position; airEntries++; } }
                        if (movement.Mode == TraversalMode.Sliding) slide += dt;
                        if (ShowingFall()) fall += dt;
                        if (movement.Mode == TraversalMode.Grounded && t > 0.6f) { moving++; if (animator.GetFloat("Speed") > 2.5f) stride++; } // the run cycle must play on the slope
                        last = movement.Mode;
                    }
                    Keys(); yield return null;
                    float y = movement.transform.position.y;
                    bool ok = y <= -20f && fall < 0.6f && airEntries <= 2 && stride >= moving * 0.95f; // one short hop off a rock is fine; a repeating fall is not
                    if (!ok) failures++;
                    log.AppendLine((ok ? "ok   " : "FAIL ") + lane + (sprint ? " run" : " walk") + " | " + y.ToString("F1") + " | " + airEntries + " | " + air.ToString("F2") + " | " + fall.ToString("F2") + " | " + slide.ToString("F2") + " | " + t.ToString("F1") + " | " + (airEntries > 0 ? firstAir.ToString("F1") : "-") + " | run anim " + (100f * stride / Mathf.Max(1, moving)).ToString("F0") + "%");
                }
            Report("traversal_descent.txt", log.ToString());
            Assert.That(failures, Is.EqualTo(0), log.ToString());
        }

        /// <summary>Dropped on steep slopes across both layers the explorer slides off them: never pinned, no fall/land flicker.</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator SteepSlopesSlideFreelyAcrossTheAbyss()
        {
            BatchSceneBuilder.RegisterWorldFlats(); AbyssWorldGenerator.Prepare();
            System.Random random = new System.Random(4242);
            int mask = (1 << Constants.GroundLayer) | (1 << Constants.ClimbableLayer);
            StringBuilder log = new StringBuilder("spot | angle | y | slid | drop | pinned s | mode flips | fall entries | top speed | end\n");
            int spots = 0, pinnedSpots = 0, flickerSpots = 0, slidSpots = 0, treadmillSpots = 0, slidingFrames = 0, slideShownFrames = 0, slideClipFrames = 0;
            for (int attempt = 0; attempt < 6000 && spots < 30; attempt++)
            {
                int k = random.Next(0, AbyssCrater.TerraceY.Length);
                if (AbyssCrater.IsFirstUnderRoof(k)) continue;
                int segment = AbyssCrater.CliffSegment(k), rows = AbyssCrater.SegmentRows[segment];
                int row = AbyssWorldGenerator.SegmentStart(segment) + 1 + random.Next(0, Mathf.Max(1, rows - 2)), column = random.Next(0, AbyssCrater.Columns);
                Vector3 probe = AbyssWorldGenerator.Grid(row, column);
                Vector3 estimate = Vector3.Cross(AbyssWorldGenerator.Grid(row, column + 1) - AbyssWorldGenerator.Grid(row, column - 1), AbyssWorldGenerator.Grid(row + 1, column) - AbyssWorldGenerator.Grid(row - 1, column));
                float estimated = Vector3.Angle(estimate, Vector3.up);
                if (estimated < 46f || estimated > 70f) continue; // cheap filter before streaming the spot in
                movement.enabled = false; Keys();
                Teleport(probe + Vector3.up * 2f); yield return Ready(); yield return null; Physics.SyncTransforms();
                if (!Physics.Raycast(probe + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 8f, mask, QueryTriggerInteraction.Ignore)) continue;
                float angle = Vector3.Angle(hit.normal, Vector3.up);
                if (angle < 48f || angle > 68f) continue;
                spots++;
                Teleport(hit.point + hit.normal * 0.7f); yield return null;
                movement.enabled = true;
                float startY = movement.transform.position.y, t = 0f, pinned = 0f, worstPinned = 0f, top = 0f; bool slid = false, shot = false; int flips = 0, fallEntries = 0; bool wasFall = false;
                TraversalMode last = movement.Mode;
                while (t < 6f)
                {
                    yield return null;
                    float dt = Time.deltaTime; t += dt;
                    TraversalMode now = movement.Mode;
                    if (now != last) flips++;
                    last = now;
                    if (now == TraversalMode.Sliding)
                    {
                        if (!shot && spots % 6 == 2 && top > 8f) { shot = true; CaptureView("slide_view_" + spots + ".png"); }
                        slidingFrames++;
                        AnimatorStateInfo shown = animator.IsInTransition(0) ? animator.GetNextAnimatorStateInfo(0) : animator.GetCurrentAnimatorStateInfo(0);
                        if (shown.shortNameHash == SlideState) slideShownFrames++;
                        if (animator.GetCurrentAnimatorStateInfo(0).shortNameHash == SlideState) slideClipFrames++;
                        slid = true; float speed = movement.GetComponent<CharacterController>().velocity.magnitude; top = Mathf.Max(top, speed);
                        pinned = speed < 0.5f ? pinned + dt : 0f; worstPinned = Mathf.Max(worstPinned, pinned);
                    }
                    else pinned = 0f;
                    bool fall = ShowingFall();
                    if (fall && !wasFall) fallEntries++;
                    wasFall = fall;
                    if (slid && now == TraversalMode.Grounded && t > 1f) break; // ran out onto walkable ground
                }
                float drop = startY - movement.transform.position.y;
                bool stuck = worstPinned > 0.5f, flicker = flips > 7 || fallEntries > 2;
                if (slid) slidSpots++; if (stuck) pinnedSpots++; if (flicker) flickerSpots++;
                if (movement.Mode == TraversalMode.Sliding && drop < 3f) treadmillSpots++; // still "sliding" after 6 s without getting anywhere
                log.AppendLine(spots + " k" + k + " | " + angle.ToString("F0") + " | " + startY.ToString("F0") + " | " + slid + " | " + drop.ToString("F1") + " | " + worstPinned.ToString("F2") + " | " + flips + " | " + fallEntries + " | " + top.ToString("F1") + " | " + movement.Mode);
            }
            log.AppendLine("spots " + spots + ", slid " + slidSpots + ", pinned " + pinnedSpots + ", flicker " + flickerSpots + ", treadmill " + treadmillSpots + ", slide animation shown " + (100f * slideShownFrames / Mathf.Max(1, slidingFrames)).ToString("F1") + "% of sliding frames (fully blended " + (100f * slideClipFrames / Mathf.Max(1, slidingFrames)).ToString("F1") + "%)");
            Report("traversal_slopes.txt", log.ToString());
            Assert.That(spots, Is.GreaterThanOrEqualTo(12), log.ToString());
            Assert.That(slidSpots, Is.GreaterThanOrEqualTo(Mathf.CeilToInt(spots * 0.85f)), log.ToString());
            Assert.That(pinnedSpots, Is.EqualTo(0), log.ToString());
            Assert.That(treadmillSpots, Is.EqualTo(0), log.ToString());
            Assert.That(slideShownFrames, Is.GreaterThanOrEqualTo(Mathf.CeilToInt(slidingFrames * 0.97f)), log.ToString());
            Assert.That(flickerSpots, Is.LessThanOrEqualTo(spots / 10), log.ToString());
        }
    }
}
