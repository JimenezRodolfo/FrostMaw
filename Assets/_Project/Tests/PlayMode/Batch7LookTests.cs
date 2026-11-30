using System;
using System.Collections;
using System.IO;
using System.Text;
using Abyss.Core;
using Abyss.EditorTools;
using Abyss.EditorTools.World;
using Abyss.Player;
using Abyss.Systems;
using Abyss.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Abyss.Tests
{
    /// <summary>The look of every layer as the explorer sees it in play: the gameplay camera renders each layer in HDR and no
    /// pixel may be NaN, infinite or blown out (a single bad pixel spreads across the screen through bloom).</summary>
    public sealed class Batch7LookTests
    {
        private Scene original, scene;
        private AbyssLayerManager world;
        private ThirdPersonClimbController movement;
        private float capture;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            capture = Time.captureDeltaTime; Time.captureDeltaTime = 1f / 60f; original = SceneManager.GetActiveScene();
            yield return SceneManager.LoadSceneAsync(BatchSceneBuilder.Batch7ScenePath, LoadSceneMode.Additive);
            scene = SceneManager.GetSceneByPath(BatchSceneBuilder.Batch7ScenePath);
            Object.FindAnyObjectByType<GameStateManager>().BeginPlaying();
            movement = Object.FindAnyObjectByType<ThirdPersonClimbController>(); movement.enabled = false;
            world = Object.FindAnyObjectByType<AbyssLayerManager>();
            Object.FindAnyObjectByType<ExpeditionController>().SetSavePath(Path.GetFullPath(Path.Combine(Application.dataPath, "../ExpeditionTestSaves/" + Guid.NewGuid().ToString("N") + "/save.json")));
            yield return Ready();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f; Time.captureDeltaTime = capture;
            if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
            if (scene.IsValid() && scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
        }

        private IEnumerator Ready()
        { float end = Time.realtimeSinceStartup + 20f; while (!world.IsReady && Time.realtimeSinceStartup < end) yield return null; Assert.That(world.IsReady, Is.True); }

        private void Teleport(Vector3 position)
        {
            CharacterController c = movement.GetComponent<CharacterController>(); c.enabled = false; movement.transform.position = position; c.enabled = true;
            GameBootstrap.Instance.Events.RaisePlayerTeleported(position); world.Refresh();
        }

        /// <summary>Every layer renders without NaN, infinite or blown-out pixels where the explorer stands.</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator EveryLayerRendersWithoutBlownOutPixels()
        {
            BatchSceneBuilder.RegisterWorldFlats(); AbyssWorldGenerator.Prepare();
            CaveTunnel mouth = CaveNetwork.Tunnels[0];
            (string name, Vector3 at)[] spots =
            {
                ("layer1_gorge", AbyssCrater.TerracePoint(4, 0.6f, 0.5f) + Vector3.up * 3f),
                ("layer2_jungle", AbyssCrater.TerracePoint(9, 0.6f, 0.5f) + Vector3.up * 3f),
                ("layer3_basin", AbyssCrater.TerracePoint(14, 0.6f, 0.5f) + Vector3.up * 3f),
                ("layer4_terrace", AbyssCrater.TerracePoint(18, 0.6f, 0.5f) + Vector3.up * 3f),
                ("layer4_mouth", mouth.Foot - mouth.Into * 16f + Vector3.up * 2f),
                ("layer4_chamber", CaveNetwork.Rooms[0].Centre + Vector3.up * 2f),
                ("layer5_garden", AbyssCrater.DropLanding + new Vector3(30f, 4f, 20f)),
                ("layer6_heart", AbyssCrater.TerracePoint(26, 0.6f, 0.5f) + Vector3.up * 3f),
            };
            StringBuilder report = new StringBuilder();
            int worst = 0;
            foreach ((string name, Vector3 at) in spots)
            {
                Teleport(at); yield return null; yield return Ready();
                for (int f = 0; f < 150; f++) yield return null; // the atmosphere eases into the layer, nearby lights wake up
                worst = Mathf.Max(worst, Inspect(name, at, report));
            }
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../Tools/Validation/Batch7World"));
            File.WriteAllText(Path.Combine(folder, "look_probe.txt"), report.ToString());
            Debug.Log(report.ToString());
            Assert.That(worst, Is.EqualTo(0), "bad pixels in some layer: see Tools/Validation/Batch7World/look_probe.txt");
        }

        /// <summary>Renders the gameplay camera twice (post-processed PNG for review, raw HDR for the check) and reports the bad pixels and what they show.</summary>
        private static int Inspect(string name, Vector3 at, StringBuilder report)
        {
            Camera view = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();
            UniversalAdditionalCameraData data = view.GetUniversalAdditionalCameraData();
            RenderTexture previous = view.targetTexture;
            const int w = 640, h = 360;
            RenderTexture ldr = RenderTexture.GetTemporary(w, h, 24);
            view.targetTexture = ldr; view.Render(); view.Render(); view.targetTexture = previous;
            Texture2D shot = Read(ldr, TextureFormat.RGB24);
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../Tools/Validation/Batch7World"));
            File.WriteAllBytes(Path.Combine(folder, "look_" + name + ".png"), shot.EncodeToPNG());
            Object.Destroy(shot); RenderTexture.ReleaseTemporary(ldr);

            bool post = data.renderPostProcessing;
            RenderTexture hdr = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGBHalf);
            data.renderPostProcessing = false;
            view.targetTexture = hdr; view.Render(); view.targetTexture = previous;
            data.renderPostProcessing = post;
            Texture2D raw = Read(hdr, TextureFormat.RGBAHalf);
            RenderTexture.ReleaseTemporary(hdr);
            Color[] pixels = raw.GetPixels();
            Object.Destroy(raw);
            int nan = 0, inf = 0, blown = 0; float brightest = 0f;
            StringBuilder samples = new StringBuilder();
            for (int i = 0; i < pixels.Length; i++)
            {
                Color c = pixels[i];
                bool isNan = float.IsNaN(c.r) || float.IsNaN(c.g) || float.IsNaN(c.b);
                bool isInf = float.IsInfinity(c.r) || float.IsInfinity(c.g) || float.IsInfinity(c.b);
                float peak = isNan || isInf ? 0f : Mathf.Max(c.r, Mathf.Max(c.g, c.b));
                if (isNan) nan++; else if (isInf) inf++; else if (peak > 24f) blown++;
                if (!isNan && !isInf) brightest = Mathf.Max(brightest, peak);
                if ((isNan || isInf || peak > 24f) && (nan + inf + blown) % 997 == 1 && samples.Length < 1200)
                {
                    int x = i % w, y = i / w;
                    Ray ray = view.ViewportPointToRay(new Vector3((x + 0.5f) / w, (y + 0.5f) / h, 0f));
                    string what = Physics.Raycast(ray, out RaycastHit hit, 2000f, ~0, QueryTriggerInteraction.Ignore) ? hit.collider.name + " at " + hit.distance.ToString("F1") + " m" : "nothing (sky, fog or a prop without collider)";
                    samples.AppendLine("    " + (isNan ? "NaN" : isInf ? "Inf" : "blown " + peak.ToString("F0")) + " px (" + x + "," + y + "): " + what);
                }
            }
            Light sun = RenderSettings.sun;
            int near = 0; float strongest = 0f;
            foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.enabled && l.gameObject.activeInHierarchy && l.type != LightType.Directional && (l.transform.position - at).magnitude < l.range + 40f) { near++; strongest = Mathf.Max(strongest, l.intensity); }
            report.AppendLine(name + ": NaN " + nan + ", Inf " + inf + ", blown " + blown + ", brightest " + brightest.ToString("F1") + " | sun " + (sun != null ? sun.color.ToString("F2") + " x" + sun.intensity.ToString("F2") : "none")
                + ", ambient " + RenderSettings.ambientSkyColor.ToString("F2") + ", fog " + RenderSettings.fogColor.ToString("F2") + " " + RenderSettings.fogStartDistance.ToString("F0") + "-" + RenderSettings.fogEndDistance.ToString("F0")
                + ", look " + Shader.GetGlobalVector("_AbyssLook").ToString("F4") + ", point lights near " + near + " (strongest " + strongest.ToString("F0") + ")");
            report.Append(samples);
            if (nan + inf > 0) // which pass makes them: render again with one renderer feature switched off at a time
            {
                ScriptableRendererData renderer = UnityEditor.AssetDatabase.LoadAssetAtPath<ScriptableRendererData>("Assets/Settings/PC_Renderer.asset");
                if (renderer != null)
                    foreach (ScriptableRendererFeature feature in renderer.rendererFeatures)
                    {
                        if (feature == null || !feature.isActive) continue;
                        feature.SetActive(false);
                        report.AppendLine("    without " + feature.GetType().Name + ": NaN " + CountBad(view, w, h));
                        feature.SetActive(true);
                    }
                System.Collections.Generic.List<Renderer> off = new System.Collections.Generic.List<Renderer>();
                foreach (ParticleSystemRenderer r in Object.FindObjectsByType<ParticleSystemRenderer>(FindObjectsSortMode.None)) if (r.enabled) { r.enabled = false; off.Add(r); }
                report.AppendLine("    without particles (" + off.Count + "): NaN " + CountBad(view, w, h));
                foreach (Renderer r in off) r.enabled = true;
                off.Clear();
                foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                    if (r.enabled && r.sharedMaterial != null && r.sharedMaterial.shader.name == "Abyss/Terrain") { r.enabled = false; off.Add(r); }
                report.AppendLine("    without terrain renderers (" + off.Count + "): NaN " + CountBad(view, w, h));
                foreach (Renderer r in off) r.enabled = true;
                off.Clear();
                foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                    if (r.enabled && (r.sharedMaterial == null || r.sharedMaterial.shader.name != "Abyss/Terrain")) { r.enabled = false; off.Add(r); }
                report.AppendLine("    without other mesh renderers (" + off.Count + "): NaN " + CountBad(view, w, h));
                foreach (Renderer r in off) r.enabled = true;
                Vector4 look = Shader.GetGlobalVector("_AbyssLook");
                Shader.SetGlobalVector("_AbyssLook", Vector4.zero);
                report.AppendLine("    without rim and height fog: NaN " + CountBad(view, w, h));
                Shader.SetGlobalVector("_AbyssLook", look);
                if (RenderSettings.sun != null)
                {
                    LightShadows shadows = RenderSettings.sun.shadows; RenderSettings.sun.shadows = LightShadows.None;
                    report.AppendLine("    without sun shadows: NaN " + CountBad(view, w, h));
                    RenderSettings.sun.shadows = shadows;
                    float intensity = RenderSettings.sun.intensity; RenderSettings.sun.intensity = 0f;
                    report.AppendLine("    without sun: NaN " + CountBad(view, w, h));
                    RenderSettings.sun.intensity = intensity;
                }
                FogMode mode = RenderSettings.fogMode; bool fog = RenderSettings.fog; RenderSettings.fog = false;
                report.AppendLine("    without fog: NaN " + CountBad(view, w, h) + " (fog mode " + mode + ", density " + RenderSettings.fogDensity + ")");
                RenderSettings.fog = fog;
            }
            return nan + inf + (blown > pixels.Length / 50 ? blown : 0);
        }

        private static int CountBad(Camera view, int w, int h)
        {
            UniversalAdditionalCameraData data = view.GetUniversalAdditionalCameraData();
            bool post = data.renderPostProcessing;
            RenderTexture hdr = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGBHalf), previous = view.targetTexture;
            data.renderPostProcessing = false;
            view.targetTexture = hdr; view.Render(); view.targetTexture = previous;
            data.renderPostProcessing = post;
            Texture2D raw = Read(hdr, TextureFormat.RGBAHalf);
            RenderTexture.ReleaseTemporary(hdr);
            int bad = 0;
            foreach (Color c in raw.GetPixels()) if (float.IsNaN(c.r) || float.IsNaN(c.g) || float.IsNaN(c.b) || float.IsInfinity(c.r) || float.IsInfinity(c.g) || float.IsInfinity(c.b)) bad++;
            Object.Destroy(raw);
            return bad;
        }

        private static Texture2D Read(RenderTexture target, TextureFormat format)
        {
            RenderTexture active = RenderTexture.active; RenderTexture.active = target;
            Texture2D read = new Texture2D(target.width, target.height, format, false);
            read.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0); read.Apply();
            RenderTexture.active = active;
            return read;
        }
    }
}
