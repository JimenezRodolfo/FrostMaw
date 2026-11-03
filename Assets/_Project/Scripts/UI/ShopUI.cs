using Abyss.Core;
using Abyss.Systems;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Abyss.UI
{
    /// <summary>Event-driven city service view with fixed rows and paged tailor recipes.</summary>
    public sealed class ShopUI : UIScreen
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Persistent city NPCs.")] private HubEconomyTrader[] traders;
        [SerializeField, Tooltip("Screen stack.")] private UIManager manager;
        [SerializeField, Tooltip("Title, greeting, wallet and page labels.")] private TMP_Text title, greeting, wallet, pageLabel;
        [SerializeField, Tooltip("Backpack command cells.")] private ShopCell[] backpack;
        [SerializeField, Tooltip("Offer, armor repair or tailor cells.")] private ShopCell[] services;
        [SerializeField, Tooltip("Previous page, next page and close.")] private Button previous, next, close;
        [SerializeField, Tooltip("Full-screen background.")] private GameObject backdrop;
        [SerializeField, Tooltip("NPC portrait and unscaled reveal.")] private PortraitDialogueController dialogue;
        [SerializeField, Tooltip("Story NPC guidance and contextual help.")] private TMP_Text storyPanel, serviceHelp;
        private GameEvents events;
        private LocalizationService localization;
        private HubEconomyTrader trader;
        private CraftingManager crafting;
        private EquipmentComponent equipment;
        private readonly int[] recipeIndices = new int[128];
        private int recipeCount, page;
        /// <summary>Current city service, or null before the first interaction.</summary>
        public HubEconomyTrader CurrentTrader => trader;
        /// <summary>Wires generated city service presentation.</summary>
        public void ConfigureShop(HubEconomyTrader[] npcs, UIManager stack, TMP_Text heading, TMP_Text dialogue, TMP_Text currency, TMP_Text pages, ShopCell[] pack, ShopCell[] commands, Button back, Button forward, Button exit, GameObject shade)
        { traders = npcs; manager = stack; title = heading; greeting = dialogue; wallet = currency; pageLabel = pages; backpack = pack; services = commands; previous = back; next = forward; close = exit; backdrop = shade; }
        /// <summary>Wires the NPC portrait and dialogue extension.</summary>
        public void ConfigureDialogue(PortraitDialogueController controller) => dialogue = controller;
        /// <summary>Wires noncommercial NPC guidance to the existing dialogue screen.</summary>
        public void ConfigureNarrative(TMP_Text guide, TMP_Text hint) { storyPanel = guide; serviceHelp = hint; }
        private void Awake() => events = GameBootstrap.Instance.Events;
        private void OnEnable()
        {
            events.TraderOpened += OpenTrader; events.InventoryChanged += Refresh; events.EquipmentChanged += Refresh;
            events.EconomyChanged += Refresh; events.CraftingChanged += Refresh; events.PlayerDied += Close;
            if (GameBootstrap.Instance.Services.TryGet(out localization)) localization.Changed += OnLanguage;
            previous.onClick.AddListener(Previous); next.onClick.AddListener(Next); close.onClick.AddListener(Close);
        }
        private void OnDisable()
        {
            if (events == null) return;
            events.TraderOpened -= OpenTrader; events.InventoryChanged -= Refresh; events.EquipmentChanged -= Refresh;
            events.EconomyChanged -= Refresh; events.CraftingChanged -= Refresh; events.PlayerDied -= Close;
            if (localization != null) localization.Changed -= OnLanguage;
            previous.onClick.RemoveListener(Previous); next.onClick.RemoveListener(Next); close.onClick.RemoveListener(Close);
        }
        private void OpenTrader(string id)
        {
            for (int i = 0; i < traders.Length; i++) if (traders[i].Definition.TraderId == id)
            {
                if (traders[i].Definition.Kind == TraderKind.Elder && GameBootstrap.Instance.Services.TryGet(out CampaignController _)) { events.RaiseQuestBoardRequested(); return; } // Batch 9: the Elder gives quests
                trader = traders[i]; page = 0; crafting = trader.Inventory.GetComponent<CraftingManager>(); equipment = trader.Inventory.GetComponent<EquipmentComponent>();
                recipeCount = 0;
                for (int j = 0; j < crafting.RecipeCount && recipeCount < recipeIndices.Length; j++)
                { CraftingRecipeSO recipe = crafting.GetRecipe(j); if (!recipe.IsRepair && recipe.Result is ArmorItemSO) recipeIndices[recipeCount++] = j; }
                dialogue.Begin(trader.Definition.GreetingKey, trader.Definition.DetailKey, (int)trader.Definition.Kind + 1);
                manager.Push(this); Refresh(); return;
            }
        }
        protected override void OnOpen() { backdrop.SetActive(true); Refresh(); }
        protected override void OnClose() { if (backdrop != null) backdrop.SetActive(false); }
        private void OnLanguage() { dialogue.RefreshLanguage(); Refresh(); }
        private void Previous() { page = Mathf.Max(0, page - 1); Refresh(); }
        private void Next() { page++; Refresh(); }
        private void Close() { if (IsOpen) manager.Pop(); }
        private int ServiceCount => trader.Definition.Kind == TraderKind.Merchant ? trader.Definition.OfferCount : trader.Definition.Kind == TraderKind.Smith ? EquipmentComponent.SlotCount : trader.Definition.Kind == TraderKind.Tailor ? recipeCount : 0;
        private void Refresh()
        {
            if (!IsOpen || trader == null) return;
            title.text = Loc.Get(trader.Definition.NameKey);
            wallet.text = string.Format(Loc.Get("shop.wallet"), trader.Economy.Coins, trader.Economy.ResonancePoints);
            bool can = trader.CanTrade; TraderKind kind = trader.Definition.Kind; bool narrative = kind == TraderKind.Cartographer || kind == TraderKind.Elder;
            storyPanel.gameObject.SetActive(narrative); storyPanel.text = narrative ? Loc.Get(kind == TraderKind.Cartographer ? "story.map" : "story.history") : string.Empty;
            serviceHelp.text = Loc.Get(narrative ? "story.help" : "shop.help"); wallet.gameObject.SetActive(!narrative);
            previous.gameObject.SetActive(!narrative); next.gameObject.SetActive(!narrative); pageLabel.gameObject.SetActive(!narrative);
            for (int i = 0; i < backpack.Length; i++)
            {
                backpack[i].gameObject.SetActive(!narrative);
                ItemInstance item = trader.Inventory.GetSlot(i); int quote = kind == TraderKind.Merchant ? trader.QuoteSale(i) : kind == TraderKind.Smith ? trader.QuoteBackpackRepair(i) : 0;
                string text = item.IsEmpty ? Loc.Get("camp.empty") : string.Format(Loc.Get(kind == TraderKind.Smith ? "shop.repair_row" : "shop.sell_row"), Loc.Get(item.Data.NameKey), item.Amount, quote);
                backpack[i].Set(i, text, can && quote > 0 && (kind != TraderKind.Smith || trader.Economy.Coins >= quote));
            }
            int pages = Mathf.Max(1, Mathf.CeilToInt(ServiceCount / (float)services.Length)); page = Mathf.Clamp(page, 0, pages - 1);
            pageLabel.text = string.Format(Loc.Get("shop.page"), page + 1, pages); previous.interactable = page > 0; next.interactable = page + 1 < pages;
            for (int i = 0; i < services.Length; i++)
            {
                services[i].gameObject.SetActive(!narrative);
                int index = page * services.Length + i; string text = Loc.Get("camp.empty"); bool available = false; int command = index;
                if (index < ServiceCount)
                {
                    if (kind == TraderKind.Merchant)
                    { TraderOffer offer = trader.Definition.GetOffer(index); text = string.Format(Loc.Get("shop.buy_row"), Loc.Get(offer.item.NameKey), offer.amount, offer.price); available = can && trader.Economy.Coins >= offer.price && trader.Inventory.CanAdd(offer.item, offer.amount); }
                    else if (kind == TraderKind.Smith)
                    { ArmorInstance piece = equipment.GetPiece((EquipmentSlot)index); int cost = trader.QuoteWornRepair((EquipmentSlot)index); text = piece.IsEmpty ? Loc.Get("camp.empty") : string.Format(Loc.Get("shop.repair_row"), Loc.Get(piece.Data.NameKey), 1, cost); available = can && cost > 0 && trader.Economy.Coins >= cost; }
                    else
                    { command = recipeIndices[index]; CraftingRecipeSO recipe = crafting.GetRecipe(command); text = string.Format(Loc.Get("shop.tailor_row"), Loc.Get(recipe.Result.NameKey), IngredientText(recipe)); available = can && crafting.CanCraft(recipe); }
                }
                services[i].Set(command, text, available);
            }
        }
        private static string IngredientText(CraftingRecipeSO recipe)
        {
            string result = string.Empty;
            for (int i = 0; i < recipe.IngredientCount; i++)
            { Ingredient ingredient = recipe.GetIngredient(i); if (i > 0) result += Loc.Get("shop.separator"); result += string.Format(Loc.Get("shop.ingredient"), Loc.Get(ingredient.item.NameKey), ingredient.amount); }
            return result;
        }
        /// <summary>Routes one fixed row command to the current gameplay service.</summary>
        public void Execute(int index, bool serviceColumn)
        {
            if (trader == null) return; bool success;
            if (!serviceColumn) success = trader.Definition.Kind == TraderKind.Merchant ? trader.Sell(index) : trader.Definition.Kind == TraderKind.Smith && trader.RepairBackpack(index);
            else success = trader.Definition.Kind == TraderKind.Merchant ? trader.Buy(index) : trader.Definition.Kind == TraderKind.Smith ? trader.RepairWorn((EquipmentSlot)index) : trader.CraftArmor(index);
            if (!success) events.RaiseNotification("shop.failed"); Refresh();
        }
    }
}



