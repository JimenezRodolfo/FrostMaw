using System.Collections.Generic;
using System.IO;
using Abyss.AI;
using Abyss.Core;
using Abyss.Player;
using Abyss.Systems;
using Abyss.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
namespace Abyss.EditorTools
{
    public static partial class BatchSceneBuilder
    {
        private const string FeelFxRoot = "CombatFX";
        private const string VfxTextureRoot = Constants.ProjectRoot + "/Sprites/VFX";
        private const string SfxRoot = Constants.ProjectRoot + "/Audio/SFX";
        private static readonly string[] TrailWeaponIds = { "spear", "crystal_sword" };

        /// <summary>Combat game feel: hit-stop/shake director, impact VFX + synthesized SFX, weapon trails, target reactions,
        /// animated crossbow sight and damage numbers. Runs after the skinned explorer so held models exist.</summary>
        private static void BuildCombatFeel(GameObject generated, Transform player, GameBalanceSO balance, UIThemeSO theme)
        {
            AddCombatFeelStrings();
            CameraRig rig = player.parent.GetComponentInChildren<CameraRig>(true);
            Camera view = player.parent.GetComponentInChildren<Camera>(true);
            CombatFeelDirector director = player.GetComponent<CombatFeelDirector>();
            if (director == null) director = player.gameObject.AddComponent<CombatFeelDirector>();
            director.Configure(balance, rig);
            BuildImpactEffects(generated, player, balance, theme);
            BuildWeaponTrails(player, balance, theme);
            BuildTargetReactions(generated, balance);
            Transform hud = player.parent.Find("HUD/SafeArea");
            BuildCrossbowSight(hud, balance, theme, view);
            BuildDamagePopups(hud, balance, theme, view);
        }

        // ---------------------------------------------------------------- VFX + SFX
        private static void BuildImpactEffects(GameObject generated, Transform player, GameBalanceSO balance, UIThemeSO theme)
        {
            Transform old = generated.transform.Find(FeelFxRoot);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            GameObject fx = new GameObject(FeelFxRoot); fx.transform.SetParent(generated.transform, false);
            Material spark = ParticleMaterial("FX_Spark", VfxTexture("fx_pixel.png", 8, (x, y) => Color.white), true);
            Material ring = ParticleMaterial("FX_Flash", VfxTexture("fx_ring.png", 32, RingPixel), true);
            Material puff = ParticleMaterial("FX_Dust", VfxTexture("fx_puff.png", 16, PuffPixel), false);
            ParticleSystem sparks = Particles("Sparks", fx.transform, spark, 0.18f, 0.38f, 3.5f, 8.5f, 0.09f, 1.6f, 38f, true, 256);
            ParticleSystem flash = Particles("Flash", fx.transform, ring, 0.12f, 0.12f, 0f, 0f, 0.9f, 0f, 0f, false, 16);
            SizeCurve(flash, 0.25f, 1.25f);
            ParticleSystem dust = Particles("Dust", fx.transform, puff, 0.45f, 0.8f, 0.6f, 1.8f, 0.28f, -0.15f, 55f, false, 96);
            SizeCurve(dust, 0.6f, 1.4f);
            AudioSource voice = new GameObject("PlayerVoice").AddComponent<AudioSource>();
            voice.transform.SetParent(fx.transform, false); voice.playOnAwake = false; voice.spatialBlend = 0f;
            AudioSource[] voices = new AudioSource[6];
            for (int i = 0; i < voices.Length; i++)
            {
                voices[i] = new GameObject("ImpactVoice_" + i).AddComponent<AudioSource>();
                voices[i].transform.SetParent(fx.transform, false); voices[i].playOnAwake = false; voices[i].spatialBlend = 0.7f;
                voices[i].rolloffMode = AudioRolloffMode.Linear; voices[i].minDistance = 2f; voices[i].maxDistance = 40f;
            }
            CombatImpactEffects.Clips clips = new CombatImpactEffects.Clips
            {
                swing = Sfx("swing", CombatSfx.Swing), hit = Sfx("hit", CombatSfx.Hit), heavy = Sfx("heavy", CombatSfx.Heavy), thunk = Sfx("thunk", CombatSfx.Thunk),
                shot = Sfx("shot", CombatSfx.Shot), aim = Sfx("aim", CombatSfx.Aim), crank = Sfx("crank", CombatSfx.Crank), loaded = Sfx("loaded", CombatSfx.Loaded),
                evade = Sfx("evade", CombatSfx.Evade), step = Sfx("step", CombatSfx.Step), land = Sfx("land", CombatSfx.Land), pant = Sfx("pant", CombatSfx.Pant),
                snowThump = Sfx("snow_thump", CombatSfx.SnowThump), leafCrash = Sfx("leaf_crash", CombatSfx.LeafCrash)
            };
            Color earth = Color.Lerp(theme.Trail, theme.Panel, 0.35f); earth.a = 0.85f;
            CombatImpactEffects effects = fx.AddComponent<CombatImpactEffects>();
            effects.Configure(balance, sparks, flash, dust, voice, voices, clips, theme.Text, theme.Accent, earth);
            effects.ConfigurePlayer(player);
            AudioSource scrape = new GameObject("SlideScrape").AddComponent<AudioSource>();
            scrape.transform.SetParent(fx.transform, false); scrape.clip = Sfx("slide_loop", CombatSfx.SlideLoop); scrape.loop = true; scrape.playOnAwake = false; scrape.spatialBlend = 0f; scrape.volume = 0f;
            effects.ConfigureSlide(scrape);
        }

