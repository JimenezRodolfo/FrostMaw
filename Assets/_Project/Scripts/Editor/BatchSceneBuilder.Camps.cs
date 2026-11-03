using Abyss.Core;
using Abyss.Player;
using Abyss.Systems;
using Abyss.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
namespace Abyss.EditorTools
{
    public static partial class BatchSceneBuilder
    {
        private const string CampModelRoot = Constants.ProjectRoot + "/Models/Camps";
        private const int CampGroundMask = (1 << Constants.GroundLayer) | (1 << Constants.ClimbableLayer) | (1 << Constants.DefaultLayer);

        /// <summary>Camp kit (Batch 9, Meshy): stone campfire with tripod, supply chest, lean-to windbreak and explorer tent
        /// (no rope post or fixed rope: the user removed them). The fire (particles + warm light) only burns once the camp is founded.
        /// Props are laid out around the fire with their backs to the wall and snapped to the ledge; a prop with no ground
        /// under it is skipped rather than left floating.</summary>
        private static void BuildCampSite(Transform parent, CampDefinitionSO data, UIThemeSO theme)
        {
            GameObject site = new GameObject(data.CampId); site.transform.SetParent(parent, false); site.transform.position = data.Position;
            ConfigureCampModels();
            Physics.SyncTransforms();
            Vector3 toEdge = data.RopeTop - data.Position; toEdge.y = 0f;
            Vector3 forward = toEdge.sqrMagnitude > 0.25f ? toEdge.normalized : Vector3.forward, right = Vector3.Cross(Vector3.up, forward);
            Vector3 firePoint = data.Position + right * 1f;
            bool flat = data.LayerId == 0; // Hub camp: the village terrain lives in the band-0 scene, but the plaza is flat at the site's height
            GameObject fireplace = CampProp(site.transform, "camp_campfire", CampModelRoot, firePoint, forward, Constants.GroundLayer, false);
            if (fireplace == null) { fireplace = new GameObject("camp_campfire"); fireplace.transform.SetParent(site.transform, false); fireplace.transform.position = firePoint; }
            BoxCollider ring = fireplace.AddComponent<BoxCollider>(); ring.center = Vector3.up * 0.15f; ring.size = new Vector3(1.7f, 0.3f, 1.7f);
            GameObject flame = BuildCampFlame(fireplace.transform);
            GameObject stash = CampProp(site.transform, "camp_stash", CampModelRoot, data.Position - right * 1.5f + forward * 0.2f, right, Constants.DefaultLayer, !flat);
            if (stash != null) { BoxCollider box = stash.AddComponent<BoxCollider>(); box.center = Vector3.up * 0.48f; box.size = new Vector3(1.1f, 0.96f, 0.73f); }
            CampProp(site.transform, "camp_windbreak", CampModelRoot, data.Position - forward * 2.6f - right * 0.8f, forward, Constants.DefaultLayer, !flat, true);
            CampProp(site.transform, "bld_tent_explorer", VillageModelRoot, data.Position - forward * 3f + right * 3.2f, (forward - right * 0.4f).normalized, Constants.DefaultLayer, !flat, true);
            CraftingStationPoint station = site.AddComponent<CraftingStationPoint>(); station.Configure(data.LayerId == 0 ? CraftingStation.City : CraftingStation.Camp);
            site.AddComponent<CampSite>().Configure(data, flame, station);
            Debug.Log("BATCH9_CAMPKIT " + data.CampId + " pieces=" + (site.transform.childCount - 1) + " at " + data.Position);
        }

