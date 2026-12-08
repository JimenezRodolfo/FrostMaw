using System.Collections.Generic;
using System.IO;
using Abyss.Core;
using Abyss.EditorTools.World;
using Abyss.Player;
using Abyss.Systems;
using Abyss.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Abyss.EditorTools
{
    public static partial class BatchSceneBuilder
    {
        private static readonly (string npc, string anchor)[] NpcObjectives =
        { ("elder", ObjectiveCompass.ElderId), ("merchant", ObjectiveCompass.MerchantId), ("smith", ObjectiveCompass.SmithId), ("tailor", ObjectiveCompass.TailorId) };
        private const string DropMaterialFolder = Constants.ProjectRoot + "/Materials/Drops/";

        /// <summary>Frontier pass (runs last): open-sky day/night, objective compass, glass notification cards, villager
        /// objective anchors, special resource rocks, shop-only water under the open sky, floating creature drops, break
        /// particles and the held axes. Idempotent.</summary>
        private static void BuildFrontier(GameObject generated, UIThemeSO theme, GameBalanceSO balance)
        {
            AddFrontierStrings();
            DayNightCycle clock = generated.GetComponent<DayNightCycle>();
            if (clock == null) clock = generated.AddComponent<DayNightCycle>();
            clock.Configure(balance);
            Transform player = generated.GetComponentInChildren<ThirdPersonClimbController>(true).transform;
            Transform rig = generated.GetComponentInChildren<UIManager>(true).transform;
            BuildCompass(generated, rig, player, theme, balance);
            BuildToastCards(rig, theme);
            foreach ((string npc, string anchor) in NpcObjectives)
            {
                Transform villager = FindDeep(generated.transform, "NPC_" + npc);
                if (villager == null) continue;
                ObjectiveAnchor marker = villager.GetComponent<ObjectiveAnchor>();
                if (marker == null) marker = villager.gameObject.AddComponent<ObjectiveAnchor>();
                marker.Configure(anchor);
            }
            RestyleResourceNodes(generated, balance);
            BuildFloatingDrops(generated, theme, balance);
            BuildResourceBreakFx(generated);
            BuildHeldAxes(player, balance);
        }

        // ------------------------------------------------------------------------------------------- compass
        private static void BuildCompass(GameObject generated, Transform rig, Transform player, UIThemeSO theme, GameBalanceSO balance)
        {
            Transform hud = rig.Find("HUD/SafeArea");
            Transform old = hud.Find("Compass"); if (old != null) Object.DestroyImmediate(old.gameObject);
            const float size = 164f, letterRadius = 55f, tickRadius = 72f, markerRadius = 64f;
            RectTransform compass = new GameObject("Compass", typeof(RectTransform)).GetComponent<RectTransform>();
            compass.SetParent(hud, false);
            Pin(compass, BottomRight, -24f, 126f, size, size); // above the weapon card
            Color face = theme.Panel; face.a = 0.86f;
            Color rim = theme.MutedText; rim.a = 0.7f;
            Glyph("Face", compass, "disc", face, Middle, 0f, 0f, size);
            Glyph("Rim", compass, "ring", rim, Middle, 0f, 0f, size);
            RectTransform dial = new GameObject("Dial", typeof(RectTransform)).GetComponent<RectTransform>();
            dial.SetParent(compass, false); Pin(dial, Middle, 0f, 0f, size, size);
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f * Mathf.Deg2Rad;
                GameObject tick = new GameObject("Tick" + i, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                tick.transform.SetParent(dial, false);
                Image img = tick.GetComponent<Image>(); img.sprite = UIGlassAssets.Solid; img.raycastTarget = false; img.color = rim;
                Pin(img.rectTransform, Middle, Mathf.Sin(a) * tickRadius, Mathf.Cos(a) * tickRadius, 3f, i % 2 == 0 ? 11f : 6f);
                img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -i * 45f);
            }
            string[] keys = { "compass.n", "compass.e", "compass.s", "compass.w" };
            RectTransform[] letters = new RectTransform[keys.Length];
            for (int i = 0; i < keys.Length; i++)
            {
                float a = i * 90f * Mathf.Deg2Rad;
                TMP_Text letter = UIBuilder.CreateLabel("Letter" + i, dial, theme, keys[i]);
                Pin(letter.rectTransform, Middle, Mathf.Sin(a) * letterRadius, Mathf.Cos(a) * letterRadius, 34f, 28f);
                GlassLabel(letter.transform, i == 0 ? 21f : 17f, i == 0 ? theme.Warning : theme.Text, TextAlignmentOptions.Center, FontStyles.Bold);
                letters[i] = letter.rectTransform;
            }
            RectTransform pivot = new GameObject("MarkerPivot", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            pivot.SetParent(compass, false); Pin(pivot, Middle, 0f, 0f, size, size);
            CanvasGroup markerGroup = pivot.GetComponent<CanvasGroup>(); markerGroup.alpha = 0f; markerGroup.blocksRaycasts = false; markerGroup.interactable = false;
            Glyph("DiamondShadow", pivot, "diamond", new Color(0f, 0f, 0f, 0.55f), Middle, 0f, markerRadius - 1.5f, 27f);
            Glyph("Diamond", pivot, "diamond", theme.Trail, Middle, 0f, markerRadius, 23f);
            Glyph("Heading", compass, "needle", theme.Accent, Middle, 0f, size * 0.5f + 6f, 18f); // the way the camera looks
            TMP_Text distance = UIBuilder.CreateLabel("Distance", compass, theme, string.Empty);
            Pin(distance.rectTransform, Middle, 0f, 4f, 104f, 40f);
            GlassLabel(distance.transform, 17f, theme.Text, TextAlignmentOptions.Center, FontStyles.Bold, true);
            TMP_Text hint = UIBuilder.CreateLabel("Hint", compass, theme, "compass.hint");
            Pin(hint.rectTransform, Middle, 0f, -28f, 104f, 20f);
            GlassLabel(hint.transform, 12f, theme.MutedText, TextAlignmentOptions.Center);
            ObjectiveCompass logic = compass.gameObject.AddComponent<ObjectiveCompass>();
            logic.Configure(balance, player.parent.GetComponentInChildren<Camera>(true).transform, player, dial, pivot, markerGroup, distance,
                generated.GetComponent<CampaignController>(), generated.GetComponent<ExpeditionController>());
            logic.ConfigureUprights(letters);
            Transform overlays = rig.Find("Overlays/SafeArea");
            for (int i = 0; i < 3; i++) // pickup cards move up to clear the compass
                if (overlays.Find("Pickup" + i) is RectTransform pickup) Place(pickup, 1250f, -550f - i * 75f, 600f, 65f);
        }

        // ------------------------------------------------------------------------------------------- notifications
        private static void BuildToastCards(Transform rig, UIThemeSO theme)
        {
            RectTransform queue = rig.Find("Overlays/SafeArea/ToastQueue") as RectTransform;
            ToastQueue toasts = queue != null ? queue.GetComponent<ToastQueue>() : null;
            if (toasts == null) return;
            VerticalLayoutGroup layout = queue.GetComponent<VerticalLayoutGroup>(); if (layout != null) Object.DestroyImmediate(layout);
            for (int i = queue.childCount - 1; i >= 0; i--) Object.DestroyImmediate(queue.GetChild(i).gameObject);
            const float width = 520f, height = 56f, gap = 8f;
            Pin(queue, TopRight, -70f, -240f, width, 3f * (height + gap)); // right side, below the quest card
            TMP_Text[] labels = new TMP_Text[3]; CanvasGroup[] groups = new CanvasGroup[3]; Image[] icons = new Image[3];
            for (int i = 0; i < labels.Length; i++)
            {
                Image card = GlassCard("Toast" + i, queue, theme, UIStyle.Role.Panel, TopRight, 0f, -i * (height + gap), width, height);
                groups[i] = card.gameObject.AddComponent<CanvasGroup>(); groups[i].alpha = 0f; groups[i].blocksRaycasts = false; groups[i].interactable = false;
                icons[i] = Glyph("Icon", card.transform, "warning", theme.Warning, MiddleLeft, 14f, 0f, 30f);
                labels[i] = UIBuilder.CreateLabel("Label", card.transform, theme, string.Empty);
                Pin(labels[i].rectTransform, MiddleLeft, 56f, 0f, width - 70f, height - 6f);
                GlassLabel(labels[i].transform, 16f, theme.Text, TextAlignmentOptions.MidlineLeft, FontStyles.Bold, true);
            }
            toasts.Configure(labels, groups, theme);
            toasts.ConfigureIcons(icons, UIGlassAssets.Glyph("warning"), UIGlassAssets.Glyph("spark"), theme.Warning, theme.Trail);
        }

        // ------------------------------------------------------------------------------------------- resources
        /// <summary>Greybox deposits (shaft ledges, camp relics) get their special rock models; springs under the open sky
        /// go away (water up there comes from the merchant).</summary>
        private static void RestyleResourceNodes(GameObject generated, GameBalanceSO balance)
        {
            Material lowPoly = AssetDatabase.LoadAssetAtPath<Material>(WorldMaterialFolder + "Prop_LowPoly.mat");
            Material foliage = AssetDatabase.LoadAssetAtPath<Material>(WorldMaterialFolder + "Prop_Foliage.mat");
            foreach (ExtractableNode node in generated.GetComponentsInChildren<ExtractableNode>(true))
            {
                ResourceNodeSO data = node.Definition;
                if (data == null || data.FloatingDrop) continue;
                if (data.name == "water" && node.transform.position.y > balance.SurfaceBottomY) { node.gameObject.SetActive(false); continue; }
                if (node.name.StartsWith("Node_", System.StringComparison.Ordinal)) continue; // crater deposits already use the rock kit
                string meshId = ResourceRocks.MeshFor(data.name);
                MeshFilter filter = node.GetComponent<MeshFilter>(); MeshRenderer renderer = node.GetComponent<MeshRenderer>();
                if (meshId == null || filter == null || renderer == null || lowPoly == null) continue;
                Bounds old = filter.sharedMesh != null ? filter.sharedMesh.bounds : new Bounds(Vector3.zero, Vector3.one);
                float ground = node.transform.TransformPoint(new Vector3(old.center.x, old.min.y, old.center.z)).y;
                Mesh mesh = MeshyDeposits.Resolve(meshId, out float scale);
                filter.sharedMesh = mesh;
                renderer.sharedMaterial = AbyssWorldGenerator.TwoSided(meshId) ? foliage : lowPoly;
                renderer.shadowCastingMode = ShadowCastingMode.On;
                Vector3 p = node.transform.position; p.y = ground;
                float yaw = Mathf.Abs(p.x * 13.1f + p.z * 7.3f) % 360f;
                node.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, yaw, 0f));
                node.transform.localScale = Vector3.one * scale;
                Collider shape = node.GetComponent<Collider>();
                if (shape is BoxCollider box) { box.center = mesh.bounds.center; box.size = Vector3.Max(mesh.bounds.size, Vector3.one * 0.5f); }
                else if (shape is SphereCollider sphere) { sphere.center = mesh.bounds.center; sphere.radius = Mathf.Max(0.5f, mesh.bounds.extents.magnitude * 0.75f); }
                else if (shape is CapsuleCollider capsule) { capsule.center = mesh.bounds.center; capsule.radius = Mathf.Max(0.4f, mesh.bounds.extents.x); capsule.height = Mathf.Max(1f, mesh.bounds.size.y); }
            }
        }

        /// <summary>Creature loot floats over the body as a spinning pixel sprite with a rarity glow; walking through picks it up.</summary>
        private static void BuildFloatingDrops(GameObject generated, UIThemeSO theme, GameBalanceSO balance)
        {
            Material glowMaterial = ParticleMaterial("DropGlow", VfxTexture("drop_glow.png", 32, GlowPixel), true);
            Mesh quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            foreach (ExtractableNode node in generated.GetComponentsInChildren<ExtractableNode>(true))
            {
                if (!node.IsFloatingDrop || node.Definition.Drop == null) continue;
                Transform t = node.transform;
                foreach (string child in new[] { "DropSpinner", "DropGlow" }) { Transform stale = t.Find(child); if (stale != null) Object.DestroyImmediate(stale.gameObject); }
                float parentScale = t.parent != null ? Mathf.Max(0.01f, t.parent.lossyScale.x) : 1f;
                t.localScale = Vector3.one / parentScale; t.localRotation = Quaternion.identity;
                Collider shape = node.GetComponent<Collider>();
                shape.isTrigger = true;
                if (shape is BoxCollider box) { box.center = Vector3.up * balance.DropHoverHeight; box.size = Vector3.one * 0.7f; }
                Transform spinner = new GameObject("DropSpinner").transform;
                spinner.SetParent(t, false); spinner.localPosition = Vector3.up * balance.DropHoverHeight;
                GameObject sprite = new GameObject("DropSprite", typeof(MeshFilter), typeof(MeshRenderer));
                sprite.transform.SetParent(spinner, false); sprite.transform.localScale = Vector3.one * 0.6f;
                sprite.GetComponent<MeshFilter>().sharedMesh = quad;
                MeshRenderer spriteRenderer = sprite.GetComponent<MeshRenderer>();
                spriteRenderer.sharedMaterial = DropMaterial(node.Definition.Drop); spriteRenderer.shadowCastingMode = ShadowCastingMode.Off;
                GameObject glow = new GameObject("DropGlow", typeof(MeshFilter), typeof(MeshRenderer));
                glow.transform.SetParent(t, false); glow.transform.localPosition = spinner.localPosition;
                glow.GetComponent<MeshFilter>().sharedMesh = quad;
                MeshRenderer glowRenderer = glow.GetComponent<MeshRenderer>();
                glowRenderer.sharedMaterial = glowMaterial; glowRenderer.shadowCastingMode = ShadowCastingMode.Off; glowRenderer.receiveShadows = false;
                sprite.layer = glow.layer = node.gameObject.layer;
                FloatingDropVisual visual = node.GetComponent<FloatingDropVisual>();
                if (visual == null) visual = node.gameObject.AddComponent<FloatingDropVisual>();
                visual.Configure(balance, spriteRenderer, spinner, glowRenderer, RarityColor(theme, node.Definition.Rarity));
                node.Configure(node.Definition, spriteRenderer);
                MeshRenderer cube = node.GetComponent<MeshRenderer>(); if (cube != null) Object.DestroyImmediate(cube);
                MeshFilter cubeMesh = node.GetComponent<MeshFilter>(); if (cubeMesh != null) Object.DestroyImmediate(cubeMesh);
            }
        }

        private static Color RarityColor(UIThemeSO theme, int rarity)
        {
            Color c = rarity <= 0 ? theme.Text : rarity == 1 ? theme.LayerAccent(2) : rarity == 2 ? theme.Accent : rarity == 3 ? theme.LayerAccent(4) : theme.Trail;
            c.a = 0.85f;
            return c;
        }

        private static Color GlowPixel(int x, int y)
        {
            float d = Vector2.Distance(new Vector2(x, y), new Vector2(15.5f, 15.5f)) / 15.5f;
            float a = Mathf.Clamp01(1f - d); a *= a;
            return new Color(1f, 1f, 1f, a);
        }

        /// <summary>Double-sided, alpha-clipped unlit material showing an item's pixel icon.</summary>
        private static Material DropMaterial(ItemDataSO item)
        {
            Directory.CreateDirectory(DropMaterialFolder);
            string path = DropMaterialFolder + "Drop_" + item.ItemId + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) { material = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(material, path); }
            material.SetTexture("_BaseMap", item.Icon != null ? item.Icon.texture : Texture2D.whiteTexture);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_AlphaClip", 1f); material.SetFloat("_Cutoff", 0.5f); material.EnableKeyword("_ALPHATEST_ON");
            material.SetFloat("_Cull", (float)CullMode.Off); material.renderQueue = (int)RenderQueue.AlphaTest;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void BuildResourceBreakFx(GameObject generated)
        {
            Transform old = generated.transform.Find("ResourceBreakFx"); if (old != null) Object.DestroyImmediate(old.gameObject);
            GameObject fx = new GameObject("ResourceBreakFx"); fx.transform.SetParent(generated.transform, false);
            Material chips = ParticleMaterial("ResourceChips", VfxTexture("chip.png", 4, (x, y) => Color.white), false);
            ParticleSystem burst = Particles("Chips", fx.transform, chips, 0.6f, 1.2f, 0f, 0f, 0.12f, 1.6f, 0f, false, 600);
            fx.AddComponent<ResourceBreakFx>().Configure(burst, new Color(0.56f, 0.57f, 0.62f), new Color(0.55f, 0.38f, 0.2f), new Color(0.38f, 0.62f, 0.3f));
        }

        // ------------------------------------------------------------------------------------------- held axes
        /// <summary>Axe models on the tool holder bound into HeldToolVisuals: the Meshy axes when imported (normalized like the
        /// pickaxe: grip origin, haft +Z, bit leading the swing), else procedural ones aligned with the fitted pickaxe.</summary>
        private static void BuildHeldAxes(Transform player, GameBalanceSO balance)
        {
            HeldToolVisuals held = player.GetComponent<HeldToolVisuals>();
            Transform holder = FindDeep(player, "ToolHolder");
            Material material = AssetDatabase.LoadAssetAtPath<Material>(WorldMaterialFolder + "Prop_LowPoly.mat");
            if (held == null || holder == null || material == null) return;
            Transform pickaxe = holder.Find("item_pickaxe_intact");
            Vector3 grip = Vector3.zero, up = Vector3.up, forward = Vector3.forward; float length = ResourceRocks.HeldAxeLength;
            if (pickaxe != null) ToolFrame(pickaxe, holder, ref grip, ref up, ref forward, ref length);
            SerializedObject so = new SerializedObject(held);
            SerializedProperty bindings = so.FindProperty("bindings");
            foreach (string id in SOGenerators.AxeIds)
            {
                ItemDataSO data = LoadItem(id);
                if (data == null) continue;
                for (int i = bindings.arraySize - 1; i >= 0; i--)
                    if (bindings.GetArrayElementAtIndex(i).FindPropertyRelative("definition").objectReferenceValue == data) bindings.DeleteArrayElementAtIndex(i);
                GameObject intact, worn;
                if (AssetDatabase.LoadAssetAtPath<GameObject>(ItemModelRoot + "/item_" + id + ".fbx") != null)
                {
                    foreach (string suffix in new[] { "_intact", "_worn" }) { Transform stale = holder.Find("item_" + id + suffix); if (stale != null) Object.DestroyImmediate(stale.gameObject); }
                    string texture = ItemModelRoot + "/item_" + id + "_base_color.png";
                    intact = HeldModel(id, holder, EnsureTexturedMaterial(ItemModelRoot + "/item_" + id + ".mat", texture, Color.white), "_intact");
                    worn = HeldModel(id, holder, EnsureTexturedMaterial(ItemModelRoot + "/item_" + id + "_worn.mat", texture, balance.ArmorWornTint), "_worn");
                }
                else
                {
                    string mesh = id == "axe" ? "held_axe" : "held_axe_improvised";
                    intact = AxeModel("item_" + id + "_intact", mesh, holder, material, grip, up, forward, length);
                    worn = AxeModel("item_" + id + "_worn", mesh + "_worn", holder, material, grip, up, forward, length);
                }
                int index = bindings.arraySize++;
                SerializedProperty binding = bindings.GetArrayElementAtIndex(index);
                binding.FindPropertyRelative("definition").objectReferenceValue = data;
                binding.FindPropertyRelative("intact").objectReferenceValue = intact;
                binding.FindPropertyRelative("worn").objectReferenceValue = worn;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject AxeModel(string name, string meshId, Transform holder, Material material, Vector3 grip, Vector3 up, Vector3 forward, float length)
        {
            Transform stale = holder.Find(name); if (stale != null) Object.DestroyImmediate(stale.gameObject);
            GameObject model = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            model.transform.SetParent(holder, false);
            model.transform.localPosition = grip;
            model.transform.localRotation = Quaternion.LookRotation(forward, up);
            model.transform.localScale = Vector3.one * (length / ResourceRocks.HeldAxeLength);
            model.GetComponent<MeshFilter>().sharedMesh = ProceduralMeshes.Get(meshId);
            MeshRenderer renderer = model.GetComponent<MeshRenderer>(); renderer.sharedMaterial = material;
            model.layer = Constants.PlayerLayer;
            model.SetActive(false);
            return model;
        }

        /// <summary>Haft frame of a fitted tool in holder space: grip end, haft direction (toward the head), head direction and length.</summary>
        private static void ToolFrame(Transform tool, Transform holder, ref Vector3 grip, ref Vector3 up, ref Vector3 forward, ref float length)
        {
            List<Vector3> points = new List<Vector3>();
            foreach (MeshFilter mf in tool.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                foreach (Vector3 v in mf.sharedMesh.vertices) points.Add(holder.InverseTransformPoint(mf.transform.TransformPoint(v)));
            }
            if (points.Count < 8) return;
            Bounds b = new Bounds(points[0], Vector3.zero);
            foreach (Vector3 p in points) b.Encapsulate(p);
            int axis = b.size.x >= b.size.y && b.size.x >= b.size.z ? 0 : b.size.y >= b.size.z ? 1 : 2;
            int sideA = (axis + 1) % 3, sideB = (axis + 2) % 3;
            float mid = b.center[axis];
            Bounds low = new Bounds(b.center, Vector3.zero), high = new Bounds(b.center, Vector3.zero);
            foreach (Vector3 p in points) if (p[axis] < mid) low.Encapsulate(p); else high.Encapsulate(p);
            bool headHigh = Mathf.Max(high.size[sideA], high.size[sideB]) >= Mathf.Max(low.size[sideA], low.size[sideB]);
            Bounds head = headHigh ? high : low;
            Vector3 axisDir = Vector3.zero; axisDir[axis] = headHigh ? 1f : -1f;
            int across = head.size[sideA] >= head.size[sideB] ? sideA : sideB;
            Vector3 acrossDir = Vector3.zero; acrossDir[across] = (head.max[across] - b.center[across]) >= (b.center[across] - head.min[across]) ? 1f : -1f;
            grip = b.center; grip[axis] = headHigh ? b.min[axis] : b.max[axis];
            up = axisDir; forward = acrossDir; length = b.size[axis];
        }

        // ------------------------------------------------------------------------------------------- strings
        private static void AddFrontierStrings()
        {
            LocalizationTableSO table = AssetDatabase.LoadAssetAtPath<LocalizationTableSO>(UIBuilder.StringsPath);
            SerializedObject s = new SerializedObject(table); SerializedProperty e = s.FindProperty("entries");
            SetEntry(e, "survival.chop", "[E] Talar (mantén)", "[E] Chop (hold)");
            SetEntry(e, "survival.need_pickaxe", "Necesitas un pico para minar esto.", "You need a pickaxe to mine this.");
            SetEntry(e, "survival.need_knife", "Necesitas un cuchillo para esto.", "You need a knife for this.");
            SetEntry(e, "survival.need_axe", "Necesitas un hacha para talar este árbol.", "You need an axe to chop this tree.");
            SetEntry(e, "survival.tool_weak", "Tu herramienta no es lo bastante buena: consigue una mejor.", "Your tool is not good enough: get a better one.");
            SetEntry(e, "compass.n", "N", "N"); SetEntry(e, "compass.e", "E", "E"); SetEntry(e, "compass.s", "S", "S"); SetEntry(e, "compass.w", "O", "W");
            SetEntry(e, "compass.distance", "{0:0} m", "{0:0} m");
            SetEntry(e, "compass.distance_up", "{0:0} m\n<size=70%>arriba</size>", "{0:0} m\n<size=70%>above</size>");
            SetEntry(e, "compass.distance_down", "{0:0} m\n<size=70%>abajo</size>", "{0:0} m\n<size=70%>below</size>");
            SetEntry(e, "compass.hint", "[V] Objetivo", "[V] Objective");
            SetEntry(e, "item.improvised_axe", "Hacha improvisada", "Improvised Axe");
            SetEntry(e, "description.improvised_axe", "Cuarzo atado a un mango. Tala pinos y árboles pequeños.", "Quartz lashed to a haft. Fells pines and small trees.");
            SetEntry(e, "item.axe", "Hacha", "Axe");
            SetEntry(e, "description.axe", "Hacha de leñador forjada. Tala pinos helados y árboles gigantes.", "A forged woodcutter's axe. Fells frozen pines and jungle giants.");
            SetEntry(e, "recipe.improvised_axe", "Hacha improvisada", "Improvised Axe");
            SetEntry(e, "recipe.axe", "Hacha", "Axe");
            s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(table);
        }
    }
}
