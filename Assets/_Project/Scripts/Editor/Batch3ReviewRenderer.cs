using System.IO;
using Abyss.UI;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
namespace Abyss.EditorTools
{
    /// <summary>Captures actual runtime UI and world through a synchronous URP render request in batch mode.</summary>
    public static class Batch3ReviewRenderer
    {
        /// <summary>Exports a full-HD PNG while restoring camera and canvas configuration.</summary>
        public static void Capture(string path)
        {
            Camera camera = Camera.main; RenderTexture target = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32); target.Create();
            RenderTexture previousTarget = camera.targetTexture, previousActive = RenderTexture.active; float previousAspect = camera.aspect;
            Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            RenderMode[] modes = new RenderMode[canvases.Length]; Camera[] cameras = new Camera[canvases.Length]; float[] distances = new float[canvases.Length], scales = new float[canvases.Length]; bool[] scalers = new bool[canvases.Length];
            Texture2D pixels = null;
            try
            {
                camera.targetTexture = target; camera.aspect = 1920f / 1080f;
                for (int i = 0; i < canvases.Length; i++)
                {
                    Canvas c = canvases[i]; modes[i] = c.renderMode; cameras[i] = c.worldCamera; distances[i] = c.planeDistance; scales[i] = c.scaleFactor;
                    CanvasScaler scaler = c.GetComponent<CanvasScaler>(); scalers[i] = scaler != null && scaler.enabled;
                    if (c.renderMode == RenderMode.WorldSpace) continue;
                    if (scaler != null) scaler.enabled = false;
                    c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = camera; c.planeDistance = 0.4f; c.scaleFactor = 1f;
                }
                Canvas.ForceUpdateCanvases();
                UIFitWithinParent[] fits = Object.FindObjectsByType<UIFitWithinParent>(FindObjectsSortMode.None); for (int i = 0; i < fits.Length; i++) fits[i].Fit();
                Canvas.ForceUpdateCanvases();
                UniversalRenderPipeline.SingleCameraRequest request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
                if (!RenderPipeline.SupportsRenderRequest(camera, request)) throw new System.InvalidOperationException("Active pipeline does not support a URP review request.");
                RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target; pixels = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
                pixels.ReadPixels(new Rect(0f, 0f, target.width, target.height), 0, 0); pixels.Apply(); Directory.CreateDirectory(Path.GetDirectoryName(path)); File.WriteAllBytes(path, pixels.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = previousTarget; camera.aspect = previousAspect; RenderTexture.active = previousActive;
                for (int i = 0; i < canvases.Length; i++)
                {
                    Canvas c = canvases[i]; c.renderMode = modes[i]; c.worldCamera = cameras[i]; c.planeDistance = distances[i]; c.scaleFactor = scales[i];
                    CanvasScaler scaler = c.GetComponent<CanvasScaler>(); if (scaler != null) scaler.enabled = scalers[i];
                }
                if (pixels != null) Object.DestroyImmediate(pixels); target.Release(); Object.DestroyImmediate(target);
            }
        }
    }
}
