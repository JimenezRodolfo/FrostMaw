using Abyss.Core;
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
        private static void BuildHubEconomy(GameObject generated, GameObject rig, Transform player, GameBalanceSO balance, UIThemeSO theme)
        {
            InventoryComponent inventory = player.GetComponent<InventoryComponent>();
            EconomyComponent economy = player.gameObject.AddComponent<EconomyComponent>(); economy.Configure(balance, inventory);
            HubEconomyTrader[] traders = new HubEconomyTrader[5]; string[] ids = { "merchant", "smith", "tailor", "cartographer", "elder" };
            for (int i = 0; i < traders.Length; i++)
            {
                GameObject npc = new GameObject("NPC_" + ids[i]); npc.transform.SetParent(generated.transform, false);
                npc.transform.position = i < 3 ? new Vector3(-6f + i * 6f, 0f, balance.ShaftRadius + 9f) : new Vector3(i == 3 ? -10f : 10f, 0f, balance.ShaftRadius + 6.8f);
                Primitive("Body", PrimitiveType.Capsule, npc.transform, Vector3.up, new Vector3(0.75f, 1f, 0.75f), EnsureMaterial("Npc_" + ids[i], theme.LayerAccent(i + 1)), Constants.InteractableLayer);
                Primitive("ServiceStand", PrimitiveType.Cube, npc.transform, new Vector3(0f, 0.4f, -0.8f), new Vector3(1.4f, 0.8f, 0.6f), EnsureMaterial("CampStone", theme.Panel), Constants.InteractableLayer);
                TraderDefinitionSO data = AssetDatabase.LoadAssetAtPath<TraderDefinitionSO>(SOGenerators.TradersPath + ids[i] + ".asset");
                traders[i] = npc.AddComponent<HubEconomyTrader>(); traders[i].Configure(data, balance, inventory, economy, player.GetComponent<EquipmentComponent>(), player.GetComponent<VitalsComponent>(), player.GetComponent<CraftingManager>());
                BuildNpcMarker(npc.transform, rig.GetComponentInChildren<Camera>(true), data, theme);
                if (i == 2) npc.AddComponent<CraftingStationPoint>().Configure(CraftingStation.City);
            }
            player.gameObject.AddComponent<HubInteractionController>().Configure(traders, AssetDatabase.LoadAssetAtPath<InputActionAsset>(UIBuilder.ActionsPath));
            BuildShopMenu(rig, traders, balance, theme);
        }
        private static void BuildShopMenu(GameObject rig, HubEconomyTrader[] traders, GameBalanceSO balance, UIThemeSO theme)
        {
            UIManager manager = rig.GetComponent<UIManager>(); Transform parent = rig.GetComponentInChildren<InventoryUI>(true).transform.parent;
            Image backdrop = UIBuilder.CreatePanel("ShopBackdrop", parent, theme); backdrop.rectTransform.anchorMin = Vector2.zero; backdrop.rectTransform.anchorMax = Vector2.one;
            backdrop.rectTransform.offsetMin = backdrop.rectTransform.offsetMax = Vector2.zero; backdrop.gameObject.SetActive(false);
            Image panel = UIBuilder.CreatePanel("ShopMenu", parent, theme); RectTransform rect = panel.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * 0.5f; rect.anchoredPosition = Vector2.zero; rect.sizeDelta = new Vector2(1805f, 972f);
            panel.gameObject.AddComponent<UIFitWithinParent>().Configure((RectTransform)parent, rect.sizeDelta);
            CanvasGroup group = panel.gameObject.AddComponent<CanvasGroup>(); ShopUI screen = panel.gameObject.AddComponent<ShopUI>();
            TMP_Text title = DynamicShopLabel("Title", panel.transform, theme, 30f, -20f, 1200f, 45f);
            TMP_Text wallet = DynamicShopLabel("Wallet", panel.transform, theme, 1120f, -20f, 640f, 45f);
            TMP_Text greeting = DynamicShopLabel("Greeting", panel.transform, theme, 30f, -80f, 1730f, 90f);
            TMP_Text serviceHelp = DynamicShopLabel("Help", panel.transform, theme, 30f, -170f, 1730f, 45f);
            TMP_Text story = DynamicShopLabel("StoryGuide", panel.transform, theme, 120f, -250f, 1560f, 560f); story.enableAutoSizing = true; story.fontSizeMin = 18f; story.fontSizeMax = 27f; story.gameObject.SetActive(false);
            screen.ConfigureNarrative(story, serviceHelp);
            ShopCell[] pack = ShopCells(screen, panel.transform, theme, balance.InventorySlots, false);
            ShopCell[] commands = ShopCells(screen, panel.transform, theme, 12, true);
            Button previous = CampButton("Previous", "shop.previous", 30f, panel.transform, theme);
            TMP_Text pages = DynamicShopLabel("Page", panel.transform, theme, 480f, -880f, 280f, 55f);
            Button next = CampButton("Next", "shop.next", 800f, panel.transform, theme), close = CampButton("Close", "ui.close", 1335f, panel.transform, theme);
            screen.ConfigureDialogue(BuildPortrait(panel.transform, greeting, balance, theme));
            screen.Configure(group, close.gameObject); screen.ConfigureShop(traders, manager, title, greeting, wallet, pages, pack, commands, previous, next, close, backdrop.gameObject);
            TMP_Text[] labels = panel.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < labels.Length; i++) { Vector3 p = labels[i].transform.localPosition; p.z = -0.01f; labels[i].transform.localPosition = p; }
            SerializedObject s = new SerializedObject(manager); SerializedProperty screens = s.FindProperty("screens"); int size = screens.arraySize; screens.arraySize++;
            screens.GetArrayElementAtIndex(size).objectReferenceValue = screen; s.ApplyModifiedPropertiesWithoutUndo(); screen.Hide();
        }
        private static TMP_Text DynamicShopLabel(string name, Transform parent, UIThemeSO theme, float x, float y, float width, float height)
        {
            TMP_Text label = SurvivalLabel(name, parent, theme, string.Empty, x, y, width, height);
            Object.DestroyImmediate(label.GetComponent<UILocalizedLabel>()); return label;
        }
        private static ShopCell[] ShopCells(ShopUI screen, Transform parent, UIThemeSO theme, int count, bool services)
        {
            ShopCell[] cells = new ShopCell[count]; int columns = services ? 2 : 4;
            for (int i = 0; i < count; i++)
            {
                Button button = UIBuilder.CreateButton((services ? "Service_" : "TradePack_") + i, parent, theme, string.Empty);
                Place((RectTransform)button.transform, (services ? 1000f : 30f) + i % columns * (services ? 380f : 235f), -230f - i / columns * 102f, services ? 365f : 225f, 94f);
                TMP_Text text = button.GetComponentInChildren<TMP_Text>(); Object.DestroyImmediate(text.GetComponent<UILocalizedLabel>());
                text.enableAutoSizing = true; text.fontSizeMin = 12f; text.fontSizeMax = services ? 20f : 19f;
                cells[i] = button.gameObject.AddComponent<ShopCell>(); cells[i].Configure(screen, button, text, services);
            }
            return cells;
        }
        /// <summary>Adds city service text without replacing authored localization.</summary>
        public static void AddEconomyStrings()
        {
            LocalizationTableSO table = AssetDatabase.LoadAssetAtPath<LocalizationTableSO>(UIBuilder.StringsPath);
            SerializedObject s = new SerializedObject(table); SerializedProperty e = s.FindProperty("entries");
            AddEntry(e, "npc.merchant", "Mercader de Frostpine", "Frostpine Merchant"); AddEntry(e, "npc.smith", "Herrera de Frostpine", "Frostpine Smith"); AddEntry(e, "npc.tailor", "Sastre de Frostpine", "Frostpine Tailor");
            AddEntry(e, "dialogue.merchant", "Trae reliquias: cuanto más profundo su origen, más pago. Aquí puedes reponer suministros y ropa.", "Bring relics: the deeper their origin, the more I pay. Restock supplies and clothing here.");
            AddEntry(e, "dialogue.smith", "Conserva tus piezas rotas. Las reparo hasta su máximo original a cambio de monedas.", "Keep broken gear. I restore it to its original maximum for coins.");
            AddEntry(e, "dialogue.tailor", "Trae los ingredientes de la receta. Confecciono armaduras para tu próxima capa.", "Bring the recipe ingredients. I make armor for your next layer.");
            AddEntry(e, "shop.interact", "[E] Hablar / comerciar", "[E] Talk / trade");
            AddEntry(e, "shop.help", "Izquierda: vender reliquias o reparar mochila. Derecha: comprar, reparar equipo o confeccionar. El precio usa el origen de la reliquia.", "Left: sell relics or repair backpack. Right: buy, repair worn gear or tailor. Relic prices use extraction origin.");
            AddEntry(e, "shop.wallet", "Monedas: {0}   Resonancia: {1}", "Coins: {0}   Resonance: {1}");
            AddEntry(e, "shop.sell_row", "{0} ×{1}\nVender: {2}", "{0} ×{1}\nSell: {2}");
            AddEntry(e, "shop.repair_row", "{0}\nReparar: {2}", "{0}\nRepair: {2}");
            AddEntry(e, "shop.buy_row", "{0} ×{1}\nComprar: {2}", "{0} ×{1}\nBuy: {2}");
            AddEntry(e, "shop.tailor_row", "{0}\n{1}", "{0}\n{1}"); AddEntry(e, "shop.ingredient", "{0} ×{1}", "{0} ×{1}"); AddEntry(e, "shop.separator", ", ", ", ");
            AddEntry(e, "shop.page", "{0} / {1}", "{0} / {1}"); AddEntry(e, "shop.previous", "Anterior", "Previous"); AddEntry(e, "shop.next", "Siguiente", "Next");
            AddEntry(e, "shop.failed", "Operación no disponible: revisa monedas, espacio, ingredientes y distancia.", "Unavailable: check coins, capacity, ingredients and distance.");
            s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(table);
        }
    }
}


