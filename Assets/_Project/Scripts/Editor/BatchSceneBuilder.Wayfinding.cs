using System;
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

namespace Abyss.EditorTools
{
    public static partial class BatchSceneBuilder
    {
        /// <summary>Waystone ids: the village, then the start of layers 1 to 6.</summary>
        public static readonly string[] WaystoneIds = { "waystone_village", "waystone_layer_1", "waystone_layer_2", "waystone_layer_3", "waystone_layer_4", "waystone_layer_5", "waystone_layer_6" };
        /// <summary>Quest place ids of the ways down (passage i leads from layer i+1 to layer i+2).</summary>
        public const string PassagePrefix = "passage_";
        private static readonly Vector3 VillageWaystone = new Vector3(-6f, 0f, 16f); // plaza side, before the hub offset
        private const float CampWaystoneGap = 7f, ExitWaystoneSide = 4.5f, StoneClearance = 8f;
        private const int TravelRows = 7, TutorialCaps = 6;

        /// <summary>Second Batch 9 pass on top of the Frontier pass: the ways down as quest places, waystones with the travel
        /// menu, and the blocking tutorial card. Idempotent.</summary>
        private static void BuildWayfinding(GameObject generated, UIThemeSO theme, GameBalanceSO balance)
        {
            AddWayfindingStrings();
            BuildPassageAnchors(generated, balance);
            FastTravelNetwork network = BuildWaystones(generated, balance);
            UIManager manager = generated.GetComponentInChildren<UIManager>(true);
            Transform rig = manager.transform, menus = rig.Find("Menus/SafeArea"), overlays = rig.Find("Overlays/SafeArea");
            CanvasGroup fade = BuildTravelFade(overlays);
            ThirdPersonClimbController movement = generated.GetComponentInChildren<ThirdPersonClimbController>(true);
            InventoryComponent inventory = movement.GetComponent<InventoryComponent>();
            network.Configure(balance, inventory, generated.GetComponent<ExpeditionController>(), generated.GetComponentInChildren<AbyssLayerManager>(true), movement,
                movement.GetComponent<VitalsComponent>(), AssetDatabase.LoadAssetAtPath<InputActionAsset>(UIBuilder.ActionsPath), fade, StonesOf(generated, balance));
            BuildTravelScreen(menus, manager, network, theme);
            TutorialModal modal = BuildTutorialModal(menus, manager, theme, balance);
            TutorialDirector director = rig.GetComponentInChildren<TutorialDirector>(true);
            if (director != null) director.ConfigureModal(modal);
            TutorialClips.Bind(modal, generated);
        }

        // ------------------------------------------------------------------------------------------- quest places
        private static void BuildPassageAnchors(GameObject generated, GameBalanceSO balance)
        {
            Transform old = generated.transform.Find("QuestPlaces"); if (old != null) Object.DestroyImmediate(old.gameObject);
            Transform root = new GameObject("QuestPlaces").transform; root.SetParent(generated.transform, false);
            for (int i = 0; i < AbyssCrater.Passages.Length; i++)
            {
                if (!balance.TryGetCaveTeleport(i + 1, false, out Vector3 entrance, out _)) continue;
                GameObject place = new GameObject(PassagePrefix + i); place.transform.SetParent(root, false); place.transform.position = entrance;
                place.AddComponent<ObjectiveAnchor>().Configure(PassagePrefix + i);
            }
        }

        // ------------------------------------------------------------------------------------------- waystones
        private static FastTravelNetwork BuildWaystones(GameObject generated, GameBalanceSO balance)
        {
            Transform old = generated.transform.Find("Waystones"); if (old != null) Object.DestroyImmediate(old.gameObject);
            Transform root = new GameObject("Waystones").transform; root.SetParent(generated.transform, false);
            Material material = AssetDatabase.LoadAssetAtPath<Material>(WorldMaterialFolder + "Prop_LowPoly.mat");
            Mesh pillar = ProceduralMeshes.Get("waystone"), crystal = ProceduralMeshes.Get("waystone_beacon");
            for (int i = 0; i < WaystoneIds.Length; i++)
            {
                GameObject stone = new GameObject(WaystoneIds[i], typeof(MeshFilter), typeof(MeshRenderer));
                stone.transform.SetParent(root, false); stone.layer = Constants.InteractableLayer;
                stone.GetComponent<MeshFilter>().sharedMesh = pillar; stone.GetComponent<MeshRenderer>().sharedMaterial = material;
                CapsuleCollider body = stone.AddComponent<CapsuleCollider>(); body.radius = 0.45f; body.height = 2.8f; body.center = Vector3.up * 1.4f;
                stone.AddComponent<ObjectiveAnchor>().Configure(WaystoneIds[i]);
                GameObject beacon = new GameObject("Beacon", typeof(MeshFilter), typeof(MeshRenderer));
                beacon.transform.SetParent(stone.transform, false); beacon.layer = Constants.InteractableLayer;
                beacon.GetComponent<MeshFilter>().sharedMesh = crystal; beacon.GetComponent<MeshRenderer>().sharedMaterial = material;
                beacon.SetActive(false);
            }
            FastTravelNetwork network = generated.GetComponent<FastTravelNetwork>();
            if (network == null) network = generated.AddComponent<FastTravelNetwork>();
            return network;
        }

