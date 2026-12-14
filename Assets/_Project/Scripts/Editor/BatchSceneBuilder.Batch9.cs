using System;
using Abyss.AI;
using Abyss.Core;
using Abyss.EditorTools.World;
using Abyss.Player;
using Abyss.Systems;
using Abyss.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using SettingsService = Abyss.UI.SettingsService;

namespace Abyss.EditorTools
{
    public static partial class BatchSceneBuilder
    {
        private static readonly Vector2 Middle = new Vector2(0.5f, 0.5f), MiddleLeft = new Vector2(0f, 0.5f);
        private static readonly string[] TestObjects = { "FrostpineSupplyChest", "PracticeDummy", "TrainingWall", "TrainingBoulder", "FixedTrainingRope" };
        private static readonly (string id, int count)[] RoamingSpecies =
        {
            ("frost_wolf", 3), ("blizzard_harrier", 3), ("crag_ram", 2), ("giant_insect", 2), ("tree_stalker", 2), ("weeping_toad", 2),
            ("moss_moth", 2), ("rock_scorpion", 2), ("dune_worm", 2), ("mineral_golem", 2), ("sonic_bat", 3), ("floral_apex", 3),
        };
        // door: 0 = the building's front (+Z after its yaw), 1 = its right gable (the Elder's lodge opens on its village end)
        private static readonly (string npc, string building, int door)[] NpcHomes =
        { ("merchant", "bld_merchant_post", 0), ("smith", "bld_forge", 0), ("tailor", "bld_tailor", 0), ("cartographer", "bld_cartographer_tower", 0), ("elder", "bld_elder_lodge", 1) };
        private const float DoorHalfWidth = 1.3f, DoorStandOff = 1.5f, WallFloor = 0.5f, WallTop = 2.4f;
        private static readonly Vector3 VillageSquare = new Vector3(0f, 0f, 22f); // plaza in front of the forge (local, before the hub offset)

        /// <summary>Rebuilds the whole chain up to the Batch 7 world, which ends with the Batch 9 pass.</summary>
        [MenuItem("Tools/Abyss/Build Batch 9 Playable")]
        public static void BuildBatch9Playable() => BuildBatch7World();

        /// <summary>Batch 9 pass on the Batch 7 world: campaign (difficulty, levels, quests), title flow, options, intro,
        /// tutorials, a clean rookie start, villagers at their buildings and the roaming wildlife pool. Idempotent.</summary>
        private static void BuildBatch9(GameObject generated, UIThemeSO theme, GameBalanceSO balance)
        {
            SOGenerators.GenerateBatch9Wildlife();
            QuestSO[] quests = SOGenerators.GenerateQuests();
            AddBatch9Strings();
            Transform player = generated.GetComponentInChildren<ThirdPersonClimbController>(true).transform;
            InventoryComponent inventory = player.GetComponent<InventoryComponent>();
            EconomyComponent economy = player.GetComponent<EconomyComponent>();
            ExpeditionController expedition = generated.GetComponent<ExpeditionController>();
            CampaignController campaign = generated.GetComponent<CampaignController>(); if (campaign == null) campaign = generated.AddComponent<CampaignController>();
            campaign.Configure(balance, economy, inventory, expedition, quests);
            CleanRookieStart(generated, player, inventory, economy);
            PlaceVillagers(generated);
            RebuildHubCamp(generated, theme);
            BuildBatch9Interface(generated, player, campaign, inventory, expedition, theme, balance);
            BuildRoamingWildlife(generated, player, balance, theme);
            BuildBatch9Audio(generated);
            BuildFrontier(generated, theme, balance);
            BuildWayfinding(generated, theme, balance);
            BuildJournalInterface(generated, theme);
            BuildPolish(generated, theme, balance);
        }

        // ------------------------------------------------------------------------------------------- clean start
        private static void CleanRookieStart(GameObject generated, Transform player, InventoryComponent inventory, EconomyComponent economy)
        {
            foreach (Transform t in generated.GetComponentsInChildren<Transform>(true))
                if (Array.IndexOf(TestObjects, t.name) >= 0) t.gameObject.SetActive(false);
            Transform resources = FindDeep(generated.transform, "SurvivalResources");
            Vector3 hub = new Vector3(0f, 0f, AbyssCrater.HubOffsetZ + 17f);
            if (resources != null)
                foreach (Transform t in resources)
                    if (t.name.StartsWith("Resource_", StringComparison.Ordinal) && (t.position - hub).sqrMagnitude < 30f * 30f) t.gameObject.SetActive(false); // infinite practice nodes
            economy.ConfigureStartingResonance(0); // Resonance now comes only from levels
            SerializedObject pack = new SerializedObject(inventory); SerializedProperty starter = pack.FindProperty("starterItems");
            (string id, int amount)[] kit = { ("improvised_pickaxe", 1), ("improvised_axe", 1), ("knife", 1), ("spear", 1), ("piton", 6), ("cooked_meat", 2), ("water", 3), ("bandage", 1) };
            starter.arraySize = 0;
            foreach ((string id, int amount) in kit)
            {
                ItemDataSO item = LoadItem(id); if (item == null) continue;
                int i = starter.arraySize++;
                starter.GetArrayElementAtIndex(i).FindPropertyRelative("item").objectReferenceValue = item;
                starter.GetArrayElementAtIndex(i).FindPropertyRelative("amount").intValue = amount;
            }
            pack.ApplyModifiedPropertiesWithoutUndo();
        }

