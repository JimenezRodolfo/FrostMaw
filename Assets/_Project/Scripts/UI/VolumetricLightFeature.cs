using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace Abyss.UI
{
    /// <summary>Shared state of the volumetric sunlight: how much light the air scatters in the explorer's layer.</summary>
    public static class VolumetricLight
    {
        /// <summary>Scattering strength of the current layer (0 = off); set by AbyssAtmosphere.</summary>
        public static float Strength;
    }

    /// <summary>Volumetric sunlight: each view ray is marched through the main light's shadow map at half resolution, so beams
    /// of light pour between trees, rocks and the explorer; the result is blurred and added before post-processing.</summary>
    public sealed class VolumetricLightFeature : ScriptableRendererFeature
    {
        [SerializeField, Tooltip("Volumetric light shader.")] private Shader shader;
        [SerializeField, Tooltip("Resolution divider of the march."), Range(1, 4)] private int divider = 2;
        [SerializeField, Tooltip("How far each ray is marched (m)."), Range(10f, 200f)] private float maxDistance = 60f;
        [SerializeField, Tooltip("Air density (scattering per metre)."), Range(0.0005f, 0.1f)] private float density = 0.0022f;
        [SerializeField, Tooltip("Forward scattering: beams glow when looking toward the sun."), Range(0f, 0.95f)] private float anisotropy = 0.42f;
        private Material material;
        private MarchPass pass;

        /// <summary>Wires the shader; called by the world look generator.</summary>
        public void Configure(Shader volumeShader) => shader = volumeShader;

        /// <summary>Sets the air: march distance (m), scattering per metre and forward scattering.</summary>
        public void ConfigureAir(float distance, float scattering, float forward) { maxDistance = distance; density = scattering; anisotropy = forward; }

        /// <inheritdoc />
        public override void Create()
        {
            if (shader == null) shader = Shader.Find("Hidden/Abyss/VolumetricLight");
            if (shader == null) return;
            if (material == null) material = CoreUtils.CreateEngineMaterial(shader);
            pass = new MarchPass(material, divider);
        }

        /// <inheritdoc />
        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (pass == null || VolumetricLight.Strength <= 0.001f || renderingData.cameraData.cameraType != CameraType.Game) return;
            Light sun = RenderSettings.sun;
            if (sun == null || !sun.isActiveAndEnabled || sun.intensity <= 0.01f) return;
            pass.Setup(new Vector4(maxDistance, density, anisotropy, 0f), sun.color * (sun.intensity * VolumetricLight.Strength));
            pass.ConfigureInput(ScriptableRenderPassInput.Depth);
            renderer.EnqueuePass(pass);
        }

        /// <inheritdoc />
        protected override void Dispose(bool disposing)
        {
            CoreUtils.Destroy(material);
            material = null;
        }

        private sealed class MarchPass : ScriptableRenderPass
        {
            private const int March = 0, Blur = 1, Composite = 2;
            private static readonly int VolumeId = Shader.PropertyToID("_AbyssVolume"), ColorId = Shader.PropertyToID("_AbyssVolumeColor"), VolumeTexId = Shader.PropertyToID("_AbyssVolumeTex");
            private readonly Material material;
            private readonly int divider;
            private Vector4 settings;
            private Color tint;

            private sealed class MarchData { public TextureHandle depth; public Material material; }
            private sealed class CompositeData { public TextureHandle source, volume; public Material material; }

            public MarchPass(Material volume, int resolutionDivider)
            {
                material = volume; divider = resolutionDivider;
                renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
                requiresIntermediateTexture = true;
            }

            public void Setup(Vector4 volume, Color colour) { settings = volume; tint = colour; }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                UniversalResourceData resources = frame.Get<UniversalResourceData>();
                if (resources.isActiveTargetBackBuffer || !resources.cameraDepthTexture.IsValid()) return;
                UniversalCameraData camera = frame.Get<UniversalCameraData>();
                material.SetVector(VolumeId, settings); material.SetColor(ColorId, tint);
                RenderTextureDescriptor full = camera.cameraTargetDescriptor;
                full.msaaSamples = 1; full.depthBufferBits = 0; full.depthStencilFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.None;
                RenderTextureDescriptor small = full;
                small.width = Mathf.Max(64, full.width / divider); small.height = Mathf.Max(36, full.height / divider);
                TextureHandle marched = UniversalRenderer.CreateRenderGraphTexture(graph, small, "_AbyssVolumeMarch", false, FilterMode.Bilinear, TextureWrapMode.Clamp);
                TextureHandle blurred = UniversalRenderer.CreateRenderGraphTexture(graph, small, "_AbyssVolumeBlur", false, FilterMode.Bilinear, TextureWrapMode.Clamp);
                TextureDesc frameDesc = graph.GetTextureDesc(resources.activeColorTexture); // the output matches the camera colour exactly
                frameDesc.name = "_AbyssVolumeFrame"; frameDesc.clearBuffer = false;
                TextureHandle output = graph.CreateTexture(frameDesc);
                using (IRasterRenderGraphBuilder builder = graph.AddRasterRenderPass("Abyss Volumetric March", out MarchData data))
                {
                    data.depth = resources.cameraDepthTexture; data.material = material;
                    builder.UseTexture(resources.cameraDepthTexture);
                    builder.UseAllGlobalTextures(true); // the shadow map is read through URP's global _MainLightShadowmapTexture
                    builder.SetRenderAttachment(marched, 0);
                    builder.SetRenderFunc(static (MarchData d, RasterGraphContext context) => Blitter.BlitTexture(context.cmd, d.depth, new Vector4(1f, 1f, 0f, 0f), d.material, March));
                }
                graph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(marched, blurred, material, Blur), "Abyss Volumetric Blur");
                using (IRasterRenderGraphBuilder builder = graph.AddRasterRenderPass("Abyss Volumetric Composite", out CompositeData data))
                {
                    data.source = resources.activeColorTexture; data.volume = blurred; data.material = material;
                    builder.UseTexture(data.source); builder.UseTexture(blurred);
                    builder.SetRenderAttachment(output, 0);
                    builder.SetRenderFunc(static (CompositeData d, RasterGraphContext context) =>
                    {
                        RTHandle volume = d.volume;
                        d.material.SetTexture(VolumeTexId, volume);
                        Blitter.BlitTexture(context.cmd, d.source, new Vector4(1f, 1f, 0f, 0f), d.material, Composite);
                    });
                }
                resources.cameraColor = output; // the composited frame becomes the camera colour: no copy back
            }
        }
    }
}
