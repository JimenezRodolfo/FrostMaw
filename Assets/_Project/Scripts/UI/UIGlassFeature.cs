using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace Abyss.UI
{
    /// <summary>Shared state of the frosted-glass UI: which blurred image the glass panels show.</summary>
    public static class UIGlass
    {
        /// <summary>Global blurred backdrop sampled by the Abyss/UIGlass shader.</summary>
        public static readonly int TextureId = Shader.PropertyToID("_AbyssGlassTex");
        /// <summary>Whether the camera frame feeds the glass (false while the menu videos do).</summary>
        public static bool LiveBlur = true;
        /// <summary>Publishes the blurred image behind the UI.</summary>
        public static void Publish(Texture texture) => Shader.SetGlobalTexture(TextureId, texture);
    }

    /// <summary>Blurs the finished camera frame into a persistent low-resolution texture for the glass UI.</summary>
    public sealed class UIGlassFeature : ScriptableRendererFeature
    {
        [SerializeField, Tooltip("Dual-filter blur shader.")] private Shader blurShader;
        [SerializeField, Tooltip("Resolution divider of the blurred frame."), Range(2, 8)] private int divider = 3;
        private Material material;
        private GlassPass pass;

        /// <summary>Wires the blur shader; called by the UI asset generator.</summary>
        public void Configure(Shader shader) => blurShader = shader;

        /// <inheritdoc />
        public override void Create()
        {
            if (blurShader == null) blurShader = Shader.Find("Hidden/Abyss/GlassBlur");
            if (blurShader == null) return;
            if (material == null) material = CoreUtils.CreateEngineMaterial(blurShader);
            pass = new GlassPass(material, divider);
        }

        /// <inheritdoc />
        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (pass == null || !UIGlass.LiveBlur || renderingData.cameraData.cameraType != CameraType.Game) return;
            renderer.EnqueuePass(pass);
        }

        /// <inheritdoc />
        protected override void Dispose(bool disposing)
        {
            pass?.Release();
            CoreUtils.Destroy(material);
            material = null;
        }

        private sealed class GlassPass : ScriptableRenderPass
        {
            private const int Down = 0, Up = 1;
            private readonly Material material;
            private readonly int divider;
            private RTHandle result;

            public GlassPass(Material blur, int resolutionDivider)
            {
                material = blur; divider = resolutionDivider;
                renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing;
                requiresIntermediateTexture = true;
            }

            public void Release() { result?.Release(); result = null; }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                UniversalResourceData resources = frame.Get<UniversalResourceData>();
                if (resources.isActiveTargetBackBuffer) return;
                UniversalCameraData camera = frame.Get<UniversalCameraData>();
                RenderTextureDescriptor d = camera.cameraTargetDescriptor;
                d.msaaSamples = 1; d.depthBufferBits = 0; d.depthStencilFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.None;
                d.width = Mathf.Max(64, d.width / divider); d.height = Mathf.Max(36, d.height / divider);
                RenderingUtils.ReAllocateHandleIfNeeded(ref result, d, FilterMode.Bilinear, TextureWrapMode.Clamp, name: "_AbyssGlassResult");
                TextureHandle target = graph.ImportTexture(result);
                RenderTextureDescriptor half = d; half.width = Mathf.Max(32, d.width / 2); half.height = Mathf.Max(18, d.height / 2);
                RenderTextureDescriptor quarter = half; quarter.width = Mathf.Max(16, half.width / 2); quarter.height = Mathf.Max(9, half.height / 2);
                TextureHandle a = UniversalRenderer.CreateRenderGraphTexture(graph, d, "_AbyssGlassA", false, FilterMode.Bilinear, TextureWrapMode.Clamp);
                TextureHandle b = UniversalRenderer.CreateRenderGraphTexture(graph, half, "_AbyssGlassB", false, FilterMode.Bilinear, TextureWrapMode.Clamp);
                TextureHandle c = UniversalRenderer.CreateRenderGraphTexture(graph, quarter, "_AbyssGlassC", false, FilterMode.Bilinear, TextureWrapMode.Clamp);
                TextureHandle e = UniversalRenderer.CreateRenderGraphTexture(graph, half, "_AbyssGlassD", false, FilterMode.Bilinear, TextureWrapMode.Clamp);
                graph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(resources.activeColorTexture, a, material, Down), "Abyss Glass 1");
                graph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(a, b, material, Down), "Abyss Glass 2");
                graph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(b, c, material, Down), "Abyss Glass 3");
                graph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(c, e, material, Up), "Abyss Glass 4");
                graph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(e, target, material, Up), "Abyss Glass 5");
                UIGlass.Publish(result.rt);
            }
        }
    }
}