        private static ParticleSystem Particles(string name, Transform parent, Material material, float lifeMin, float lifeMax, float speedMin, float speedMax,
            float size, float gravity, float cone, bool stretch, int max)
        {
            GameObject go = new GameObject(name); go.transform.SetParent(parent, false);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false; main.loop = false; main.duration = 1f; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax); main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
            main.startSize = size; main.gravityModifier = gravity; main.maxParticles = max; main.startColor = Color.white;
            ParticleSystem.EmissionModule emission = ps.emission; emission.rateOverTime = 0f;
            ParticleSystem.ShapeModule shape = ps.shape; shape.enabled = cone > 0f; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = cone; shape.radius = 0.03f;
            ParticleSystem.ColorOverLifetimeModule color = ps.colorOverLifetime; color.enabled = true;
            Gradient fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.5f), new GradientAlphaKey(0f, 1f) });
            color.color = fade;
            SizeCurve(ps, 1f, 0.2f);
            ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material; renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
            renderer.renderMode = stretch ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
            if (stretch) { renderer.velocityScale = 0.035f; renderer.lengthScale = 1.2f; }
            return ps;
        }

        private static void SizeCurve(ParticleSystem ps, float from, float to)
        {
            ParticleSystem.SizeOverLifetimeModule sol = ps.sizeOverLifetime; sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, from, 1f, to));
        }

        private static Material ParticleMaterial(string name, Texture2D texture, bool additive)
        {
            string path = Constants.ProjectRoot + "/Materials/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(material, path);
            }
            material.SetTexture("_BaseMap", texture);
            material.SetFloat("_Surface", 1f); material.SetFloat("_Blend", additive ? 2f : 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); material.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f); material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); material.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Color RingPixel(int x, int y) { float d = Vector2.Distance(new Vector2(x, y), new Vector2(15.5f, 15.5f)); return d >= 11f && d <= 15f ? Color.white : Color.clear; }
        private static Color PuffPixel(int x, int y) { float d = Vector2.Distance(new Vector2(x, y), new Vector2(7.5f, 7.5f)); return d <= 7f ? new Color(1f, 1f, 1f, d <= 4.5f ? 1f : 0.55f) : Color.clear; }

        private static Texture2D VfxTexture(string file, int size, System.Func<int, int, Color> pixel, bool sprite = false)
        {
            string path = VfxTextureRoot + "/" + file;
            if (!File.Exists(path))
            {
                Directory.CreateDirectory(VfxTextureRoot);
                Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false); Color[] colors = new Color[size * size];
                for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) colors[y * size + x] = pixel(x, y);
                texture.SetPixels(colors); texture.Apply(); File.WriteAllBytes(path, texture.EncodeToPNG()); Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path);
            }
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            TextureImporterType type = sprite ? TextureImporterType.Sprite : TextureImporterType.Default;
            if (importer.textureType != type || importer.filterMode != FilterMode.Point || importer.mipmapEnabled || importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureType = type; importer.filterMode = FilterMode.Point; importer.mipmapEnabled = false; importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed; importer.wrapMode = TextureWrapMode.Clamp; importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static AudioClip Sfx(string name, System.Func<float[]> synth)
        {
            string path = SfxRoot + "/sfx_" + name + "_v1.wav";
            if (!File.Exists(path)) { Directory.CreateDirectory(SfxRoot); CombatSfx.WriteWav(path, synth()); AssetDatabase.ImportAsset(path); }
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        // ---------------------------------------------------------------- trails and target reactions
        private static void BuildWeaponTrails(Transform player, GameBalanceSO balance, UIThemeSO theme)
        {
            Transform holder = FindDeep(player, "WeaponHolder");
            if (holder == null) return;
            Material material = ParticleMaterial("FX_Trail", VfxTexture("fx_pixel.png", 8, (x, y) => Color.white), true);
            List<TrailRenderer> trails = new List<TrailRenderer>();
            foreach (Transform model in holder)
            {
                bool wanted = false;
                foreach (string id in TrailWeaponIds) if (model.name.StartsWith("item_" + id + "_")) wanted = true;
                if (!wanted) continue;
                Transform previous = model.Find("TrailTip"); if (previous != null) Object.DestroyImmediate(previous.gameObject);
                Vector3 tip = Vector3.zero;
                foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>(true))
                    foreach (Vector3 v in filter.sharedMesh.vertices)
                    {
                        Vector3 local = model.InverseTransformPoint(filter.transform.TransformPoint(v));
                        if (local.sqrMagnitude > tip.sqrMagnitude) tip = local;
                    }
                GameObject tipObject = new GameObject("TrailTip") { layer = Constants.PlayerLayer };
                tipObject.transform.SetParent(model, false); tipObject.transform.localPosition = tip * 0.9f;
                TrailRenderer trail = tipObject.AddComponent<TrailRenderer>();
                trail.sharedMaterial = material; trail.time = balance.TrailLifetime; trail.minVertexDistance = 0.02f; trail.emitting = false;
                trail.widthCurve = AnimationCurve.Linear(0f, 0.16f, 1f, 0f); trail.shadowCastingMode = ShadowCastingMode.Off; trail.receiveShadows = false;
                Gradient gradient = new Gradient(); Color head = theme.Text, tail = theme.Accent;
                gradient.SetKeys(new[] { new GradientColorKey(head, 0f), new GradientColorKey(tail, 1f) }, new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0f, 1f) });
                trail.colorGradient = gradient;
                trails.Add(trail);
            }
            WeaponTrails component = player.GetComponent<WeaponTrails>();
            if (component == null) component = player.gameObject.AddComponent<WeaponTrails>();
            component.Configure(balance, trails.ToArray());
        }

        private static void BuildTargetReactions(GameObject generated, GameBalanceSO balance)
        {
            CombatTrainingDummy dummy = generated.GetComponentInChildren<CombatTrainingDummy>(true);
            if (dummy != null)
            {
                Transform body = dummy.transform.Find("DummyBody");
                if (body == null) body = dummy.transform.Find("WobblePivot/DummyBody");
                if (body != null)
                {
                    Transform pivot = dummy.transform.Find("WobblePivot");
                    if (pivot == null) { pivot = new GameObject("WobblePivot").transform; pivot.SetParent(dummy.transform, false); }
                    body.SetParent(pivot, true); // wobble around the feet, not the capsule centre
                    TargetHitReaction reaction = dummy.GetComponent<TargetHitReaction>();
                    if (reaction == null) reaction = dummy.gameObject.AddComponent<TargetHitReaction>();
                    reaction.Configure(balance, pivot, body.GetComponent<Renderer>());
                }
            }
            foreach (WildlifeFSM animal in generated.GetComponentsInChildren<WildlifeFSM>(true))
            {
                Renderer visual = null;
                foreach (Renderer r in animal.GetComponentsInChildren<Renderer>(true)) if (r.transform != animal.transform) { visual = r; break; }
                if (visual == null) continue;
                TargetHitReaction reaction = animal.GetComponent<TargetHitReaction>();
                if (reaction == null) reaction = animal.gameObject.AddComponent<TargetHitReaction>();
                reaction.Configure(balance, visual.transform, visual);
            }
        }

        private static Transform FindDeep(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }

        // ---------------------------------------------------------------- HUD
        private static void BuildCrossbowSight(Transform hud, GameBalanceSO balance, UIThemeSO theme, Camera view)
        {
            Transform old = hud.Find("CrossbowSight"); if (old != null) Object.DestroyImmediate(old.gameObject);
            RectTransform root = UiRect("CrossbowSight", hud, Vector2.zero, new Vector2(240f, 240f));
            CanvasGroup group = root.gameObject.AddComponent<CanvasGroup>(); group.blocksRaycasts = false; group.interactable = false;
            Sprite thin = SightSprite("ui_sight_ring.png", 64, 27.5f, 31.5f), thick = SightSprite("ui_sight_reload.png", 64, 24f, 31.5f);
            Sprite dotSprite = SightSprite("ui_sight_dot.png", 16, 0f, 7.5f);
            Image ring = UiImage("Ring", root, Vector2.zero, new Vector2(64f, 64f), theme.Text, thin);
            RectTransform[] ticks = new RectTransform[4];
            string[] names = { "TickUp", "TickDown", "TickLeft", "TickRight" };
            for (int i = 0; i < 4; i++)
            {
                Vector2 size = i < 2 ? new Vector2(4f, 16f) : new Vector2(16f, 4f);
                Image shadow = UiImage(names[i], root, Vector2.zero, size + new Vector2(4f, 4f), theme.Outline, null); // hard neo-cartoon outline
                UiImage("Fill", shadow.rectTransform, Vector2.zero, size, theme.Text, null);
                ticks[i] = shadow.rectTransform;
            }
            Image dot = UiImage("Dot", root, Vector2.zero, new Vector2(8f, 8f), theme.Text, dotSprite);
            RectTransform marker = UiRect("HitMarker", hud, Vector2.zero, new Vector2(60f, 60f));
            CanvasGroup markerGroup = marker.gameObject.AddComponent<CanvasGroup>(); markerGroup.blocksRaycasts = false;
            Image[] strokes = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                float angle = 45f + 90f * i; Vector2 offset = Quaternion.Euler(0f, 0f, angle) * Vector2.up * 17f;
                strokes[i] = UiImage("Stroke_" + i, marker, offset, new Vector2(4f, 13f), theme.Text, null);
                strokes[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
            }
            RectTransform reloadRoot = UiRect("ReloadRing", hud, new Vector2(0f, -62f), new Vector2(46f, 46f));
            CanvasGroup reloadGroup = reloadRoot.gameObject.AddComponent<CanvasGroup>(); reloadGroup.blocksRaycasts = false;
            Color back = theme.Outline; back.a = 0.55f;
            UiImage("Track", reloadRoot, Vector2.zero, new Vector2(46f, 46f), back, thick);
            Image fill = UiImage("Fill", reloadRoot, Vector2.zero, new Vector2(46f, 46f), theme.Accent, thick);
            fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Radial360; fill.fillOrigin = (int)Image.Origin360.Top; fill.fillClockwise = true;
            TMP_Text caption = DynamicShopLabel("ReloadCaption", reloadRoot, theme, 0f, 0f, 220f, 30f);
            RectTransform captionRect = caption.rectTransform; captionRect.anchorMin = captionRect.anchorMax = captionRect.pivot = new Vector2(0.5f, 0.5f);
            captionRect.anchoredPosition = new Vector2(0f, -38f); captionRect.sizeDelta = new Vector2(220f, 30f);
            caption.alignment = TextAlignmentOptions.Center; caption.fontSize = 18f; caption.raycastTarget = false;
            caption.gameObject.AddComponent<UILocalizedLabel>().Configure("combat.reloading", caption);
            List<Graphic> idle = new List<Graphic>();
            for (int i = 0; i < 2; i++) { Transform cross = hud.Find("CombatReticle_" + i); if (cross != null) idle.Add(cross.GetComponent<Graphic>()); }
            CrossbowReticle reticle = root.gameObject.AddComponent<CrossbowReticle>();
            reticle.Configure(balance, theme, view, root, group, ticks, ring, dot, fill, reloadGroup, caption, marker, markerGroup, strokes, idle.ToArray());
        }

        private static void BuildDamagePopups(Transform hud, GameBalanceSO balance, UIThemeSO theme, Camera view)
        {
            Transform old = hud.Find("DamagePopups"); if (old != null) Object.DestroyImmediate(old.gameObject);
            RectTransform area = new GameObject("DamagePopups", typeof(RectTransform)).GetComponent<RectTransform>();
            area.SetParent(hud, false); area.anchorMin = Vector2.zero; area.anchorMax = Vector2.one; area.pivot = new Vector2(0.5f, 0.5f);
            area.offsetMin = area.offsetMax = Vector2.zero;
            TMP_Text[] labels = new TMP_Text[10];
            for (int i = 0; i < labels.Length; i++)
            {
                TMP_Text label = DynamicShopLabel("Popup_" + i, area, theme, 0f, 0f, 200f, 60f);
                RectTransform rect = label.rectTransform; rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f); rect.sizeDelta = new Vector2(200f, 60f);
                label.alignment = TextAlignmentOptions.Center; label.fontSize = 34f; label.fontStyle = FontStyles.Bold; label.raycastTarget = false;
                label.enableAutoSizing = false; label.text = string.Empty;
                labels[i] = label;
            }
            area.gameObject.AddComponent<DamagePopups>().Configure(balance, theme, view, area, labels);
        }

        private static RectTransform UiRect(string name, Transform parent, Vector2 position, Vector2 size)
        {
            RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position; rect.sizeDelta = size;
            return rect;
        }

        private static Image UiImage(string name, Transform parent, Vector2 position, Vector2 size, Color color, Sprite sprite)
        {
            Image image = UiRect(name, parent, position, size).gameObject.AddComponent<Image>();
            image.sprite = sprite; image.color = color; image.raycastTarget = false;
            return image;
        }

        private static Sprite SightSprite(string file, int size, float inner, float outer)
        {
            float c = (size - 1) * 0.5f;
            VfxTexture(file, size, (x, y) => { float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)); return d >= inner && d <= outer ? Color.white : Color.clear; }, true);
            return AssetDatabase.LoadAssetAtPath<Sprite>(VfxTextureRoot + "/" + file);
        }

        private static void AddCombatFeelStrings()
        {
            LocalizationTableSO table = AssetDatabase.LoadAssetAtPath<LocalizationTableSO>(UIBuilder.StringsPath); SerializedObject s = new SerializedObject(table); SerializedProperty e = s.FindProperty("entries");
            AddEntry(e, "combat.reloading", "Recargando…", "Reloading…");
            SetEntry(e, "combat.controls", "Clic derecho / RT: atacar (combo x3) · Ballesta: mantener apunta, soltar dispara\nQ / LB: rodar (invulnerable al inicio) · Shift en pared: impulso\nR / D-pad derecha: cambiar arma",
                "Right click / RT: attack (3-hit combo) · Crossbow: hold to aim, release to fire\nQ / LB: roll (invulnerable early) · Shift on a wall: climb dash\nR / D-pad right: cycle weapon");
            s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(table);
        }
    }

    /// <summary>Procedural 16-bit mono SFX (deterministic noise) so builds never need audio assets.</summary>
    internal static class CombatSfx
    {
        private const int Rate = 22050;

        private static float[] Buffer(float seconds) => new float[Mathf.CeilToInt(seconds * Rate)];

        /// <summary>Filtered-noise whoosh with a rising then falling cutoff.</summary>
        public static float[] Swing()
        {
            float[] s = Buffer(0.24f); System.Random rng = new System.Random(11); float lp = 0f, bp = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)s.Length, env = Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.7f)); env *= env;
                float cutoff = Mathf.Lerp(0.05f, 0.35f, Mathf.Sin(Mathf.PI * t));
                float n = (float)(rng.NextDouble() * 2.0 - 1.0); lp += cutoff * (n - lp); bp += cutoff * 0.5f * (lp - bp);
                s[i] = (lp - bp) * env * 2.2f;
            }
            return s;
        }

        /// <summary>Punchy body thud with a short noise crack.</summary>
        public static float[] Hit() => Thud(0.2f, 120f, 55f, 0.9f, 3);

        /// <summary>Heavier crunch plus a bright ring for kills and finishers.</summary>
        public static float[] Heavy()
        {
            float[] s = Thud(0.38f, 95f, 40f, 1.3f, 5); float phase = 0f;
            for (int i = 0; i < s.Length; i++) { float t = i / (float)Rate; phase += 2f * Mathf.PI * 1760f / Rate; s[i] += Mathf.Sin(phase) * Mathf.Exp(-t * 22f) * 0.22f; }
            return s;
        }

        /// <summary>Bolt biting into wood or stone.</summary>
        public static float[] Thunk() => Thud(0.16f, 210f, 140f, 0.7f, 7);

        /// <summary>Plucked-string twang (Karplus-Strong) with a trigger click.</summary>
        public static float[] Shot()
        {
            float[] s = Buffer(0.42f); System.Random rng = new System.Random(19); int period = Rate / 150;
            float[] line = new float[period]; for (int i = 0; i < period; i++) line[i] = (float)(rng.NextDouble() * 2.0 - 1.0);
            int index = 0;
            for (int i = 0; i < s.Length; i++)
            {
                int nextIndex = (index + 1) % period; float value = line[index];
                line[index] = 0.5f * (line[index] + line[nextIndex]) * 0.994f; index = nextIndex;
                float t = i / (float)Rate; float click = t < 0.006f ? (float)(rng.NextDouble() * 2.0 - 1.0) * (1f - t / 0.006f) : 0f;
                s[i] = value * 0.8f * Mathf.Exp(-t * 6f) + click * 0.8f;
            }
            return s;
        }

        /// <summary>Soft leather creak and catch click when raising the crossbow.</summary>
        public static float[] Aim()
        {
            float[] s = Buffer(0.2f); System.Random rng = new System.Random(23); float lp = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate; float n = (float)(rng.NextDouble() * 2.0 - 1.0); lp += 0.08f * (n - lp);
                float creak = lp * (0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 38f * t)) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.16f)) * 1.8f;
                float click = t > 0.15f && t < 0.156f ? n * 0.7f : 0f;
                s[i] = creak + click;
            }
            return s;
        }

        /// <summary>Perfect-dodge shimmer: a rising bell sweep with tremolo.</summary>
        public static float[] Evade()
        {
            float[] s = Buffer(0.42f); float phase = 0f, phase2 = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate, p = t / 0.42f; float hz = Mathf.Lerp(520f, 1760f, Mathf.Sqrt(p));
                phase += 2f * Mathf.PI * hz / Rate; phase2 += 2f * Mathf.PI * hz * 1.5f / Rate;
                float env = Mathf.Sin(Mathf.PI * Mathf.Min(1f, p * 3f)) * (1f - p);
                s[i] = (Mathf.Sin(phase) + 0.45f * Mathf.Sin(phase2)) * env * (0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * 18f * t));
            }
            return s;
        }

        /// <summary>Anvil strike: bright inharmonic metal partials over a short thud.</summary>
        public static float[] Anvil()
        {
            float[] s = Thud(0.7f, 180f, 120f, 0.5f, 53); float[] hz = { 1180f, 2730f, 4110f, 5320f }; float[] decay = { 5f, 7f, 10f, 14f };
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate; float ring = 0f;
                for (int k = 0; k < hz.Length; k++) ring += Mathf.Sin(2f * Mathf.PI * hz[k] * t) * Mathf.Exp(-t * decay[k]) / (k + 1);
                s[i] += ring * 0.9f;
            }
            return s;
        }

        /// <summary>Soft snow/gravel crunch footstep.</summary>
        public static float[] Step()
        {
            float[] s = Buffer(0.11f); System.Random rng = new System.Random(37); float lp = 0f, phase = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate; float n = (float)(rng.NextDouble() * 2.0 - 1.0); lp += 0.35f * (n - lp);
                float grain = rng.NextDouble() < 0.08 ? n : 0f; phase += 2f * Mathf.PI * 85f / Rate; // crunchy grains on a dull thump
                s[i] = (lp * 0.8f + grain * 0.6f) * Mathf.Exp(-t * 38f) + Mathf.Sin(phase) * Mathf.Exp(-t * 45f) * 0.7f;
            }
            return s;
        }

        /// <summary>A body punching into deep snow: soft low whump plus a long powdery settle.</summary>
        public static float[] SnowThump()
        {
            float[] s = Buffer(0.62f); System.Random rng = new System.Random(89); float lp = 0f, lp2 = 0f, phase = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate, n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += 0.09f * (n - lp); lp2 += 0.42f * (n - lp2); phase += 2f * Mathf.PI * Mathf.Lerp(92f, 48f, Mathf.Clamp01(t * 6f)) / Rate;
                float grains = rng.NextDouble() < Mathf.Exp(-t * 7f) * 0.1f ? n * 0.5f : 0f;
                s[i] = Mathf.Sin(phase) * Mathf.Exp(-t * 19f) * 0.95f + lp * 2.4f * Mathf.Exp(-t * 11f) + lp2 * 0.32f * Mathf.Exp(-t * 6f) + grains;
            }
            return s;
        }

        /// <summary>Crashing through a canopy: leafy rustle with sharp branch snaps.</summary>
        public static float[] LeafCrash()
        {
            float[] s = Buffer(0.72f); System.Random rng = new System.Random(143); float hp = 0f, lp = 0f, snap = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate, n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += 0.5f * (n - lp); hp = n - lp;
                float rustle = (0.55f + 0.45f * Mathf.Sin(t * 2f * Mathf.PI * (17f + 9f * t))) * Mathf.Exp(-t * 5f);
                if (rng.NextDouble() < 0.0016f * Mathf.Exp(-t * 3f)) snap = 1f;
                snap *= 0.985f;
                s[i] = hp * rustle * 0.6f + lp * rustle * 0.35f + n * snap * 0.9f;
            }
            return s;
        }

        /// <summary>Seamless snow scrape: hissing filtered noise with crunchy grains, crossfaded onto itself so it loops.</summary>
        public static float[] SlideLoop()
        {
            float[] s = Buffer(1.6f); System.Random rng = new System.Random(211); float lp = 0f, hp = 0f, rumble = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate; float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += 0.32f * (n - lp); hp = lp - (rumble += 0.03f * (lp - rumble));
                float flutter = 0.72f + 0.2f * Mathf.Sin(t * 2f * Mathf.PI * 5f) + 0.08f * Mathf.Sin(t * 2f * Mathf.PI * 13f);
                float grain = rng.NextDouble() < 0.012 ? n * 1.1f : 0f;
                s[i] = (hp * 0.75f + rumble * 0.9f) * flutter + grain;
            }
            int fade = Rate / 5; float[] loop = new float[s.Length - fade];
            for (int i = 0; i < loop.Length; i++) loop[i] = s[i];
            for (int i = 0; i < fade; i++) { float a = i / (float)fade; loop[i] = s[i] * a + s[loop.Length + i] * (1f - a); }
            return loop;
        }

        /// <summary>Heavy landing: low body thump plus scattered debris.</summary>
        public static float[] Land()
        {
            float[] s = Thud(0.34f, 85f, 38f, 1.2f, 41); System.Random rng = new System.Random(43);
            for (int k = 0; k < 6; k++) AddClick(s, rng, 0.03f + k * 0.035f, 300f + k * 60f, 0.25f);
            return s;
        }

        /// <summary>One heavy exhausted breath: hoarse inhale then a longer exhale.</summary>
        public static float[] Pant()
        {
            float[] s = Buffer(0.62f); System.Random rng = new System.Random(47); float lp = 0f, bp = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate; float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += 0.22f * (n - lp); bp += 0.08f * (lp - bp); float voice = lp - bp; // breathy band around 1 kHz
                float inhale = t < 0.2f ? Mathf.Sin(Mathf.PI * t / 0.2f) * 0.6f : 0f;
                float exhale = t > 0.24f ? Mathf.Sin(Mathf.PI * Mathf.Clamp01((t - 0.24f) / 0.36f)) : 0f;
                s[i] = voice * (inhale + exhale) * 2.2f;
            }
            return s;
        }

        /// <summary>Ratchet crank: a train of metallic clicks.</summary>
        public static float[] Crank()
        {
            float[] s = Buffer(0.62f); System.Random rng = new System.Random(29);
            for (int k = 0; k < 7; k++) AddClick(s, rng, 0.03f + k * 0.08f, 2300f + k * 40f, 0.5f);
            return s;
        }

        /// <summary>Bolt seated: two firm clacks.</summary>
        public static float[] Loaded()
        {
            float[] s = Buffer(0.18f); System.Random rng = new System.Random(31);
            AddClick(s, rng, 0.0f, 900f, 0.9f); AddClick(s, rng, 0.06f, 1400f, 0.6f);
            return s;
        }

        /// <summary>Axe biting into a trunk: a hollow woody knock with a short splintering crackle.</summary>
        public static float[] Chop()
        {
            float[] s = Thud(0.3f, 230f, 120f, 1.05f, 61); System.Random rng = new System.Random(67); float bp = 0f, lp = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate; float n = (float)(rng.NextDouble() * 2.0 - 1.0); lp += 0.45f * (n - lp); bp += 0.2f * (lp - bp);
                float knock = Mathf.Sin(2f * Mathf.PI * 410f * t) * Mathf.Exp(-t * 38f) * 0.55f;
                float crackle = (lp - bp) * Mathf.Exp(-t * 24f) * (t > 0.012f ? 1.1f : 0.4f);
                s[i] += knock + crackle;
            }
            return s;
        }

        /// <summary>Pickaxe on rock: a dull strike under a bright metallic clink.</summary>
        public static float[] Pick()
        {
            float[] s = Thud(0.34f, 180f, 110f, 0.7f, 71); float[] hz = { 1960f, 3170f, 4480f }; float[] decay = { 14f, 20f, 30f };
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate; float ring = 0f;
                for (int k = 0; k < hz.Length; k++) ring += Mathf.Sin(2f * Mathf.PI * hz[k] * t) * Mathf.Exp(-t * decay[k]) / (k + 1);
                s[i] += ring * 0.55f;
            }
            return s;
        }

        private static float[] Thud(float seconds, float startHz, float endHz, float gain, int seed)
        {
            float[] s = Buffer(seconds); System.Random rng = new System.Random(seed); float phase = 0f, lp = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate; float hz = Mathf.Lerp(endHz, startHz, Mathf.Exp(-t * 30f)); phase += 2f * Mathf.PI * hz / Rate;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0); lp += 0.25f * (n - lp);
                s[i] = (Mathf.Sin(phase) * Mathf.Exp(-t * 16f) + lp * Mathf.Exp(-t * 55f) * 1.4f) * gain;
            }
            return s;
        }

        private static void AddClick(float[] s, System.Random rng, float at, float ringHz, float gain)
        {
            int start = Mathf.FloorToInt(at * Rate), length = Mathf.Min(s.Length - start, Rate / 20); float phase = 0f;
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)Rate; phase += 2f * Mathf.PI * ringHz / Rate;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                s[start + i] += (n * Mathf.Exp(-t * 400f) + Mathf.Sin(phase) * Mathf.Exp(-t * 90f) * 0.6f) * gain;
            }
        }

        /// <summary>Writes a normalised 16-bit mono PCM WAV.</summary>
        public static void WriteWav(string path, float[] samples)
        {
            float peak = 0.0001f; for (int i = 0; i < samples.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(samples[i]));
            float scale = 0.89f / peak;
            using (BinaryWriter writer = new BinaryWriter(File.Open(path, FileMode.Create)))
            {
                int bytes = samples.Length * 2;
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); writer.Write(36 + bytes); writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
                writer.Write(16); writer.Write((short)1); writer.Write((short)1); writer.Write(Rate); writer.Write(Rate * 2); writer.Write((short)2); writer.Write((short)16);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("data")); writer.Write(bytes);
                for (int i = 0; i < samples.Length; i++) writer.Write((short)(Mathf.Clamp(samples[i] * scale, -1f, 1f) * 32000f));
            }
        }
    }
}
