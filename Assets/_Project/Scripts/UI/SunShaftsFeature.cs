using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace Abyss.UI
{
    /// <summary>Shared state of the screen-space sun shafts: how strong they are in the explorer's layer.</summary>
    public static class SunShafts
    {
        /// <summary>Shaft strength of the current layer (0 = off); set by AbyssAtmosphere.</summary>
        public static float Strength;
    }

    /// <summary>Screen-space sun shafts: the sky and the far fog around the sun are blurred radially toward it and added to the
    /// frame before post-processing, so light pours over ridges, trees and cliff edges.</summary>
    public sealed class SunShaftsFeature : ScriptableRendererFeature
    {
        [SerializeField, Tooltip("Sun shaft shader.")] private Shader shader;
        [SerializeField, Tooltip("Resolution divider of the shaft buffers."), Range(2, 8)] private int divider = 4;
        [SerializeField, Tooltip("Global intensity multiplier."), Range(0f, 4f)] private float intensity = 0.9f;
        private Material material;
        private ShaftPass pass;

        /// <summary>Wires the shader; called by the world look generator.</summary>
        public void Configure(Shader shaftShader) => shader = shaftShader;

        /// <inheritdoc />
        public override void Create()
        {
            if (shader == null) shader = Shader.Find("Hidden/Abyss/SunShafts");
            if (shader == null) return;
            if (material == null) material = CoreUtils.CreateEngineMaterial(shader);
            pass = new ShaftPass(material, divider);
        }

        /// <inheritdoc />
        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (pass == null || SunShafts.Strength <= 0.001f || renderingData.cameraData.cameraType != CameraType.Game) return;
            Light sun = RenderSettings.sun;
            Camera view = renderingData.cameraData.camera;
            if (sun == null || !sun.isActiveAndEnabled || view == null) return;
            Vector3 toSun = -sun.transform.forward;
            float facing = Vector3.Dot(view.transform.forward, toSun);
            if (facing <= 0.05f) return;
            Vector3 screen = view.WorldToViewportPoint(view.transform.position + toSun * view.farClipPlane * 0.9f);
            if (screen.z <= 0f) return;
            float edge = Mathf.Max(Mathf.Abs(screen.x - 0.5f), Mathf.Abs(screen.y - 0.5f));
            float fade = Mathf.Clamp01(facing * 1.8f) * Mathf.Clamp01(1.7f - edge * 1.4f); // fades as the sun leaves the view
            if (fade <= 0.001f) return;
            pass.Setup(new Vector4(screen.x, screen.y, view.aspect, 0f), sun.color * (sun.intensity * SunShafts.Strength * intensity * fade));
            pass.ConfigureInput(ScriptableRenderPassInput.Depth);
            renderer.EnqueuePass(pass);
        }

        /// <inheritdoc />
        protected override void Dispose(bool disposing)
        {
            CoreUtils.Destroy(material);
            material = null;
        }

        private sealed class ShaftPass : ScriptableRenderPass
        {
            private const int Mask = 0, BlurLong = 1, BlurShort = 2, Composite = 3;
            private static readonly int SunId = Shader.PropertyToID("_AbyssSunScreen"), ColorId = Shader.PropertyToID("_AbyssShaftColor"), ShaftTexId = Shader.PropertyToID("_AbyssShaftTex");
            private readonly Material material;
            private readonly int divider;
            private Vector4 sun;
            private Color tint;

            private sealed class CompositeData { public TextureHandle source, shafts; public Material material; }

            public ShaftPass(Material shafts, int resolutionDivider)
            {
                material = shafts; divider = resolutionDivider;
                renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
                requiresIntermediateTexture = true;
            }

            public void Setup(Vector4 sunScreen, Color colour) { sun = sunScreen; tint = colour; }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                UniversalResourceData resources = frame.Get<UniversalResourceData>();
                if (resources.isActiveTargetBackBuffer || !resources.cameraDepthTexture.IsValid()) return;
                UniversalCameraData camera = frame.Get<UniversalCameraData>();
                material.SetVector(SunId, sun); material.SetColor(ColorId, tint);
                RenderTextureDescriptor full = camera.cameraTargetDescriptor;
                full.msaaSamples = 1; full.depthBufferBits = 0; full.depthStencilFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.None;
                RenderTextureDescriptor small = full;
                small.width = Mathf.Max(64, full.width / divider); small.height = Mathf.Max(36, full.height / divider);
                TextureHandle mask = UniversalRenderer.CreateRenderGraphTexture(graph, small, "_AbyssShaftMask", false, FilterMode.Bilinear, TextureWrapMode.Clamp);
                TextureHandle longBlur = UniversalRenderer.CreateRenderGraphTexture(graph, small, "_AbyssShaftLong", false, FilterMode.Bilinear, TextureWrapMode.Clamp);
                TextureHandle shortBlur = UniversalRenderer.CreateRenderGraphTexture(graph, small, "_AbyssShaftShort", false, FilterMode.Bilinear, TextureWrapMode.Clamp);
                TextureDesc frameDesc = graph.GetTextureDesc(resources.activeColorTexture); // the output matches the camera colour exactly
                frameDesc.name = "_AbyssShaftFrame"; frameDesc.clearBuffer = false;
                TextureHandle output = graph.CreateTexture(frameDesc);
                graph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(resources.cameraDepthTexture, mask, material, Mask), "Abyss Shafts Mask");
                graph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(mask, longBlur, material, BlurLong), "Abyss Shafts Long");
                graph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(longBlur, shortBlur, material, BlurShort), "Abyss Shafts Short");
                using (IRasterRenderGraphBuilder builder = graph.AddRasterRenderPass("Abyss Shafts Composite", out CompositeData data))
                {
                    data.source = resources.activeColorTexture; data.shafts = shortBlur; data.material = material;
                    builder.UseTexture(data.source); builder.UseTexture(shortBlur);
                    builder.SetRenderAttachment(output, 0);
                    builder.SetRenderFunc(static (CompositeData d, RasterGraphContext context) =>
                    {
                        RTHandle shafts = d.shafts;
                        d.material.SetTexture(ShaftTexId, shafts);
                        Blitter.BlitTexture(context.cmd, d.source, new Vector4(1f, 1f, 0f, 0f), d.material, Composite);
                    });
                }
                resources.cameraColor = output; // the composited frame becomes the camera colour: no copy back
            }
        }
    }
}