        /// <summary>Places one camp model facing <paramref name="facing"/>, snapped to the ground under it. Returns null when
        /// the model is missing or (with requireGround) nothing solid lies under the spot.</summary>
        private static GameObject CampProp(Transform site, string id, string folder, Vector3 at, Vector3 facing, int layer, bool requireGround, bool meshCollider = false)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "/" + id + ".fbx");
            if (asset == null) return null;
            bool grounded = Physics.Raycast(at + Vector3.up * 1.2f, Vector3.down, out RaycastHit hit, 4.5f, CampGroundMask, QueryTriggerInteraction.Ignore); // short start: never lands on an overhang above
            if (!grounded && requireGround) return null;
            if (grounded) at.y = hit.point.y - 0.04f;
            GameObject prop = new GameObject(id); prop.transform.SetParent(site, false);
            prop.transform.SetPositionAndRotation(at, Quaternion.LookRotation(facing, Vector3.up)); prop.layer = layer; prop.isStatic = true;
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(asset, prop.transform);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.transform.localPosition = Vector3.zero;
            Material material = EnsureLitTexturedMaterial(folder + "/" + id + ".mat", folder + "/" + id + "_base_color.png");
            foreach (MeshRenderer r in prop.GetComponentsInChildren<MeshRenderer>(true))
            {
                r.sharedMaterial = material; r.gameObject.layer = layer; r.gameObject.isStatic = true;
                if (meshCollider) r.gameObject.AddComponent<MeshCollider>().sharedMesh = r.GetComponent<MeshFilter>().sharedMesh;
            }
            return prop;
        }

        /// <summary>Founded-camp fire: additive flame tongues, rising embers, soft smoke and a warm point light.</summary>
        private static GameObject BuildCampFlame(Transform fireplace)
        {
            GameObject fire = new GameObject("FoundedFire"); fire.transform.SetParent(fireplace, false); fire.transform.localPosition = Vector3.up * 0.22f;
            Material flameMat = ParticleMaterial("FX_CampFlame", VfxTexture("fx_puff.png", 16, PuffPixel), true);
            Material smokeMat = ParticleMaterial("FX_CampSmoke", VfxTexture("fx_puff.png", 16, PuffPixel), false);
            Material emberMat = ParticleMaterial("FX_Spark", VfxTexture("fx_pixel.png", 8, (x, y) => Color.white), true);
            LoopingEmitter(Particles("Flames", fire.transform, flameMat, 0.45f, 0.8f, 0.5f, 1.1f, 0.5f, -0.05f, 12f, false, 48), 26f, 0.28f,
                new Color(1f, 0.86f, 0.42f), new Color(1f, 0.42f, 0.08f), new Color(0.55f, 0.08f, 0.02f), 1f, 0.15f);
            LoopingEmitter(Particles("Embers", fire.transform, emberMat, 1.2f, 2.2f, 0.8f, 1.8f, 0.05f, -0.08f, 25f, false, 40), 7f, 0.3f,
                new Color(1f, 0.75f, 0.3f), new Color(1f, 0.4f, 0.1f), new Color(0.6f, 0.1f, 0.02f), 1f, 0.4f);
            ParticleSystem smoke = Particles("Smoke", fire.transform, smokeMat, 2.5f, 4f, 0.4f, 0.8f, 0.6f, -0.02f, 8f, false, 24);
            smoke.transform.localPosition = Vector3.up * 0.5f;
            LoopingEmitter(smoke, 4f, 0.2f, new Color(0.35f, 0.33f, 0.32f, 0.45f), new Color(0.5f, 0.5f, 0.5f, 0.3f), new Color(0.6f, 0.6f, 0.6f, 0f), 0.6f, 2.6f);
            GameObject glow = new GameObject("FireLight"); glow.transform.SetParent(fire.transform, false); glow.transform.localPosition = Vector3.up * 0.6f;
            Light light = glow.AddComponent<Light>(); light.type = LightType.Point; light.range = 9f; light.intensity = 2.6f; light.color = new Color(1f, 0.62f, 0.3f); light.shadows = LightShadows.None;
            return fire;
        }

        private static void LoopingEmitter(ParticleSystem ps, float rate, float radius, Color start, Color middle, Color end, float sizeFrom, float sizeTo)
        {
            ParticleSystem.MainModule main = ps.main; main.loop = true; main.playOnAwake = true; main.simulationSpace = ParticleSystemSimulationSpace.Local; main.prewarm = true;
            ParticleSystem.EmissionModule emission = ps.emission; emission.rateOverTime = rate;
            ParticleSystem.ShapeModule shape = ps.shape; shape.enabled = true; shape.radius = radius;
            ParticleSystem.ColorOverLifetimeModule color = ps.colorOverLifetime; color.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(start, 0f), new GradientColorKey(middle, 0.45f), new GradientColorKey(end, 1f) },
                new[] { new GradientAlphaKey(start.a, 0f), new GradientAlphaKey(middle.a, 0.45f), new GradientAlphaKey(end.a, 1f) });
            color.color = g;
            SizeCurve(ps, sizeFrom, sizeTo);
            ps.Play(true);
        }

        private static void ConfigureCampModels()
        {
            foreach (string id in new[] { "camp_campfire", "camp_stash", "camp_windbreak" })
            {
                ModelImporter importer = AssetImporter.GetAtPath(CampModelRoot + "/" + id + ".fbx") as ModelImporter;
                if (importer == null || importer.userData == "abyss-camp-v1") continue;
                importer.materialImportMode = ModelImporterMaterialImportMode.None; importer.importAnimation = false; importer.animationType = ModelImporterAnimationType.None;
                importer.importNormals = ModelImporterNormals.Import; importer.isReadable = true; importer.userData = "abyss-camp-v1";
                importer.SaveAndReimport();
            }
        }
        private static LootBag EnsureLootBag(GameBalanceSO balance, UIThemeSO theme)
        {
            string path = Constants.ProjectRoot + "/Prefabs/LootBag.prefab";
            GameObject root = new GameObject("LootBag", typeof(BoxCollider)); root.layer = Constants.InteractableLayer;
            BoxCollider shape = root.GetComponent<BoxCollider>(); shape.isTrigger = true; shape.center = Vector3.up * 0.3f; shape.size = new Vector3(0.6f, 0.6f, 0.4f);
            GameObject pack = Primitive("DroppedPack", PrimitiveType.Cube, root.transform, Vector3.up * 0.3f, new Vector3(0.6f, 0.6f, 0.4f), EnsureMaterial("DroppedPack", theme.Trail), Constants.InteractableLayer);
            Object.DestroyImmediate(pack.GetComponent<Collider>());
            LootBag bag = root.AddComponent<LootBag>(); bag.Configure(balance);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path); Object.DestroyImmediate(root); return prefab.GetComponent<LootBag>();
        }
        private static void BuildExpedition(GameObject generated, GameObject rig, Transform player, AbyssLayerManager manager, GameBalanceSO balance, UIThemeSO theme)
        {
            Transform container = new GameObject("PersistentLootBags").transform; container.SetParent(generated.transform, false);
            CampDefinitionSO[] camps = SOGenerators.LoadCamps(); BuildCampSite(generated.transform, camps[0], theme);
            ExpeditionController expedition = generated.AddComponent<ExpeditionController>();
            expedition.Configure(balance, manager, camps, player.GetComponent<InventoryComponent>(), player.GetComponent<EquipmentComponent>(), player.GetComponent<VitalsComponent>(), player.GetComponent<TemperatureComponent>(), player.GetComponent<PlayerStatsModifier>(), player.GetComponent<StaminaComponent>(), player.GetComponent<ThirdPersonClimbController>(), AssetDatabase.LoadAssetAtPath<InputActionAsset>(UIBuilder.ActionsPath), EnsureLootBag(balance, theme), container, generated.GetComponentInChildren<EquipmentChest>(true));
            BuildCampMenu(rig, expedition, balance, theme);
        }
        private static void BuildCampMenu(GameObject rig, ExpeditionController expedition, GameBalanceSO balance, UIThemeSO theme)
        {
            UIManager manager = rig.GetComponent<UIManager>(); InventoryUI inventory = rig.GetComponentInChildren<InventoryUI>(true);
            Image backdrop = UIBuilder.CreatePanel("CampBackdrop", inventory.transform.parent, theme);
            backdrop.rectTransform.anchorMin = Vector2.zero; backdrop.rectTransform.anchorMax = Vector2.one;
            backdrop.rectTransform.offsetMin = backdrop.rectTransform.offsetMax = Vector2.zero; backdrop.gameObject.SetActive(false);
            Image panel = UIBuilder.CreatePanel("CampMenu", inventory.transform.parent, theme);
            panel.rectTransform.anchorMin = panel.rectTransform.anchorMax = panel.rectTransform.pivot = Vector2.one * 0.5f;
            panel.rectTransform.anchoredPosition = Vector2.zero; panel.rectTransform.sizeDelta = new Vector2(1805f, 972f);
            panel.gameObject.AddComponent<UIFitWithinParent>().Configure((RectTransform)panel.transform.parent, new Vector2(1805f, 972f));
            CanvasGroup group = panel.gameObject.AddComponent<CanvasGroup>(); CampUI screen = panel.gameObject.AddComponent<CampUI>();
            TMP_Text title = SurvivalLabel("Title", panel.transform, theme, string.Empty, 30f, -20f, 1450f, 50f);
            Object.DestroyImmediate(title.GetComponent<UILocalizedLabel>());
            SurvivalLabel("Help", panel.transform, theme, "camp.help", 30f, -80f, 1740f, 60f);
            SurvivalLabel("BackpackTitle", panel.transform, theme, "inventory.title", 30f, -150f, 950f, 40f);
            SurvivalLabel("StashTitle", panel.transform, theme, "camp.stash", 1140f, -150f, 620f, 40f);
            CampStorageCell[] backpack = BuildCampCells(screen, panel.transform, theme, balance.InventorySlots, false);
            CampStorageCell[] stash = BuildCampCells(screen, panel.transform, theme, balance.CampStashSlots, true);
            Button save = CampButton("Save", "camp.save", 30f, panel.transform, theme), load = CampButton("Load", "camp.load", 465f, panel.transform, theme);
            Button cook = CampButton("Cook", "camp.cook", 900f, panel.transform, theme), close = CampButton("Close", "ui.close", 1335f, panel.transform, theme);
            TMP_Text[] labels = panel.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < labels.Length; i++)
            {
                Vector3 position = labels[i].transform.localPosition; position.z = -0.01f;
                labels[i].transform.localPosition = position;
            }
            screen.Configure(group, save.gameObject); screen.ConfigureCamp(expedition, manager, inventory, title, backpack, stash, save, load, cook, close, backdrop.gameObject);
            SerializedObject s = new SerializedObject(manager); SerializedProperty screens = s.FindProperty("screens"); int size = screens.arraySize; screens.arraySize++;
            screens.GetArrayElementAtIndex(size).objectReferenceValue = screen; s.ApplyModifiedPropertiesWithoutUndo(); screen.Hide();
        }
        private static Button CampButton(string name, string key, float x, Transform parent, UIThemeSO theme)
        { Button button = UIBuilder.CreateButton(name, parent, theme, key); Place((RectTransform)button.transform, x, -880f, 420f, 55f); return button; }
        private static CampStorageCell[] BuildCampCells(CampUI owner, Transform parent, UIThemeSO theme, int count, bool stash)
        {
            CampStorageCell[] result = new CampStorageCell[count]; int columns = stash ? 3 : 6;
            for (int i = 0; i < count; i++)
            {
                Button button = UIBuilder.CreateButton((stash ? "Stash_" : "Backpack_") + i, parent, theme, string.Empty);
                Place((RectTransform)button.transform, (stash ? 1140f : 30f) + (i % columns) * 180f, -215f - (i / columns) * 150f, 168f, 135f);
                TMP_Text label = button.GetComponentInChildren<TMP_Text>(); label.enableAutoSizing = true; label.fontSizeMin = 12f; label.fontSizeMax = 22f;
                UILocalizedLabel localized = label.GetComponent<UILocalizedLabel>(); if (localized != null) Object.DestroyImmediate(localized);
                result[i] = button.gameObject.AddComponent<CampStorageCell>(); result[i].Configure(owner, button, label, i, stash);
            }
            return result;
        }
        /// <summary>Adds localized camp controls and persistence feedback without replacing authored translations.</summary>
        public static void AddCampStrings()
        {
            LocalizationTableSO table = AssetDatabase.LoadAssetAtPath<LocalizationTableSO>(UIBuilder.StringsPath);
            SerializedObject s = new SerializedObject(table); SerializedProperty entries = s.FindProperty("entries");
            for (int i = 0; i < 7; i++) AddEntry(entries, "camp.name_" + i, i == 0 ? "Refugio de Escarcha" : "Campamento " + i, i == 0 ? "Frostpine Refuge" : "Camp " + i);
            AddEntry(entries, "camp.use", "[E] Fundar / abrir campamento", "[E] Found / open camp");
            AddEntry(entries, "camp.recover", "[E] Recuperar mochila", "[E] Recover backpack");
            AddEntry(entries, "camp.help", "Pulsa una pila para transferirla. El campamento guarda, permite cocinar y fija la reaparición.", "Click a stack to transfer it. Camps save, allow cooking and establish respawn.");
            AddEntry(entries, "camp.stash", "Almacén del campamento", "Camp stash"); AddEntry(entries, "camp.empty", "Vacío", "Empty");
            AddEntry(entries, "camp.stack", "{0}\n×{1} · {2:0}%", "{0}\n×{1} · {2:0}%");
            AddEntry(entries, "camp.save", "Guardar", "Save"); AddEntry(entries, "camp.load", "Cargar guardado", "Load save"); AddEntry(entries, "camp.cook", "Cocinar / fabricar", "Cook / craft");
            AddEntry(entries, "camp.transfer_failed", "Sin espacio o fuera del campamento.", "Storage full or camp out of reach.");
            AddEntry(entries, "save.saved", "Expedición guardada", "Expedition saved"); AddEntry(entries, "save.loaded", "Expedición cargada", "Expedition loaded"); AddEntry(entries, "save.failed", "No se pudo guardar o cargar la expedición.", "Unable to save or load the expedition.");
            s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(table);
        }
    }
}