        // every villager stands just outside its own door (measured on the building model), facing out
        private static void PlaceVillagers(GameObject generated)
        {
            foreach ((string npc, string building, int door) in NpcHomes)
            {
                Transform villager = FindDeep(generated.transform, "NPC_" + npc);
                if (villager == null || !VillagePose(building, out Vector3 pivot, out Quaternion rotation)) continue;
                Vector3 outward = rotation * (door == 0 ? Vector3.forward : Vector3.right); outward.y = 0f; outward.Normalize();
                Vector3 stand = pivot + outward * (FacadeDistance(building, pivot, rotation, outward) + DoorStandOff); stand.y = 0f;
                villager.SetPositionAndRotation(stand, Quaternion.LookRotation(-outward)); // villagers face out along local -Z (their counter)
                if (npc == "smith")
                {
                    Transform forge = FindDeep(generated.transform, "HubForge");
                    if (forge != null) forge.position = stand + Vector3.Cross(Vector3.up, outward) * 2.4f + Vector3.up * 0.3f;
                }
            }
        }

        /// <summary>Validation: every villager stands at its own door and clear of every other building; null when fine.</summary>
        public static string CheckVillagers(GameObject root)
        {
            foreach ((string npc, string building, int door) in NpcHomes)
            {
                Transform villager = FindDeep(root.transform, "NPC_" + npc);
                if (villager == null) return "villager missing: " + npc;
                if (!VillagePose(building, out Vector3 pivot, out Quaternion rotation)) return "home missing: " + building;
                Vector3 outward = rotation * (door == 0 ? Vector3.forward : Vector3.right); outward.y = 0f; outward.Normalize();
                Vector3 doorPoint = pivot + outward * FacadeDistance(building, pivot, rotation, outward);
                Vector2 at = new Vector2(villager.position.x, villager.position.z);
                float fromDoor = (at - new Vector2(doorPoint.x, doorPoint.z)).magnitude;
                if (fromDoor > DoorStandOff + 1f) return npc + " is " + fromDoor.ToString("0.0") + " m from the door of " + building;
                foreach (BuildingPlacement other in VillageLayout)
                {
                    if (other.Id == building || !VillagePose(other.Id, out Vector3 p, out _)) continue;
                    float gap = (at - new Vector2(p.x, p.z)).magnitude;
                    if (gap < other.Radius + 1f) return npc + " stands inside " + other.Id;
                }
            }
            return null;
        }

