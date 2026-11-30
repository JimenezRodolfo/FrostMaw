using System;
using System.Collections;
using System.IO;
using Abyss.Core;
using Abyss.EditorTools;
using Abyss.EditorTools.World;
using Abyss.Player;
using Abyss.Systems;
using Abyss.UI;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Media;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Abyss.Tests
{
    /// <summary>Production tools run on demand through the test runner: they need the real game loop. One records the scenic
    /// title-screen videos from the live world, the other captures the finished interface for review.</summary>
    [Explicit("Production tool, run by name")]
    public sealed class Batch7InterfaceTools
    {
        private const int VideoWidth = 1920, VideoHeight = 1080, Fps = 30;
        private const float ClipSeconds = 16f;
        private const string CaptureFolder = "Tools/Validation/Batch7UI";

        private struct Shot { public string Id; public Vector3 From, To, LookFrom, LookTo; }

        private Scene scene;
        private AbyssLayerManager world;
        private ThirdPersonClimbController movement;
        private Camera view;

        private IEnumerator Open()
        {
            Time.captureDeltaTime = 1f / Fps;
            yield return SceneManager.LoadSceneAsync(BatchSceneBuilder.Batch7ScenePath, LoadSceneMode.Additive);
            scene = SceneManager.GetSceneByPath(BatchSceneBuilder.Batch7ScenePath);
            SceneManager.SetActiveScene(scene);
            movement = Object.FindAnyObjectByType<ThirdPersonClimbController>(); world = Object.FindAnyObjectByType<AbyssLayerManager>();
            view = movement.transform.parent.GetComponentInChildren<Camera>(true);
            Object.FindAnyObjectByType<GameStateManager>().BeginPlaying();
            Object.FindAnyObjectByType<ExpeditionController>().SetSavePath(Path.GetFullPath(Path.Combine(Application.dataPath, "../ExpeditionTestSaves/" + Guid.NewGuid().ToString("N") + "/save.json")));
            yield return Ready();
        }

        private IEnumerator Ready()
        { float end = Time.realtimeSinceStartup + 60f; while (!world.IsReady && Time.realtimeSinceStartup < end) yield return null; Assert.That(world.IsReady, Is.True); }

        private void MoveExplorer(Vector3 position)
        {
            CharacterController c = movement.GetComponent<CharacterController>(); c.enabled = false; movement.transform.position = position;
            GameBootstrap.Instance.Events.RaisePlayerTeleported(position); world.Refresh();
        }

        private static Shot[] Shots()
        {
            BatchSceneBuilder.RegisterWorldFlats(); AbyssWorldGenerator.Prepare();
            Vector3 hub = Vector3.forward * AbyssCrater.HubOffsetZ;
            float great = (AbyssCrater.Passages[1].ExitDeg + 180f) * Mathf.Deg2Rad;
            Vector3 pyramid = AbyssCrater.TerracePoint(14, great, 0.58f), desert = AbyssCrater.TerracePoint(14, great, 0.3f);
            Vector3 flowers = AbyssCrater.DropLanding, garden = flowers + (Vector3.zero - new Vector3(flowers.x, 0f, flowers.z)).normalized * 70f;
            CaveTunnel cave = CaveNetwork.Tunnels[0]; // walking out of a tunnel into a crystal chamber
            Vector3 gorgeA = AbyssCrater.TerracePoint(4, 2.2f, 0.6f), jungleA = AbyssCrater.TerracePoint(10, -2.4f, 0.5f);
            Vector3 titan = AbyssCrater.TerracePoint(3, 150f * Mathf.Deg2Rad, 0.5f);
            Vector3 altarEye = BatchSceneBuilder.AltarCentre - (BatchSceneBuilder.PitCentre - new Vector3(BatchSceneBuilder.AltarCentre.x, 0f, BatchSceneBuilder.AltarCentre.z)).normalized * 34f + Vector3.up * 14f;
            Vector3 hall = cave.Path[Mathf.Max(0, cave.Path.Count - 10)] + Vector3.up * 3f;
            // stationary cinematic shots: the camera holds still, the world moves (wind, weather, light, petals)
            return new[]
            {
                Still("menu_frostpine", hub + new Vector3(78f, 34f, -22f), hub + new Vector3(0f, 6f, 62f)),
                Still("menu_gorge", titan - AbyssCrater.Direction(150f * Mathf.Deg2Rad) * 34f + Vector3.up * 16f, titan), // the titan's cliff over the gorge
                Still("menu_jungle", jungleA + new Vector3(0f, 11f, 0f), AbyssCrater.TerracePoint(12, -2.2f, 0.4f) + Vector3.up * 8f),
                Still("menu_desert", desert + Vector3.up * 22f, pyramid + Vector3.up * 18f), // ruins and the great pyramid across the dunes
                Still("menu_caverns", hall, cave.Room.Centre + Vector3.up * 4f),
                Still("menu_garden", flowers + new Vector3(32f, 18f, 26f), flowers + Vector3.up * 3f), // the bed of flowers under the hole, groves all round
                Still("menu_heart", altarEye, BatchSceneBuilder.AltarCentre + Vector3.up * 2f), // the altar over the final pit, veins beating
            };
        }

        private static Shot Still(string id, Vector3 eye, Vector3 look) => new Shot { Id = id, From = eye, To = eye, LookFrom = look, LookTo = look };

        /// <summary>Records one scenic clip per layer from the live world (weather, lighting and streaming included).</summary>
        [UnityTest, Timeout(1800000)]
        public IEnumerator RecordMenuVideos()
        {
            yield return Open();
            Shot[] shots = Shots();
            movement.enabled = false;
            foreach (Renderer r in movement.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            foreach (Canvas c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None)) c.enabled = false;
            CinemachineBrain brain = view.GetComponent<CinemachineBrain>(); if (brain != null) brain.enabled = false;
            foreach (CameraRig rig in Object.FindObjectsByType<CameraRig>(FindObjectsInactive.Include, FindObjectsSortMode.None)) rig.enabled = false;
            RenderTexture target = new RenderTexture(VideoWidth, VideoHeight, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 2 };
            Texture2D read = new Texture2D(VideoWidth, VideoHeight, TextureFormat.RGBA32, false);
            view.targetTexture = target; view.enabled = false;
            Directory.CreateDirectory(BatchSceneBuilder.MenuVideoFolder);
            int frames = Mathf.RoundToInt(ClipSeconds * Fps);
            foreach (Shot shot in shots)
            {
                string path = BatchSceneBuilder.MenuVideoFolder + shot.Id + ".mp4";
                MoveExplorer(shot.From);
                yield return null; yield return Ready();
                view.transform.SetPositionAndRotation(shot.From, Quaternion.LookRotation(shot.LookFrom - shot.From));
                for (int i = 0; i < 150; i++) yield return null; // fog, weather and proximity detail settle before the first frame
                VideoTrackAttributes attributes = new VideoTrackAttributes { frameRate = new MediaRational(Fps), width = VideoWidth, height = VideoHeight, includeAlpha = false, bitRateMode = UnityEditor.VideoBitrateMode.High };
                using (MediaEncoder encoder = new MediaEncoder(path, attributes))
                    for (int f = 0; f < frames; f++)
                    {
                        float t = f / (frames - 1f), eased = t * t * (3f - 2f * t) * 0.35f + t * 0.65f;
                        Vector3 eye = Vector3.Lerp(shot.From, shot.To, eased);
                        view.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(Vector3.Lerp(shot.LookFrom, shot.LookTo, eased) - eye));
                        if (f % 15 == 0) { movement.transform.position = eye; world.Refresh(); }
                        yield return null; // batch mode has no end-of-frame: update the world, then render this frame by hand
                        view.Render();
                        RenderTexture.active = target; read.ReadPixels(new Rect(0, 0, VideoWidth, VideoHeight), 0, 0, false); read.Apply(false); RenderTexture.active = null;
                        encoder.AddFrame(read);
                    }
                Debug.Log("MenuVideo recorded " + path + " " + new FileInfo(path).Length / 1024 / 1024 + " MB");
            }
            view.enabled = true; view.targetTexture = null; target.Release(); Object.Destroy(target); Object.Destroy(read);
            Time.captureDeltaTime = 0f;
            yield return SceneManager.UnloadSceneAsync(scene);
            AssetDatabase.Refresh();
        }

        /// <summary>Renders the title menu, the HUD and the inventory, UI included, to PNG files for review.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator CaptureInterface()
        {
            MenuVideoBackdrop.AllowInBatchMode = true;
            yield return Open();
            Directory.CreateDirectory(CaptureFolder);
            Shader.SetGlobalFloat("_AbyssGlassFlipY", 1f); // these captures draw the UI into a render texture
            RenderTexture target = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 2 };
            Texture2D read = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (Canvas c in canvases) if (c.renderMode == RenderMode.ScreenSpaceOverlay) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = view; c.planeDistance = 1f + (1000 - c.sortingOrder) * 0.0005f; }
            view.nearClipPlane = 0.3f;
            view.targetTexture = target; view.enabled = false;
            GameStateManager flow = Object.FindAnyObjectByType<GameStateManager>();
            UIManager manager = Object.FindAnyObjectByType<UIManager>();
            IEnumerator Grab(string file)
            {
                yield return null;
                view.Render();
                RenderTexture.active = target; read.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0, false); read.Apply(false); RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(CaptureFolder, file + ".png"), read.EncodeToPNG());
            }
            IEnumerator BlurWorld() // the glass shows the world without the UI on it, as it does on the real overlay
            {
                UIGlass.LiveBlur = true;
                foreach (Canvas c in canvases) c.enabled = false;
                for (int i = 0; i < 3; i++) yield return null;
                view.Render();
                UIGlass.LiveBlur = false;
                foreach (Canvas c in canvases) c.enabled = true;
                for (int i = 0; i < 3; i++) yield return null;
            }
            Renderer[] body = movement.GetComponentsInChildren<Renderer>(true);
            bool[] shown = new bool[body.Length];
            for (int i = 0; i < body.Length; i++) shown[i] = body[i].enabled;
            flow.ShowMenu();
            yield return null;
            foreach (Renderer r in body) r.enabled = false;
            CinemachineBrain titleBrain = view.GetComponent<CinemachineBrain>(); CameraRig[] titleRigs = Object.FindObjectsByType<CameraRig>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (titleBrain != null) titleBrain.enabled = false;
            foreach (CameraRig rig in titleRigs) rig.enabled = false;
            view.transform.SetPositionAndRotation(movement.transform.position + Vector3.up * 400f, Quaternion.LookRotation(Vector3.up)); // in this capture the UI is a plane in front of the camera: nothing of the world may stand in it
            float end = Time.realtimeSinceStartup + 20f;
            MenuVideoBackdrop video = Object.FindAnyObjectByType<MenuVideoBackdrop>(FindObjectsInactive.Include);
            VideoProbe probe = new VideoProbe(video);
            while (!probe.Decoding && Time.realtimeSinceStartup < end) yield return null;
            for (int i = 0; i < 90; i++) yield return null;
            Debug.Log("InterfaceCapture video decoding: " + probe.Decoding);
            yield return Grab("menu_title");
            flow.BeginPlaying();
            for (int i = 0; i < body.Length; i++) body[i].enabled = shown[i];
            if (titleBrain != null) titleBrain.enabled = true;
            foreach (CameraRig rig in titleRigs) rig.enabled = true;
            movement.enabled = true;
            yield return null; yield return Ready();
            GameBootstrap.Instance.Events.RaiseStatChanged("hunger", 0.82f);
            for (int i = 0; i < 40; i++) yield return null;
            Assert.That(GameBootstrap.Instance.Balance.TryGetCaveTeleport(2, true, out Vector3 sand, out _), Is.True);
            yield return BlurWorld();
            yield return Grab("hud_village");
            movement.GetComponent<CharacterController>().enabled = false; movement.transform.position = sand + Vector3.forward * 60f; movement.GetComponent<CharacterController>().enabled = true;
            GameBootstrap.Instance.Events.RaisePlayerTeleported(movement.transform.position); world.Refresh();
            yield return null; yield return Ready();
            for (int i = 0; i < 120; i++) yield return null;
            yield return BlurWorld();
            yield return Grab("hud_desert");
            InventoryUI inventory = Object.FindAnyObjectByType<InventoryUI>(FindObjectsInactive.Include);
            manager.Push(inventory);
            for (int i = 0; i < 40; i++) yield return null;
            yield return BlurWorld();
            yield return Grab("inventory");
            manager.Pop();
            flow.ShowMenu(); yield return null;
            UIGlass.LiveBlur = true; MenuVideoBackdrop.AllowInBatchMode = false; Shader.SetGlobalFloat("_AbyssGlassFlipY", 0f);
            view.enabled = true; view.targetTexture = null; target.Release(); Object.Destroy(target); Object.Destroy(read);
            Time.captureDeltaTime = 0f;
            yield return SceneManager.UnloadSceneAsync(scene);
        }

        /// <summary>Screenshots the real overlay canvases: needs the editor window, not batch mode.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator CaptureOverlayInEditor()
        {
            Assert.That(Application.isBatchMode, Is.False, "the overlay is only drawn with a window");
            yield return Open();
            Time.captureDeltaTime = 0f;
            Directory.CreateDirectory(CaptureFolder);
            IEnumerator Shot(string file)
            {
                yield return new WaitForEndOfFrame();
                Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(CaptureFolder, file + ".png"), shot.EncodeToPNG());
                Debug.Log("OverlayCapture " + file + " " + shot.width + "x" + shot.height);
                Object.Destroy(shot);
            }
            IEnumerator Wait(float seconds) { float end = Time.realtimeSinceStartup + seconds; while (Time.realtimeSinceStartup < end) yield return null; }
            GameStateManager flow = Object.FindAnyObjectByType<GameStateManager>();
            UIManager manager = Object.FindAnyObjectByType<UIManager>();
            flow.ShowMenu();
            yield return Wait(7f);
            yield return Shot("overlay_title");
            flow.BeginPlaying();
            movement.enabled = true;
            yield return Wait(3f);
            yield return Shot("overlay_hud");
            manager.Push(Object.FindAnyObjectByType<InventoryUI>(FindObjectsInactive.Include));
            yield return Wait(1.2f);
            yield return Shot("overlay_inventory");
            manager.Pop();
            yield return SceneManager.UnloadSceneAsync(scene);
        }

        /// <summary>Decodes the middle frame of every scenic clip to PNG, to review what was recorded.</summary>
        [UnityTest, Timeout(180000)]
        public IEnumerator CaptureVideoFrames()
        {
            Directory.CreateDirectory(CaptureFolder);
            GameObject host = new GameObject("VideoProbe");
            UnityEngine.Video.VideoPlayer player = host.AddComponent<UnityEngine.Video.VideoPlayer>();
            RenderTexture target = new RenderTexture(VideoWidth, VideoHeight, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Texture2D read = new Texture2D(VideoWidth, VideoHeight, TextureFormat.RGB24, false);
            player.playOnAwake = false; player.audioOutputMode = UnityEngine.Video.VideoAudioOutputMode.None; player.renderMode = UnityEngine.Video.VideoRenderMode.RenderTexture; player.targetTexture = target; player.waitForFirstFrame = true;
            foreach (string id in BatchSceneBuilder.MenuVideoIds)
            {
                player.clip = AssetDatabase.LoadAssetAtPath<UnityEngine.Video.VideoClip>(BatchSceneBuilder.MenuVideoFolder + id + ".mp4");
                Assert.That(player.clip, Is.Not.Null, id);
                player.Prepare();
                float end = Time.realtimeSinceStartup + 20f;
                while (!player.isPrepared && Time.realtimeSinceStartup < end) yield return null;
                Assert.That(player.isPrepared, Is.True, id + " prepared");
                player.time = player.length * 0.5f; player.Play();
                long start = player.frame; end = Time.realtimeSinceStartup + 12f;
                while ((player.frame <= start || player.frame < 10) && Time.realtimeSinceStartup < end) yield return null;
                for (int i = 0; i < 6; i++) yield return null;
                Assert.That(player.frame, Is.GreaterThan(5), id + " decodes");
                RenderTexture.active = target; read.ReadPixels(new Rect(0, 0, VideoWidth, VideoHeight), 0, 0, false); read.Apply(false); RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(CaptureFolder, "clip_" + id + ".png"), read.EncodeToPNG());
                player.Stop();
            }
            Object.Destroy(host); target.Release(); Object.Destroy(target); Object.Destroy(read);
        }

        private sealed class VideoProbe
        {
            private readonly UnityEngine.Video.VideoPlayer[] players;
            public VideoProbe(MenuVideoBackdrop backdrop) { players = backdrop != null ? backdrop.GetComponents<UnityEngine.Video.VideoPlayer>() : Array.Empty<UnityEngine.Video.VideoPlayer>(); source = backdrop; }
            private readonly MenuVideoBackdrop source;
            public bool Decoding
            {
                get
                {
                    foreach (UnityEngine.Video.VideoPlayer p in source != null ? source.GetComponents<UnityEngine.Video.VideoPlayer>() : players) if (p.isPlaying && p.frame > 5) return true;
                    return false;
                }
            }
        }
    }
}