        // positions: the village plaza, beside the tutorial camp at the foot of the first ramp, then beside each way down's arrival
        private static FastTravelNetwork.Waystone[] StonesOf(GameObject generated, GameBalanceSO balance)
        {
            CampDefinitionSO[] camps = WorldCamps(generated);
            Transform root = generated.transform.Find("Waystones");
            FastTravelNetwork.Waystone[] stones = new FastTravelNetwork.Waystone[WaystoneIds.Length];
            for (int i = 0; i < stones.Length; i++)
            {
                Vector3 stone, arrival; float yaw;
                if (i == 0)
                {
                    stone = Clear(VillageWaystone + Vector3.forward * AbyssCrater.HubOffsetZ, camps);
                    arrival = stone + Vector3.back * 2.5f; yaw = 0f; // facing the village
                }
                else if (i == 1)
                {
                    Vector3 camp = camps[1].Position, radial = camp - AbyssCrater.Bowls[0].Center; radial.y = 0f; radial.Normalize();
                    Vector3 along = Vector3.Cross(Vector3.up, radial);
                    stone = camp + along * CampWaystoneGap; arrival = camp + along * (CampWaystoneGap - 2.5f);
                    yaw = Mathf.Atan2(-radial.x, -radial.z) * Mathf.Rad2Deg; // facing the gorge
                }
                else if (balance.TryGetCaveTeleport(i - 1, true, out Vector3 exit, out float exitYaw))
                {
                    Vector3 side = Quaternion.Euler(0f, exitYaw, 0f) * Vector3.right;
                    stone = exit + side * ExitWaystoneSide; arrival = exit; yaw = exitYaw; // snapped onto the ground at run time
                }
                else { stone = arrival = Vector3.zero; yaw = 0f; }
                Transform visual = root.Find(WaystoneIds[i]);
                visual.SetPositionAndRotation(stone, Quaternion.Euler(0f, yaw, 0f));
                stones[i] = new FastTravelNetwork.Waystone
                {
                    id = WaystoneIds[i], nameKey = "place." + WaystoneIds[i], layer = i, arrival = arrival, yaw = yaw, stone = stone,
                    beacon = visual.Find("Beacon").gameObject, visual = visual, placed = i <= 1, // the village and the camp pad are flat and known
                };
            }
            return stones;
        }

        // keeps a stone away from camp interaction (both use [E])
        private static Vector3 Clear(Vector3 at, CampDefinitionSO[] camps)
        {
            for (int i = 0; i < camps.Length; i++)
            {
                if (camps[i] == null) continue;
                Vector3 away = at - camps[i].Position; away.y = 0f;
                if (away.magnitude < StoneClearance) at = camps[i].Position + (away.sqrMagnitude > 0.01f ? away.normalized : Vector3.right) * StoneClearance + Vector3.up * (at.y - camps[i].Position.y);
            }
            return at;
        }