        // farthest wall point along the door direction, inside the door's width and between the plinth and the lintel
        private static float FacadeDistance(string building, Vector3 pivot, Quaternion rotation, Vector3 outward)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(VillageModelRoot + "/" + building + ".fbx");
            if (asset == null) return 3f;
            GameObject wrapper = new GameObject("FacadeProbe"); wrapper.transform.SetPositionAndRotation(pivot, rotation);
            GameObject model = Object.Instantiate(asset, wrapper.transform); model.transform.localPosition = Vector3.zero;
            Vector3 lateral = Vector3.Cross(Vector3.up, outward);
            float best = 0f; bool any = false;
            foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null) continue;
                Matrix4x4 toWorld = filter.transform.localToWorldMatrix; Vector3[] vertices = filter.sharedMesh.vertices;
                for (int v = 0; v < vertices.Length; v++)
                {
                    Vector3 world = toWorld.MultiplyPoint3x4(vertices[v]), local = world - pivot;
                    if (Mathf.Abs(Vector3.Dot(local, lateral)) > DoorHalfWidth || local.y < WallFloor || local.y > WallTop) continue;
                    float along = Vector3.Dot(local, outward);
                    if (along > best) best = along; any = true;
                }
            }
            if (!any) foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true)) best = Mathf.Max(best, Vector3.Dot(r.bounds.extents, new Vector3(Mathf.Abs(outward.x), 0f, Mathf.Abs(outward.z))));
            Object.DestroyImmediate(wrapper);
            return best;
        }

        /// <summary>The Hub camp lives in the Batch 6 scene the world pass starts from, so it still has the greybox kit:
        /// rebuild it in place with the Meshy camp kit (layer camps are rebuilt with their band scenes).</summary>
        private static void RebuildHubCamp(GameObject generated, UIThemeSO theme)
        {
            CampDefinitionSO hub = WorldCamps(generated)[0]; // the Batch 7 copy, moved with the village to the rim
            foreach (CampSite site in generated.GetComponentsInChildren<CampSite>(true))
            {
                if (site.Definition == null || site.Definition.CampId != hub.CampId) continue;
                Transform parent = site.transform.parent; Object.DestroyImmediate(site.gameObject);
                BuildCampSite(parent, hub, theme);
                return;
            }
        }

        /// <summary>Camps as the running world uses them (ExpeditionController's list: Batch 7 relocated copies).</summary>
        private static CampDefinitionSO[] WorldCamps(GameObject generated)
        {
            ExpeditionController expedition = generated.GetComponent<ExpeditionController>();
            SerializedProperty list = expedition != null ? new SerializedObject(expedition).FindProperty("definitions") : null;
            if (list == null || list.arraySize == 0) return SOGenerators.LoadCamps();
            CampDefinitionSO[] camps = new CampDefinitionSO[list.arraySize];
            for (int i = 0; i < camps.Length; i++) camps[i] = list.GetArrayElementAtIndex(i).objectReferenceValue as CampDefinitionSO;
            return camps;
        }

        // ------------------------------------------------------------------------------------------- interface
        private static void BuildBatch9Interface(GameObject generated, Transform player, CampaignController campaign, InventoryComponent inventory, ExpeditionController expedition, UIThemeSO theme, GameBalanceSO balance)
        {
            UIManager manager = generated.GetComponentInChildren<UIManager>(true);
            Transform rig = manager.transform, menus = rig.Find("Menus/SafeArea"), hud = rig.Find("HUD/SafeArea"), overlays = rig.Find("Overlays/SafeArea");
            GameStateManager flow = generated.GetComponent<GameStateManager>();
            InputActionAsset actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(UIBuilder.ActionsPath);
            SettingsService service = rig.GetComponent<SettingsService>(); if (service == null) service = rig.gameObject.AddComponent<SettingsService>();
            service.Configure(rig.GetComponentInChildren<EnvironmentFeedback>(true));
            SettingsScreen settings = BuildSettingsWindow(menus, manager, service, theme);
            IntroSequence intro = BuildIntroOverlay(overlays, theme, actions);
            NewGameFlow starter = rig.GetComponent<NewGameFlow>(); if (starter == null) starter = rig.gameObject.AddComponent<NewGameFlow>();
            starter.Configure(balance, flow, expedition, campaign, intro, manager);
            NewGameScreen newGame = BuildNewGameWindow(menus, manager, starter, theme);
            BuildQuestBoard(menus, manager, campaign, inventory, expedition, theme);
            BuildQuestTracker(hud, campaign, inventory, expedition, theme);
            TutorialDirector tutorials = BuildTutorialCard(hud, player, campaign, service, theme, balance);
            BuildDiscovery(overlays, generated, player, campaign, tutorials, theme);
            BuildBatch9Title(menus, newGame, settings, starter, theme);
            Transform toasts = overlays.Find("ToastQueue");
            if (toasts != null) ((RectTransform)toasts).anchoredPosition = new Vector2(-70f, -240f); // below the quest card
        }

        private static SettingsScreen BuildSettingsWindow(Transform menus, UIManager manager, SettingsService service, UIThemeSO theme)
        {
            GameObject veil = Veil("SettingsBackdrop", menus, theme);
            Image panel = Window("SettingsMenu", menus, theme, 1180f, 760f, out CanvasGroup group);
            Label("Title", panel.transform, theme, "settings.title", 48f, -32f, 700f, 56f, 38f, theme.Heading, TextAlignmentOptions.MidlineLeft, FontStyles.Bold).fontSharedMaterial = glassTitle;
            string[] tabKeys = { "settings.tab.sound", "settings.tab.graphics", "settings.tab.backdrop", "settings.tab.general" };
            SettingsScreen.Option[][] layout =
            {
                new[] { SettingsScreen.Option.Master, SettingsScreen.Option.Music, SettingsScreen.Option.Effects, SettingsScreen.Option.Ambience },
                new[] { SettingsScreen.Option.Quality, SettingsScreen.Option.Resolution, SettingsScreen.Option.Fullscreen, SettingsScreen.Option.VSync, SettingsScreen.Option.FrameCap },
                Array.Empty<SettingsScreen.Option>(),
                new[] { SettingsScreen.Option.Language, SettingsScreen.Option.Reduced, SettingsScreen.Option.Tutorials, SettingsScreen.Option.Sensitivity },
            };
            string[] optionKeys = { "settings.master", "settings.music", "settings.effects", "settings.ambience", "settings.quality", "settings.resolution", "settings.fullscreen", "settings.vsync", "settings.framecap", "settings.language", "settings.reduced", "settings.tutorials", "settings.sensitivity" };
            Button[] tabs = new Button[tabKeys.Length]; GameObject[] pages = new GameObject[tabKeys.Length];
            System.Collections.Generic.List<SettingRow> rows = new System.Collections.Generic.List<SettingRow>();
            for (int t = 0; t < tabKeys.Length; t++)
            {
                tabs[t] = MenuButton("Tab" + t, panel.transform, theme, tabKeys[t], 48f + t * 272f, -106f, 258f, 60f, 21f);
                RectTransform page = new GameObject("Page" + t, typeof(RectTransform)).GetComponent<RectTransform>(); page.SetParent(panel.transform, false);
                Place(page, 48f, -196f, 1084f, 460f); pages[t] = page.gameObject;
                for (int r = 0; r < layout[t].Length; r++)
                {
                    SettingsScreen.Option option = layout[t][r]; float y = -r * 84f;
                    RectTransform row = new GameObject("Row_" + option, typeof(RectTransform)).GetComponent<RectTransform>(); row.SetParent(page, false);
                    Place(row, 0f, y, 1084f, 70f);
                    GlassCard("RowCard", row, theme, UIStyle.Role.Cell, TopLeft, 0f, 0f, 1084f, 70f);
                    Label("Caption", row, theme, optionKeys[(int)option], 24f, -6f, 520f, 58f, 21f, theme.Text, TextAlignmentOptions.MidlineLeft, FontStyles.Normal);
                    Button left = MenuButton("Previous", row, theme, string.Empty, 600f, -6f, 58f, 58f, 26f); left.GetComponentInChildren<TMP_Text>().text = "<";
                    TMP_Text value = Label("Value", row, theme, string.Empty, 666f, -6f, 340f, 58f, 21f, theme.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
                    Button right = MenuButton("Next", row, theme, string.Empty, 1014f, -6f, 58f, 58f, 26f); right.GetComponentInChildren<TMP_Text>().text = ">";
                    SettingRow component = row.gameObject.AddComponent<SettingRow>(); component.Configure((int)option, value, left, right); rows.Add(component);
                }
            }
            // ---- backdrop tab: the title's scenic-shot selector lives here now
            Transform backdropPage = pages[2].transform;
            Label("Help", backdropPage, theme, "settings.backdrop_help", 0f, 0f, 1084f, 60f, 19f, theme.MutedText, TextAlignmentOptions.TopLeft, FontStyles.Normal, true);
            Button selector = MenuButton("BackdropSelector", backdropPage, theme, string.Empty, 0f, -76f, 640f, 70f, 22f);
            MenuVideoBackdrop scenic = menus.Find("FlowBackdrop")?.GetComponent<MenuVideoBackdrop>();
            if (scenic != null) scenic.ConfigureSelector(selector, selector.GetComponentInChildren<TMP_Text>(true));
            Button close = MenuButton("Close", panel.transform, theme, "settings.close", 1180f - 48f - 260f, -680f, 260f, 60f, 21f);
            SettingsScreen screen = panel.gameObject.AddComponent<SettingsScreen>();
            screen.Configure(group, tabs[0].gameObject);
            screen.ConfigureSettings(manager, service, tabs, pages, rows.ToArray(), close, veil);
            AddScreen(manager, screen); screen.Hide();
            return screen;
        }

        private static NewGameScreen BuildNewGameWindow(Transform menus, UIManager manager, NewGameFlow starter, UIThemeSO theme)
        {
            GameObject veil = Veil("NewGameBackdrop", menus, theme);
            Image panel = Window("NewGameMenu", menus, theme, 1240f, 780f, out CanvasGroup group);
            Label("Title", panel.transform, theme, "newgame.title", 48f, -32f, 900f, 56f, 38f, theme.Heading, TextAlignmentOptions.MidlineLeft, FontStyles.Bold).fontSharedMaterial = glassTitle;
            Button[] cards = new Button[3]; TMP_Text[] descriptions = new TMP_Text[3];
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i] = MenuButton("Difficulty" + i, panel.transform, theme, string.Empty, 48f + i * 388f, -116f, 368f, 300f, 20f);
                descriptions[i] = cards[i].GetComponentInChildren<TMP_Text>(true);
                RectTransform text = descriptions[i].rectTransform; text.anchorMin = Vector2.zero; text.anchorMax = Vector2.one; text.offsetMin = new Vector2(22f, 20f); text.offsetMax = new Vector2(-22f, -22f);
                GlassLabel(text, 20f, theme.Text, TextAlignmentOptions.TopLeft, FontStyles.Normal, true).richText = true;
            }
            Button toggle = MenuButton("Extreme", panel.transform, theme, string.Empty, 48f, -440f, 620f, 62f, 21f);
            TMP_Text toggleLabel = toggle.GetComponentInChildren<TMP_Text>(true); toggleLabel.alignment = TextAlignmentOptions.MidlineLeft; toggleLabel.margin = new Vector4(22f, 0f, 0f, 0f);
            TMP_Text warning = Label("Warning", panel.transform, theme, string.Empty, 48f, -520f, 1144f, 120f, 19f, theme.MutedText, TextAlignmentOptions.TopLeft, FontStyles.Normal, true);
            warning.richText = true;
            Button back = MenuButton("Back", panel.transform, theme, "newgame.back", 48f, -684f, 300f, 64f, 21f);
            Button begin = MenuButton("Begin", panel.transform, theme, "newgame.begin", 1240f - 48f - 440f, -684f, 440f, 64f, 22f);
            NewGameScreen screen = panel.gameObject.AddComponent<NewGameScreen>();
            screen.Configure(group, cards[1].gameObject);
            screen.ConfigureNewGame(manager, starter, cards, descriptions, toggle, toggleLabel, warning, begin, back, veil);
            AddScreen(manager, screen); screen.Hide();
            return screen;
        }

        private static IntroSequence BuildIntroOverlay(Transform overlays, UIThemeSO theme, InputActionAsset actions)
        {
            Transform old = overlays.Find("IntroOverlay"); if (old != null) Object.DestroyImmediate(old.gameObject);
            GameObject root = new GameObject("IntroOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
            root.transform.SetParent(overlays, false); root.transform.SetAsLastSibling();
            Image black = root.GetComponent<Image>(); black.sprite = UIGlassAssets.Solid; black.color = Color.black; black.raycastTarget = true;
            PresentationStretch(black.rectTransform);
            CanvasGroup group = root.GetComponent<CanvasGroup>(); group.alpha = 0f; group.blocksRaycasts = false; group.interactable = false;
            TMP_Text line = UIBuilder.CreateLabel("Story", root.transform, theme, string.Empty);
            Pin(line.rectTransform, Middle, 0f, 20f, 1400f, 320f);
            GlassLabel(line.transform, 34f, new Color(0.95f, 0.92f, 0.84f), TextAlignmentOptions.Center, FontStyles.Normal, true); line.lineSpacing = 18f;
            TMP_Text hint = UIBuilder.CreateLabel("SkipHint", root.transform, theme, "intro.skip");
            Pin(hint.rectTransform, BottomRight, -48f, 40f, 620f, 40f);
            GlassLabel(hint.transform, 17f, new Color(0.7f, 0.66f, 0.58f), TextAlignmentOptions.MidlineRight);
            IntroSequence intro = root.AddComponent<IntroSequence>(); intro.Configure(group, line, hint, actions);
            return intro;
        }

        private static void BuildQuestBoard(Transform menus, UIManager manager, CampaignController campaign, InventoryComponent inventory, ExpeditionController expedition, UIThemeSO theme)
        {
            GameObject veil = Veil("QuestBackdrop", menus, theme);
            Image panel = Window("QuestBoard", menus, theme, 1320f, 800f, out CanvasGroup group);
            Label("Title", panel.transform, theme, "quest.board", 48f, -32f, 700f, 56f, 38f, theme.Heading, TextAlignmentOptions.MidlineLeft, FontStyles.Bold).fontSharedMaterial = glassTitle;
            TMP_Text level = Label("Level", panel.transform, theme, string.Empty, 1320f - 48f - 480f, -40f, 480f, 40f, 18f, theme.Accent, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            Button[] rows = new Button[8]; TMP_Text[] labels = new TMP_Text[rows.Length];
            for (int i = 0; i < rows.Length; i++)
            {
                rows[i] = MenuButton("Quest" + i, panel.transform, theme, string.Empty, 48f, -112f - i * 70f, 520f, 62f, 18f);
                labels[i] = rows[i].GetComponentInChildren<TMP_Text>(true); labels[i].alignment = TextAlignmentOptions.MidlineLeft; labels[i].margin = new Vector4(18f, 0f, 10f, 0f);
            }
            Button previous = MenuButton("Previous", panel.transform, theme, string.Empty, 48f, -684f, 120f, 60f, 24f); previous.GetComponentInChildren<TMP_Text>().text = "<";
            Button next = MenuButton("Next", panel.transform, theme, string.Empty, 448f, -684f, 120f, 60f, 24f); next.GetComponentInChildren<TMP_Text>().text = ">";
            GlassCard("DetailCard", panel.transform, theme, UIStyle.Role.Cell, TopLeft, 600f, -112f, 672f, 552f);
            TMP_Text title = Label("DetailTitle", panel.transform, theme, string.Empty, 624f, -128f, 624f, 48f, 28f, theme.Text, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            TMP_Text body = Label("DetailBody", panel.transform, theme, string.Empty, 624f, -188f, 624f, 230f, 19f, theme.Text, TextAlignmentOptions.TopLeft, FontStyles.Normal, true);
            TMP_Text objective = Label("DetailObjective", panel.transform, theme, string.Empty, 624f, -440f, 624f, 70f, 19f, theme.Accent, TextAlignmentOptions.TopLeft, FontStyles.Bold, true);
            TMP_Text rewards = Label("DetailRewards", panel.transform, theme, string.Empty, 624f, -520f, 624f, 120f, 17f, theme.MutedText, TextAlignmentOptions.TopLeft, FontStyles.Normal, true);
            Button action = MenuButton("Action", panel.transform, theme, string.Empty, 600f, -684f, 400f, 64f, 21f);
            Button close = MenuButton("Close", panel.transform, theme, "settings.close", 1320f - 48f - 220f, -684f, 220f, 64f, 21f);
            QuestBoardScreen screen = panel.gameObject.AddComponent<QuestBoardScreen>();
            screen.Configure(group, rows[0].gameObject);
            screen.ConfigureBoard(manager, campaign, inventory, expedition, rows, labels, title, body, objective, rewards, level, action, action.GetComponentInChildren<TMP_Text>(true), previous, next, close, veil, null);
            AddScreen(manager, screen); screen.Hide();
        }

        private static void BuildQuestTracker(Transform hud, CampaignController campaign, InventoryComponent inventory, ExpeditionController expedition, UIThemeSO theme)
        {
            Image card = GlassCard("QuestCard", hud, theme, UIStyle.Role.Panel, TopRight, -24f, -100f, 420f, 124f);
            TMP_Text level = Label("Level", card.transform, theme, string.Empty, 16f, -10f, 110f, 30f, 17f, theme.Accent, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            GlassCard("XpTrack", card.transform, theme, UIStyle.Role.Cell, TopLeft, 132f, -20f, 270f, 10f);
            GameObject fillObject = new GameObject("XpFill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)); fillObject.transform.SetParent(card.transform, false);
            Image fill = fillObject.GetComponent<Image>(); fill.sprite = UIGlassAssets.Solid; fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal; fill.fillAmount = 0f;
            fill.color = theme.Accent; fill.raycastTarget = false; Pin(fill.rectTransform, TopLeft, 132f, -20f, 270f, 10f);
            RectTransform group = new GameObject("QuestGroup", typeof(RectTransform)).GetComponent<RectTransform>(); group.SetParent(card.transform, false); PresentationStretch(group);
            TMP_Text title = Label("QuestTitle", group, theme, string.Empty, 16f, -44f, 388f, 28f, 18f, theme.Text, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            TMP_Text objective = Label("QuestObjective", group, theme, string.Empty, 16f, -74f, 388f, 44f, 15f, theme.MutedText, TextAlignmentOptions.TopLeft, FontStyles.Normal, true);
            QuestTrackerHUD tracker = card.gameObject.AddComponent<QuestTrackerHUD>();
            tracker.Configure(campaign, inventory, expedition, title, objective, level, fill, group.gameObject);
        }

        private static TutorialDirector BuildTutorialCard(Transform hud, Transform player, CampaignController campaign, SettingsService service, UIThemeSO theme, GameBalanceSO balance)
        {
            Image card = GlassCard("TutorialCard", hud, theme, UIStyle.Role.Panel, MiddleLeft, 24f, -140f, 540f, 196f);
            CanvasGroup group = card.gameObject.AddComponent<CanvasGroup>(); group.alpha = 0f; group.blocksRaycasts = false; group.interactable = false;
            Image stripe = GlassCard("Accent", card.transform, theme, UIStyle.Role.Accent, TopLeft, 0f, 0f, 6f, 196f); stripe.raycastTarget = false;
            TMP_Text title = Label("Title", card.transform, theme, string.Empty, 26f, -16f, 490f, 38f, 24f, theme.Heading, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            TMP_Text body = Label("Body", card.transform, theme, string.Empty, 26f, -58f, 490f, 86f, 17f, theme.Text, TextAlignmentOptions.TopLeft, FontStyles.Normal, true);
            TMP_Text keys = Label("Keys", card.transform, theme, string.Empty, 26f, -150f, 490f, 36f, 16f, theme.Accent, TextAlignmentOptions.MidlineLeft, FontStyles.Bold, true);
            TutorialDirector director = card.gameObject.AddComponent<TutorialDirector>();
            director.Configure(balance, campaign, service, player.GetComponent<ThirdPersonClimbController>(), player.GetComponent<StaminaComponent>(), group, title, body, keys);
            return director;
        }

        /// <summary>BotW-style arrival titles and place tutorials: the village (on the rim, not the cliff below it), each
        /// villager, the shrine and every fixed camp.</summary>
        private static void BuildDiscovery(Transform overlays, GameObject generated, Transform player, CampaignController campaign, TutorialDirector tutorials, UIThemeSO theme)
        {
            Image card = GlassCard("PlaceTitle", overlays, theme, UIStyle.Role.Panel, TopCentre, 0f, -150f, 760f, 128f);
            CanvasGroup group = card.gameObject.AddComponent<CanvasGroup>(); group.alpha = 0f; group.blocksRaycasts = false; group.interactable = false;
            GlassCard("RuleTop", card.transform, theme, UIStyle.Role.Accent, TopCentre, 0f, -12f, 420f, 3f);
            TMP_Text title = Label("Title", card.transform, theme, string.Empty, 20f, -20f, 720f, 62f, 46f, theme.Heading, TextAlignmentOptions.Center, FontStyles.Bold);
            TMP_Text subtitle = Label("Subtitle", card.transform, theme, string.Empty, 20f, -82f, 720f, 30f, 19f, theme.MutedText, TextAlignmentOptions.Center, FontStyles.Italic);
            GlassCard("RuleBottom", card.transform, theme, UIStyle.Role.Accent, BottomCentre, 0f, 12f, 420f, 3f);
            System.Collections.Generic.List<DiscoveryDirector.Place> places = new System.Collections.Generic.List<DiscoveryDirector.Place>();
            Vector3 offset = Vector3.forward * AbyssCrater.HubOffsetZ;
            places.Add(new DiscoveryDirector.Place { nameKey = "place.frostpine", subtitleKey = "place.frostpine.sub", tutorialKey = "tutorial.hub", position = VillageSquare + offset, radius = 38f, height = 10f });
            foreach (var home in NpcHomes)
            {
                Transform villager = FindDeep(generated.transform, "NPC_" + home.npc);
                if (villager != null) places.Add(new DiscoveryDirector.Place { tutorialKey = "tutorial.hub." + home.npc, anchor = villager, radius = 7f, height = 4f });
            }
            BuildingPlacement shrine = Array.Find(VillageLayout, b => b.Id == "bld_resonance_shrine");
            if (!string.IsNullOrEmpty(shrine.Id)) places.Add(new DiscoveryDirector.Place { tutorialKey = "tutorial.hub.shrine", position = shrine.Position + offset, radius = shrine.Radius + 5f, height = 5f });
            foreach (CampDefinitionSO camp in WorldCamps(generated))
                if (camp != null) places.Add(new DiscoveryDirector.Place { nameKey = camp.NameKey, subtitleKey = "place.camp.sub", tutorialKey = "tutorial.camp", position = camp.Position, radius = 12f, height = 8f });
            card.gameObject.AddComponent<DiscoveryDirector>().Configure(campaign, player, tutorials, group, title, subtitle, places.ToArray());
        }

        private static void BuildBatch9Title(Transform menus, NewGameScreen newGame, SettingsScreen settings, NewGameFlow starter, UIThemeSO theme)
        {
            Transform panel = menus.Find("GameFlow");
            GameFlowScreen screen = panel.GetComponent<GameFlowScreen>();
            Transform oldBackdrop = panel.Find("Backdrop"); if (oldBackdrop != null) Object.DestroyImmediate(oldBackdrop.gameObject); // now in Options > Backdrop
            Button begin = MenuButton("NewGame", panel, theme, "flow.newgame", 44f, 0f, 502f, 72f, 22f);
            Button options = MenuButton("Options", panel, theme, "flow.options", 44f, 0f, 502f, 72f, 22f);
            Button quit = MenuButton("Quit", panel, theme, "flow.quit", 44f, 0f, 502f, 72f, 22f);
            string[] order = { "Continue", "NewGame", "Load", "Options", "Menu", "Quit" };
            RectTransform[] stack = new RectTransform[order.Length];
            for (int i = 0; i < order.Length; i++) { stack[i] = panel.Find(order[i]) as RectTransform; if (stack[i] != null) Place(stack[i], 44f, -258f - i * 82f, 502f, 72f); }
            GameObject[] retired = { panel.Find("Language")?.gameObject, panel.Find("ReducedEffects")?.gameObject };
            screen.ConfigureBatch9(begin, options, quit, newGame, settings, starter, retired);
            screen.ConfigureStack(stack, -258f, 82f);
        }

        // ------------------------------------------------------------------------------------------- widgets
        private static GameObject Veil(string name, Transform menus, UIThemeSO theme)
        {
            Transform old = menus.Find(name); if (old != null) Object.DestroyImmediate(old.gameObject);
            Image veil = UIBuilder.CreatePanel(name, menus, theme); SetRole(veil, theme, UIStyle.Role.Veil);
            Outline line = veil.GetComponent<Outline>(); if (line != null) line.enabled = false;
            PresentationStretch(veil.rectTransform); veil.gameObject.SetActive(false);
            return veil.gameObject;
        }

        private static Image Window(string name, Transform menus, UIThemeSO theme, float width, float height, out CanvasGroup group)
        {
            Transform old = menus.Find(name); if (old != null) Object.DestroyImmediate(old.gameObject);
            Image panel = UIBuilder.CreatePanel(name, menus, theme); SetRole(panel, theme, UIStyle.Role.Panel);
            Outline line = panel.GetComponent<Outline>(); if (line != null) line.enabled = false;
            Pin(panel.rectTransform, Middle, 0f, 0f, width, height);
            panel.gameObject.AddComponent<UIFitWithinParent>().Configure((RectTransform)menus, new Vector2(width, height));
            group = panel.gameObject.AddComponent<CanvasGroup>();
            return panel;
        }

        private static TMP_Text Label(string name, Transform parent, UIThemeSO theme, string key, float x, float y, float width, float height, float size, Color color, TextAlignmentOptions alignment, FontStyles style, bool wrap = false)
        {
            TMP_Text text = UIBuilder.CreateLabel(name, parent, theme, key);
            Place(text.rectTransform, x, y, width, height);
            return GlassLabel(text.transform, size, color, alignment, style, wrap);
        }

        private static Button MenuButton(string name, Transform parent, UIThemeSO theme, string key, float x, float y, float width, float height, float size)
        {
            Transform old = parent.Find(name); if (old != null) Object.DestroyImmediate(old.gameObject);
            Button button = UIBuilder.CreateButton(name, parent, theme, key);
            SetRole(button.targetGraphic, theme, UIStyle.Role.Cell);
            Outline line = button.GetComponent<Outline>(); if (line != null) line.enabled = false;
            Place((RectTransform)button.transform, x, y, width, height);
            button.navigation = new Navigation { mode = Navigation.Mode.Automatic };
            GlassLabel(button.GetComponentInChildren<TMP_Text>(true).transform, size, theme.Text, TextAlignmentOptions.Center, FontStyles.Bold);
            return button;
        }

        // ------------------------------------------------------------------------------------------- roaming wildlife
        private static void BuildRoamingWildlife(GameObject generated, Transform player, GameBalanceSO balance, UIThemeSO theme)
        {
            Transform old = generated.transform.Find("RoamingWildlife"); if (old != null) Object.DestroyImmediate(old.gameObject);
            Transform root = new GameObject("RoamingWildlife").transform; root.SetParent(generated.transform, false);
            Transform view = player.parent.GetComponentInChildren<Camera>(true).transform;
            System.Collections.Generic.List<WildlifeFSM> pool = new System.Collections.Generic.List<WildlifeFSM>();
            foreach ((string id, int count) in RoamingSpecies)
            {
                WildlifeDefinitionSO data = AssetDatabase.LoadAssetAtPath<WildlifeDefinitionSO>(SOGenerators.WildlifePath + id + ".asset");
                if (data == null || !data.Roams) continue;
                for (int n = 0; n < count; n++) pool.Add(BuildRoamer(root, id, data, player, view, balance, theme));
            }
            root.gameObject.AddComponent<RoamingWildlifeDirector>().Configure(player, view, balance, pool.ToArray());
        }

        private static WildlifeFSM BuildRoamer(Transform root, string id, WildlifeDefinitionSO data, Transform player, Transform view, GameBalanceSO balance, UIThemeSO theme)
        {
            int layer = data.Layer;
            GameObject creature = new GameObject(id); creature.layer = Constants.EnemyLayer; creature.transform.SetParent(root, false);
            CharacterController capsule = creature.AddComponent<CharacterController>(); capsule.height = 2f; capsule.radius = 0.45f; capsule.center = Vector3.up;
            WildlifeFSM actor = id == "floral_apex" ? creature.AddComponent<ApexPredatorAI>() : creature.AddComponent<WildlifeFSM>();
            creature.AddComponent<CombatHitbox>().Configure(actor, capsule);
            GameObject model = new GameObject("CreatureModel"); model.transform.SetParent(creature.transform, false);
            Material body = EnsureMaterial("Fauna_" + id, theme.LayerAccent(layer));
            GameObject torso = Primitive("FacetedBody", id == "mineral_golem" ? PrimitiveType.Cube : PrimitiveType.Capsule, model.transform, Vector3.up, data.Flying ? new Vector3(0.6f, 0.4f, 0.9f) : new Vector3(0.75f, 0.8f, 0.75f), body, Constants.EnemyLayer);
            Object.DestroyImmediate(torso.GetComponent<Collider>());
            GameObject snout = Primitive("FacingMuzzle", PrimitiveType.Cube, model.transform, new Vector3(0f, 1.1f, 0.6f), new Vector3(0.4f, 0.35f, 0.6f), body, Constants.EnemyLayer);
            Object.DestroyImmediate(snout.GetComponent<Collider>());
            GameObject decoy = Primitive(layer == 5 ? "CamouflageFlowers" : "AmbushCover", PrimitiveType.Sphere, creature.transform, Vector3.up * 0.2f, new Vector3(1.4f, 0.4f, 1.4f), EnsureMaterial("Ambush_" + layer, theme.LayerAccent(layer)), Constants.InteractableLayer);
            Object.DestroyImmediate(decoy.GetComponent<Collider>());
            ExtractableNode[] loot = new ExtractableNode[2];
            for (int i = 0; i < loot.Length; i++)
            {
                string resource = id == "mineral_golem" ? "corpse_crystal" : i == 0 ? "corpse_meat" : layer == 5 ? "corpse_apex" : "corpse_pelt";
                GameObject drop = Primitive("CorpseYield_" + i, PrimitiveType.Cube, creature.transform, new Vector3(i == 0 ? -0.55f : 0.55f, 0.2f, 0f), Vector3.one * 0.35f, EnsureMaterial("CorpseYield", theme.Trail), Constants.InteractableLayer);
                loot[i] = drop.AddComponent<ExtractableNode>(); loot[i].Configure(AssetDatabase.LoadAssetAtPath<ResourceNodeSO>(SOGenerators.NodesPath + resource + ".asset"), drop.GetComponent<Renderer>());
            }
            actor.ConfigureMarker(BuildTargetMarker(creature.transform, actor, data.NameKey, data.Health, view, theme));
            actor.Configure(data, balance, player.GetComponent<VitalsComponent>(), player.GetComponent<PlayerStatsModifier>(), model, decoy, loot, Vector3.zero);
            AttachCreature(creature, id, "CreatureModel", actor, null);
            return actor;
        }
            // ------------------------------------------------------------------------------------------- audio
        private const string MusicFolder = "Assets/_Project/Audio/Music/", SfxFolder = "Assets/_Project/Audio/SFX/";
        private static readonly string[] LayerTracks = { "music_layer0_hub", "music_layer1_gorge", "music_layer2_jungle", "music_layer3_basin", "music_layer4_prism", "music_layer5_meadow", "music_layer6_heartbeat" };
        private static readonly string[] CueClips = { "sfx_ui_click", "sfx_ui_confirm", "sfx_ui_back", "sfx_quest_accept", "sfx_quest_complete", "sfx_level_up", "sfx_tutorial_popup", "sfx_item_pickup", "sfx_relic_found", "sfx_coins", "sfx_camp_founded", "sfx_tutorial_popup" }; // AudioDirector.Cue order
        private static readonly (string species, string clip)[] CreatureCalls =
        { ("frost_wolf", "sfx_wolf_howl"), ("blizzard_harrier", "sfx_harrier_screech"), ("crag_ram", "sfx_ram_bleat"), ("weeping_toad", "sfx_toad_croak"), ("moss_moth", "sfx_moth_flutter") };

        private static void BuildBatch9Audio(GameObject generated)
        {
            UIManager manager = generated.GetComponentInChildren<UIManager>(true);
            Transform rig = manager.transform;
            Transform old = rig.Find("AudioDirector"); if (old != null) Object.DestroyImmediate(old.gameObject);
            GameObject host = new GameObject("AudioDirector"); host.transform.SetParent(rig, false);
            AudioSource a = MusicVoice(host, "MusicA"), b = MusicVoice(host, "MusicB"), fx = MusicVoice(host, "Effects");
            AudioClip[] layers = new AudioClip[LayerTracks.Length];
            for (int i = 0; i < layers.Length; i++) layers[i] = Clip(MusicFolder, LayerTracks[i], true);
            AudioClip[] cues = new AudioClip[CueClips.Length];
            for (int i = 0; i < cues.Length; i++) cues[i] = Clip(SfxFolder, CueClips[i], false);
            AudioDirector director = host.AddComponent<AudioDirector>();
            director.Configure(rig.GetComponent<SettingsService>(), rig.GetComponentInChildren<TutorialDirector>(true), a, b, fx, Clip(MusicFolder, "music_title", true), layers, cues);
            foreach (Button button in rig.GetComponentsInChildren<Button>(true))
            {
                UIButtonSound sound = button.GetComponent<UIButtonSound>(); if (sound == null) sound = button.gameObject.AddComponent<UIButtonSound>();
                string n = button.name;
                bool back = n.IndexOf("Close", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("Back", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("Cancel", StringComparison.OrdinalIgnoreCase) >= 0;
                bool confirm = n.IndexOf("Begin", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("Accept", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("Confirm", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("Buy", StringComparison.OrdinalIgnoreCase) >= 0;
                sound.Configure(back ? AudioDirector.Cue.Back : confirm ? AudioDirector.Cue.Confirm : AudioDirector.Cue.Click);
            }
            foreach (WildlifeFSM actor in generated.GetComponentsInChildren<WildlifeFSM>(true))
            {
                if (actor.Definition == null) continue;
                int c = Array.FindIndex(CreatureCalls, x => x.species == actor.Definition.name); if (c < 0) continue;
                AudioSource voice = actor.GetComponent<AudioSource>(); if (voice == null) voice = actor.gameObject.AddComponent<AudioSource>();
                voice.playOnAwake = false; voice.loop = false; voice.spatialBlend = 1f; voice.rolloffMode = AudioRolloffMode.Linear; voice.minDistance = 4f; voice.maxDistance = 45f; voice.dopplerLevel = 0f;
                CreatureVoice cry = actor.GetComponent<CreatureVoice>(); if (cry == null) cry = actor.gameObject.AddComponent<CreatureVoice>();
                cry.Configure(actor, Clip(SfxFolder, CreatureCalls[c].clip, false));
            }
        }

        private static AudioSource MusicVoice(GameObject host, string name)
        {
            GameObject voice = new GameObject(name); voice.transform.SetParent(host.transform, false);
            AudioSource source = voice.AddComponent<AudioSource>(); source.playOnAwake = false; source.loop = false; source.spatialBlend = 0f; source.volume = 0f; source.ignoreListenerPause = true;
            return source;
        }

        /// <summary>Loads a generated clip, setting streaming (music) or decompress-on-load (short SFX) import settings once.</summary>
        private static AudioClip Clip(string folder, string name, bool music)
        {
            string path = folder + name + ".mp3";
            if (AssetImporter.GetAtPath(path) is AudioImporter importer)
            {
                AudioImporterSampleSettings sample = importer.defaultSampleSettings;
                AudioClipLoadType load = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
                float quality = music ? 0.6f : 0.7f;
                if (sample.loadType != load || importer.forceToMono == music || !Mathf.Approximately(sample.quality, quality))
                {
                    sample.loadType = load; sample.compressionFormat = AudioCompressionFormat.Vorbis; sample.quality = quality;
                    importer.defaultSampleSettings = sample; importer.forceToMono = !music; importer.loadInBackground = music;
                    importer.SaveAndReimport();
                }
            }
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null) Debug.LogWarning("Batch 9 audio clip missing: " + path);
            return clip;
        }
    }
}
