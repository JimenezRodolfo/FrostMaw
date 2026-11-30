using System;
using System.Collections.Generic;
using System.IO;
using Abyss.Core;
using Abyss.EditorTools.World;
using Abyss.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Abyss.EditorTools
{
    /// <summary>Generates everything the frosted-glass interface needs: rounded and glyph sprites, glass and text materials,
    /// the blur render feature on both URP renderers and the theme's glass settings. Idempotent.</summary>
    public static class UIGlassAssets
    {
        private const string SpriteFolder = Constants.ProjectRoot + "/Sprites/UI/Glass/";
        private const string MaterialFolder = Constants.ProjectRoot + "/Materials/UI/";
        private const float PanelTintStrength = 0.78f, VeilTintStrength = 0.24f; // paper and cells hide most of the world behind them
        private static readonly string[] Renderers = { "Assets/Settings/PC_Renderer.asset", "Assets/Settings/Mobile_Renderer.asset" };

        /// <summary>Creates or refreshes every glass asset and switches the theme to it.</summary>
        public static void Ensure(UIThemeSO theme)
        {
            Directory.CreateDirectory(SpriteFolder); Directory.CreateDirectory(MaterialFolder);
            Sprite rounded = EnsureRounded();
            EnsureSolid(); EnsureVignette();
            foreach (string glyph in new[] { "heart", "bolt", "food", "drop", "thermo", "depth", "pack", "piton", "diamond", "warning", "needle", "spark", "disc", "ring" }) EnsureGlyph(glyph);
            Material glass = EnsureGlass("UI_Glass", PanelTintStrength, 0.62f, 0.26f), veil = EnsureGlass("UI_GlassVeil", VeilTintStrength, 0.8f, 0f);
            glass.SetFloat("_Paper", 1f); veil.SetFloat("_Paper", 0f); // panels are weathered paper; full-screen veils stay plain
            EnsurePaper(); EnsureSlot();
            theme.ConfigureGlass(glass, veil, rounded, new Color(0.04f, 0.07f, 0.12f, PanelTintStrength), new Color(0.15f, 0.2f, 0.28f, PanelTintStrength));
            EditorUtility.SetDirty(theme);
            EnsureRendererFeature();
            AssetDatabase.SaveAssets();
        }

        /// <summary>Loads a white icon of the HUD.</summary>
        public static Sprite Glyph(string id) => AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + "glyph_" + id + ".png");
        /// <summary>A plain white sprite for filled bars.</summary>
        public static Sprite Solid => AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + "glass_solid.png");
        /// <summary>The soft darkening over the menu videos.</summary>
        public static Sprite Vignette => AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + "menu_vignette.png");
        /// <summary>Torn, weathered paper (sliced) for panels.</summary>
        public static Sprite Paper => AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + "paper_panel.png");
        /// <summary>Rounded shape for buttons and cells.</summary>
        public static Sprite Rounded => AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + "glass_panel.png");
        /// <summary>Round item slot.</summary>
        public static Sprite Slot => AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + "slot_round.png");

        /// <summary>Text material with a soft shadow, readable over snow and sand.</summary>
        public static Material TextMaterial(TMP_FontAsset font, string id, float dilate, float softness, float offset, float alpha)
        {
            string path = MaterialFolder + id + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) { material = new Material(font.material); AssetDatabase.CreateAsset(material, path); }
            else material.CopyPropertiesFromMaterial(font.material);
            material.shader = font.material.shader;
            material.EnableKeyword("UNDERLAY_ON");
            material.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, alpha));
            material.SetFloat("_UnderlayOffsetX", 0f); material.SetFloat("_UnderlayOffsetY", -offset);
            material.SetFloat("_UnderlayDilate", dilate); material.SetFloat("_UnderlaySoftness", softness);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material EnsureGlass(string id, float tint, float brightness, float rim)
        {
            string path = MaterialFolder + id + ".mat";
            Shader shader = Shader.Find("Abyss/UIGlass");
            if (shader == null) throw new InvalidOperationException("Missing shader Abyss/UIGlass");
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) { material = new Material(shader); AssetDatabase.CreateAsset(material, path); }
            material.shader = shader;
            material.SetFloat("_PanelAlpha", tint); material.SetFloat("_Brightness", brightness);
            material.SetColor("_RimColor", new Color(0.86f, 0.94f, 1f, rim));
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void EnsureRendererFeature()
        {
            Shader blur = Shader.Find("Hidden/Abyss/GlassBlur");
            if (blur == null) throw new InvalidOperationException("Missing shader Hidden/Abyss/GlassBlur");
            foreach (string path in Renderers)
            {
                ScriptableRendererData data = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(path);
                if (data == null) continue;
                UIGlassFeature feature = data.rendererFeatures.Find(f => f is UIGlassFeature) as UIGlassFeature;
                if (feature == null)
                {
                    feature = ScriptableObject.CreateInstance<UIGlassFeature>(); feature.name = "UIGlass";
                    AssetDatabase.AddObjectToAsset(feature, data);
                    AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out string _, out long id);
                    SerializedObject s = new SerializedObject(data);
                    SerializedProperty list = s.FindProperty("m_RendererFeatures"), map = s.FindProperty("m_RendererFeatureMap");
                    list.arraySize++; list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = feature;
                    map.arraySize++; map.GetArrayElementAtIndex(map.arraySize - 1).longValue = id;
                    s.ApplyModifiedPropertiesWithoutUndo();
                }
                feature.Configure(blur);
                EditorUtility.SetDirty(feature); EditorUtility.SetDirty(data);
                data.SetDirty();
            }
        }

        // ------------------------------------------------------------------------------------------- sprites
        private static Sprite Save(Texture2D texture, string file, Vector4 border, bool linear)
        {
            string path = SpriteFolder + file;
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single; importer.spriteBorder = border;
            importer.alphaIsTransparency = !linear; importer.mipmapEnabled = false; importer.sRGBTexture = !linear; importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear; importer.textureCompression = TextureImporterCompression.Uncompressed; importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Sprite EnsureRounded()
        {
            const int size = 96; const float radius = 22f, half = size * 0.5f;
            Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(Mathf.Abs(x + 0.5f - half), Mathf.Abs(y + 0.5f - half)) - Vector2.one * (half - radius - 1f);
                    float d = Vector2.Max(p, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(p.x, p.y), 0f) - radius;
                    float alpha = Mathf.Clamp01(0.5f - d), rimMask = Mathf.Clamp01((-d - 0.8f) / 1.4f);
                    t.SetPixel(x, y, new Color(0.5f, 1f, rimMask, alpha)); // red 0.5 and green 1: no paper grain on plain cells
                }
            t.Apply();
            return Save(t, "glass_panel.png", Vector4.one * 26f, true);
        }

        private static void EnsureSolid()
        {
            Texture2D t = new Texture2D(8, 8, TextureFormat.RGBA32, false);
            for (int y = 0; y < 8; y++) for (int x = 0; x < 8; x++) t.SetPixel(x, y, Color.white);
            t.Apply();
            Save(t, "glass_solid.png", Vector4.zero, false);
        }

        /// <summary>Weathered paper: torn edges that wander along every side (alpha), long fibres and blotches (red, 0.5 =
        /// neutral) and edges darkened as if singed (green). Sliced, so panels of any size keep their torn rim.</summary>
        private static void EnsurePaper()
        {
            const int size = 256;
            Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float sideX = x < size / 2 ? 1.7f : 8.3f, sideY = y < size / 2 ? 4.1f : 11.9f;
                    float tearX = 4f + Mathf.PerlinNoise(y * 0.09f, sideX) * 8f + Mathf.PerlinNoise(y * 0.42f, sideX + 20f) * 2.5f; // left and right rims
                    float tearY = 4f + Mathf.PerlinNoise(x * 0.09f, sideY) * 8f + Mathf.PerlinNoise(x * 0.42f, sideY + 20f) * 2.5f; // top and bottom rims
                    float edge = Mathf.Min(Mathf.Min(x, size - 1 - x) - tearX, Mathf.Min(y, size - 1 - y) - tearY);
                    float alpha = Mathf.Clamp01(edge + 0.5f);
                    float fibre = 0.5f + (Mathf.PerlinNoise(x * 0.11f, y * 0.025f) - 0.5f) * 0.3f + (Mathf.PerlinNoise(x * 0.37f + 3f, y * 0.37f) - 0.5f) * 0.14f
                        + (AbyssNoise.Hash(x, y, 7) - 0.5f) * 0.05f;
                    float blotch = 0.92f + Mathf.PerlinNoise(x * 0.018f + 11f, y * 0.018f) * 0.12f;
                    float burn = Mathf.Lerp(0.55f, 1f, Mathf.SmoothStep(0f, 1f, edge / 24f)) * blotch;
                    t.SetPixel(x, y, new Color(Mathf.Clamp01(fibre), Mathf.Clamp01(burn), 1f, alpha));
                }
            t.Apply();
            Save(t, "paper_panel.png", Vector4.one * 64f, true);
        }

        /// <summary>A round slot: a disc darkening toward its rim, with a thin catch-light ring (blue channel) at the edge.</summary>
        private static void EnsureSlot()
        {
            const int size = 128; const float radius = 61f, half = size * 0.5f;
            Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float r = new Vector2(x + 0.5f - half, y + 0.5f - half).magnitude;
                    float alpha = Mathf.Clamp01(radius - r + 0.5f);
                    float shade = 1f - 0.3f * Mathf.SmoothStep(radius * 0.5f, radius, r);
                    float ring = Mathf.Clamp01(1f - Mathf.Abs(r - (radius - 2.5f)) / 1.6f);
                    t.SetPixel(x, y, new Color(0.5f, shade, 1f - ring * 0.8f, alpha));
                }
            t.Apply();
            Save(t, "slot_round.png", Vector4.zero, true);
        }

        private static void EnsureVignette()
        {
            const int w = 320, h = 180;
            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = x / (w - 1f), v = y / (h - 1f);
                    float left = Mathf.SmoothStep(0.62f, 0f, Mathf.InverseLerp(0f, 0.58f, u)), bottom = Mathf.SmoothStep(0.5f, 0f, Mathf.InverseLerp(0f, 0.3f, v)), top = Mathf.SmoothStep(0.26f, 0f, Mathf.InverseLerp(1f, 0.82f, v));
                    t.SetPixel(x, y, new Color(0.1f, 0.055f, 0.02f, Mathf.Clamp01(left + bottom * 0.7f + top))); // warm, sepia shade
                }
            t.Apply();
            Save(t, "menu_vignette.png", Vector4.zero, false);
        }

        private static bool InPoly(float x, float y, params float[] xy)
        {
            bool inside = false;
            for (int i = 0, j = xy.Length - 2; i < xy.Length; j = i, i += 2)
                if ((xy[i + 1] > y) != (xy[j + 1] > y) && x < (xy[j] - xy[i]) * (y - xy[i + 1]) / (xy[j + 1] - xy[i + 1]) + xy[i]) inside = !inside;
            return inside;
        }

        private static bool Round(float x, float y, float cx, float cy, float r) => (x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r;
        private static bool Box(float x, float y, float x0, float y0, float x1, float y1) => x >= x0 && x <= x1 && y >= y0 && y <= y1;

        private static bool Shape(string id, float x, float y)
        {
            switch (id)
            {
                case "heart": { float a = x * 1.12f, b = (y + 0.08f) * 1.12f, q = a * a + b * b - 0.72f; return q * q * q - a * a * b * b * b <= 0f; }
                case "bolt": return InPoly(x, y, 0.2f, 0.92f, -0.56f, -0.08f, -0.06f, -0.08f, -0.24f, -0.92f, 0.56f, 0.2f, 0.06f, 0.2f);
                case "food": // a drumstick: wide meat, short bone
                {
                    float u = (x - y) * 0.7071f, v = (x + y) * 0.7071f - 0.3f; // along the bone
                    bool meat = (u * u) / (0.56f * 0.56f) + (v * v) / (0.66f * 0.66f) <= 1f;
                    bool bone = Mathf.Abs(u) <= 0.11f && v <= -0.4f && v >= -1.02f;
                    return meat || bone || Round(u, v, -0.14f, -1.04f, 0.15f) || Round(u, v, 0.14f, -1.04f, 0.15f);
                }
                case "drop": return Round(x, y, 0f, -0.28f, 0.6f) || InPoly(x, y, 0f, 0.95f, -0.52f, -0.02f, 0.52f, -0.02f);
                case "thermo": return (Round(x, y, 0f, -0.52f, 0.4f) || Box(x, y, -0.18f, -0.5f, 0.18f, 0.72f) || Round(x, y, 0f, 0.72f, 0.18f)) || Box(x, y, 0.32f, 0.5f, 0.62f, 0.6f) || Box(x, y, 0.32f, 0.16f, 0.52f, 0.26f) || Box(x, y, 0.32f, -0.18f, 0.62f, -0.08f);
                case "depth": return InPoly(x, y, 0f, -0.92f, -0.62f, -0.16f, -0.2f, -0.16f, -0.2f, 0.84f, 0.2f, 0.84f, 0.2f, -0.16f, 0.62f, -0.16f);
                case "pack": return (Box(x, y, -0.62f, -0.82f, 0.62f, 0.34f) || Round(x, y, 0f, 0.3f, 0.62f)) && !Box(x, y, -0.34f, -0.5f, 0.34f, -0.34f) || (Round(x, y, 0f, 0.82f, 0.22f) && !Round(x, y, 0f, 0.82f, 0.1f));
                case "diamond": return Mathf.Abs(x) * 1.35f + Mathf.Abs(y) <= 0.95f;
                case "warning": return InPoly(x, y, 0f, 0.92f, -0.92f, -0.78f, 0.92f, -0.78f) && !(Box(x, y, -0.09f, -0.18f, 0.09f, 0.46f) || Round(x, y, 0f, -0.48f, 0.11f));
                case "spark": return InPoly(x, y, 0f, 0.95f, 0.2f, 0.2f, 0.95f, 0f, 0.2f, -0.2f, 0f, -0.95f, -0.2f, -0.2f, -0.95f, 0f, -0.2f, 0.2f);
                case "disc": return Round(x, y, 0f, 0f, 0.97f);
                case "ring": return Round(x, y, 0f, 0f, 0.97f) && !Round(x, y, 0f, 0f, 0.9f);
                case "needle": return InPoly(x, y, 0f, 0.95f, -0.2f, 0f, 0f, -0.12f, 0.2f, 0f);
                case "piton": return InPoly(x, y, -0.16f, 0.44f, 0.16f, 0.44f, 0.04f, -0.94f, -0.04f, -0.94f) || (Round(x, y, 0f, 0.62f, 0.32f) && !Round(x, y, 0f, 0.62f, 0.16f));
                default: return false;
            }
        }

        private static void EnsureGlyph(string id)
        {
            const int size = 96, samples = 4;
            Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int py = 0; py < size; py++)
                for (int px = 0; px < size; px++)
                {
                    int hits = 0;
                    for (int sy = 0; sy < samples; sy++)
                        for (int sx = 0; sx < samples; sx++)
                        {
                            float x = (px + (sx + 0.5f) / samples) / size * 2f - 1f, y = (py + (sy + 0.5f) / samples) / size * 2f - 1f;
                            if (Shape(id, x, y)) hits++;
                        }
                    t.SetPixel(px, py, new Color(1f, 1f, 1f, hits / (float)(samples * samples)));
                }
            t.Apply();
            Save(t, "glyph_" + id + ".png", Vector4.zero, false);
        }
    }
}