        private static CanvasGroup BuildTravelFade(Transform overlays)
        {
            Transform old = overlays.Find("TravelFade"); if (old != null) Object.DestroyImmediate(old.gameObject);
            GameObject go = new GameObject("TravelFade", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
            go.transform.SetParent(overlays, false);
            Image black = go.GetComponent<Image>(); black.sprite = UIGlassAssets.Solid; black.color = Color.black; black.raycastTarget = true;
            PresentationStretch(black.rectTransform);
            CanvasGroup group = go.GetComponent<CanvasGroup>(); group.alpha = 0f; group.blocksRaycasts = false; group.interactable = false;
            return group;
        }

        // ------------------------------------------------------------------------------------------- travel menu
        private static void BuildTravelScreen(Transform menus, UIManager manager, FastTravelNetwork network, UIThemeSO theme)
        {
            const float width = 980f, height = 760f;
            GameObject veil = Veil("TravelBackdrop", menus, theme);
            Image panel = Window("TravelMenu", menus, theme, width, height, out CanvasGroup group);
            Label("Title", panel.transform, theme, "travel.title", 48f, -34f, 700f, 56f, 38f, theme.Heading, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            Label("Hint", panel.transform, theme, "travel.hint", 48f, -112f, width - 96f, 44f, 18f, theme.MutedText, TextAlignmentOptions.TopLeft, FontStyles.Normal, true);
            TMP_Text food = Label("Food", panel.transform, theme, string.Empty, width - 48f - 360f, -40f, 360f, 44f, 20f, theme.Accent, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            Button[] rows = new Button[TravelRows]; TMP_Text[] names = new TMP_Text[TravelRows], costs = new TMP_Text[TravelRows];
            for (int i = 0; i < TravelRows; i++)
            {
                rows[i] = MenuButton("Stone" + i, panel.transform, theme, string.Empty, 48f, -166f - i * 72f, width - 96f, 64f, 21f);
                names[i] = rows[i].GetComponentInChildren<TMP_Text>(true); names[i].alignment = TextAlignmentOptions.MidlineLeft; names[i].margin = new Vector4(22f, 0f, 300f, 0f);
                costs[i] = Label("Cost", rows[i].transform, theme, string.Empty, width - 96f - 330f, -8f, 310f, 48f, 19f, theme.Text, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            }
            Button close = MenuButton("Close", panel.transform, theme, "settings.close", width - 48f - 240f, -height + 96f, 240f, 64f, 21f);
            FastTravelScreen screen = panel.gameObject.AddComponent<FastTravelScreen>();
            screen.Configure(group, rows[0].gameObject);
            screen.ConfigureTravel(manager, network, veil, rows, names, costs, food, close);
            AddScreenOnce(manager, screen); screen.Hide();
        }

        // ------------------------------------------------------------------------------------------- tutorial card
        private static TutorialModal BuildTutorialModal(Transform menus, UIManager manager, UIThemeSO theme, GameBalanceSO balance)
        {
            const float width = 1180f, height = 780f, clipW = 672f, clipH = 380f;
            GameObject veil = Veil("TutorialBackdrop", menus, theme);
            Image panel = Window("TutorialCard", menus, theme, width, height, out CanvasGroup group);
            TMP_Text title = Label("Title", panel.transform, theme, string.Empty, 48f, -34f, width - 96f, 56f, 38f, theme.Heading, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            Image frame = GlassCard("ClipFrame", panel.transform, theme, UIStyle.Role.Cell, TopLeft, 40f, -112f, clipW + 16f, clipH + 16f);
            GameObject clipObject = new GameObject("Clip", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            clipObject.transform.SetParent(frame.transform, false);
            Image clip = clipObject.GetComponent<Image>(); clip.raycastTarget = false; clip.preserveAspect = true;
            Place(clip.rectTransform, 8f, -8f, clipW, clipH);
            TMP_Text body = Label("Body", panel.transform, theme, string.Empty, clipW + 88f, -120f, width - clipW - 136f, 380f, 21f, theme.Text, TextAlignmentOptions.TopLeft, FontStyles.Normal, true);
            GameObject[] caps = new GameObject[TutorialCaps]; TMP_Text[] keys = new TMP_Text[TutorialCaps], actions = new TMP_Text[TutorialCaps];
            for (int i = 0; i < TutorialCaps; i++)
            {
                float x = 40f + i * 182f;
                Image cap = GlassCard("Key" + i, panel.transform, theme, UIStyle.Role.Cell, TopLeft, x, -530f, 170f, 70f);
                keys[i] = Label("Letter", cap.transform, theme, string.Empty, 0f, 0f, 170f, 70f, 26f, theme.Text, TextAlignmentOptions.Center, FontStyles.Bold);
                actions[i] = Label("Action", cap.transform, theme, string.Empty, -6f, -76f, 182f, 56f, 16f, theme.MutedText, TextAlignmentOptions.Top, FontStyles.Normal, true);
                caps[i] = cap.gameObject;
            }
            Button ok = MenuButton("Confirm", panel.transform, theme, "tutorial.confirm", width - 48f - 320f, -height + 104f, 320f, 72f, 24f);
            TutorialModal modal = panel.gameObject.AddComponent<TutorialModal>();
            modal.Configure(group, ok.gameObject);
            modal.ConfigureCard(manager, balance, veil, title, body, clip, ok, caps, keys, actions);
            AddScreenOnce(manager, modal); modal.Hide();
            return modal;
        }

        private static void AddScreenOnce(UIManager manager, UIScreen screen)
        {
            SerializedObject s = new SerializedObject(manager); SerializedProperty views = s.FindProperty("screens");
            for (int i = views.arraySize - 1; i >= 0; i--) if (views.GetArrayElementAtIndex(i).objectReferenceValue == null) views.DeleteArrayElementAtIndex(i);
            int index = views.arraySize; views.arraySize++;
            views.GetArrayElementAtIndex(index).objectReferenceValue = screen; s.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------------------------------- strings
        private static void AddWayfindingStrings()
        {
            LocalizationTableSO table = AssetDatabase.LoadAssetAtPath<LocalizationTableSO>(UIBuilder.StringsPath);
            SerializedObject s = new SerializedObject(table); SerializedProperty e = s.FindProperty("entries");
            // ---- quests: every layer ends by finding the way down to the next one
            SetEntry(e, "quest.objective.10", "Encuentra: {0}", "Find: {0}");
            Quest(e, "q_way_down", "El camino de bajada", "La garganta empieza al pie de la rampa, al este del pueblo. Baja hasta la piedra de paso que hay junto al campamento: desde allí podrás volver cuando quieras.", "The way down", "The gorge begins at the foot of the ramp, east of the village. Walk down to the waystone beside the camp: from there you can always come back.");
            Quest(e, "q_gorge_floor", "El paso a la Selva", "En el fondo de la garganta, al otro lado del pueblo, una cueva baja hacia la Selva Llorosa. Encuéntrala: es el camino a la siguiente capa.", "The way to the Jungle", "On the gorge floor, across from the village, a cave leads down to the Weeping Jungle. Find it: it is the way to the next layer.");
            Quest(e, "q_canopy_waystone", "La piedra de la Selva", "Junto a la salida de la cueva hay una piedra de paso. Despiértala para poder volver a la Selva sin repetir el descenso.", "The Jungle waystone", "A waystone stands by the cave exit. Wake it so you can return to the Jungle without repeating the descent.");
            Quest(e, "q_true_axe", "Un hacha de verdad", "Los árboles grandes de la selva no ceden ante un hacha improvisada. Forja un hacha en la herrería.", "A real axe", "The jungle's great trees will not yield to an improvised axe. Forge an axe at the smithy.");
            Quest(e, "q_jungle_timber", "Madera de la selva", "El pueblo necesita vigas que aguanten la humedad. Tala madera en la selva y tráela contigo.", "Jungle timber", "The village needs beams that can stand the damp. Chop wood in the jungle and carry it back.");
            Quest(e, "q_canopy_floor", "La brecha del Calor", "Al fondo de la selva, la pared se abre hacia la Cuenca Abrasada. Encuentra la brecha: es el camino a la siguiente capa.", "The breach of Heat", "At the bottom of the jungle the wall opens onto the Scorched Basin. Find the breach: it is the way to the next layer.");
            // ---- places
            SetEntry(e, "place.passage_0", "la cueva hacia la Selva", "the cave to the Jungle");
            SetEntry(e, "place.passage_1", "la brecha hacia la Cuenca", "the breach to the Basin");
            SetEntry(e, "place.passage_2", "la sima hacia las Cavernas", "the sinkhole to the Caverns");
            SetEntry(e, "place.passage_3", "la sima hacia la Pradera", "the sinkhole to the Meadow");
            SetEntry(e, "place.passage_4", "la sima hacia el Latido", "the sinkhole to the Heartbeat");
            string[] es = { "Piedra de Frostpine", "Piedra de la Garganta", "Piedra de la Selva", "Piedra de la Cuenca", "Piedra de las Cavernas", "Piedra de la Pradera", "Piedra del Latido" };
            string[] en = { "Frostpine stone", "Gorge stone", "Jungle stone", "Basin stone", "Caverns stone", "Meadow stone", "Heartbeat stone" };
            for (int i = 0; i < WaystoneIds.Length; i++) SetEntry(e, "place." + WaystoneIds[i], es[i], en[i]);
            // ---- travel
            SetEntry(e, "travel.use", "[E] Piedra de paso: viajar", "[E] Waystone: travel");
            SetEntry(e, "travel.title", "Piedras de paso", "Waystones");
            SetEntry(e, "travel.hint", "Bajar no cuesta nada. Subir cansa: cada capa que subes come comida de tu mochila.", "Going down is free. Climbing tires you: every layer you climb eats food from your backpack.");
            SetEntry(e, "travel.food", "Comida en la mochila: {0}", "Food in backpack: {0}");
            SetEntry(e, "travel.row", "{0}  ·  Capa {1}", "{0}  ·  Layer {1}");
            SetEntry(e, "travel.here", "Estás aquí", "You are here");
            SetEntry(e, "travel.free", "Gratis", "Free");
            SetEntry(e, "travel.cost", "Cuesta {0} de comida", "Costs {0} food");
            SetEntry(e, "travel.cost_short", "Faltan comida ({0})", "Not enough food ({0})");
            SetEntry(e, "travel.no_food", "No llevas comida suficiente para subir.", "You do not carry enough food to climb.");
            SetEntry(e, "travel.discovered", "Nueva piedra de paso despertada", "New waystone awakened");
            SetEntry(e, "travel.arrived", "Has llegado", "You have arrived");
            // ---- tutorial card
            SetEntry(e, "tutorial.confirm", "Entendido", "Got it");
            Tut(e, "tutorial.chop", "Talar", "Mantén pulsado para talar con el hacha. Cada golpe da madera y el árbol cae al final. Los árboles grandes aguantan más y algunos piden un hacha forjada.", "Chopping", "Hold to chop with the axe. Every swing gives wood and the tree falls in the end. Big trees take more swings and some need a forged axe.", "[E] Talar (mantén)", "[E] Chop (hold)");
            Tut(e, "tutorial.compass", "Brújula", "Abajo a la derecha tienes la brújula. Pulsa V y aparecerá un rombo hacia el objetivo de tu encargo, con la distancia que falta.", "Compass", "The compass sits at the bottom right. Press V and a diamond points at your quest's objective, with the distance left.", "[V] Mostrar objetivo", "[V] Show objective");
            Tut(e, "tutorial.travel", "Piedras de paso", "Hay una piedra en el pueblo y otra al empezar cada capa. Acércate para despertarla y úsala para viajar entre las que conoces. Bajar es gratis; subir gasta comida.", "Waystones", "There is one stone in the village and one at the start of every layer. Walk up to wake it and use it to travel between the ones you know. Going down is free; climbing costs food.", "[E] Viajar", "[E] Travel");
            string[][] caps =
            {
                new[] { "tutorial.move", "WASD=Moverse|Shift=Correr|Espacio=Saltar|Ctrl=Agacharse|Ratón=Cámara", "WASD=Move|Shift=Sprint|Space=Jump|Ctrl=Crouch|Mouse=Camera" },
                new[] { "tutorial.climb", "Clic izq.=Agarrarse|WASD=Trepar|Espacio=Impulso|Q=Soltarse", "Left click=Grab|WASD=Climb|Space=Lunge|Q=Let go" },
                new[] { "tutorial.stamina", "Suelo firme=Recupera|Pitón=Descansa", "Solid ground=Recover|Piton=Rest" },
                new[] { "tutorial.piton", "P=Clavar pitón|WASD=Bajar despacio", "P=Drive piton|WASD=Lower slowly" },
                new[] { "tutorial.slide", "WASD=Dirigir|Espacio=Saltar", "WASD=Steer|Space=Jump" },
                new[] { "tutorial.gather", "E=Extraer|Rueda=Herramienta", "E=Extract|Wheel=Tool" },
                new[] { "tutorial.chop", "E=Talar (mantén)|Rueda=Herramienta", "E=Chop (hold)|Wheel=Tool" },
                new[] { "tutorial.combat", "Clic der.=Atacar|Ratón=Apuntar|R=Arma|Q=Esquivar", "Right click=Attack|Mouse=Aim|R=Weapon|Q=Dodge" },
                new[] { "tutorial.camp", "E=Campamento", "E=Camp" },
                new[] { "tutorial.cold", "Abrigo=Más calor|Fuego=Calor", "Clothing=Warmth|Fire=Heat" },
                new[] { "tutorial.inventory", "I=Mochila|1-4=Consumibles", "I=Backpack|1-4=Quick items" },
                new[] { "tutorial.compass", "V=Objetivo", "V=Objective" },
                new[] { "tutorial.travel", "E=Viajar|Bajar=Gratis|Subir=Comida", "E=Travel|Down=Free|Up=Food" },
                new[] { "tutorial.relic", "E=Extraer|Mercader=Vender", "E=Extract|Merchant=Sell" },
            };
            foreach (string[] row in caps) SetEntry(e, row[0] + ".caps", row[1], row[2]);
            s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(table);
        }
    }
}
