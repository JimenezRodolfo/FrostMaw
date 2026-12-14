using System;
using System.Collections;
using System.IO;
using Abyss.Core;
using Abyss.EditorTools;
using Abyss.Player;
using Abyss.Systems;
using Abyss.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;
using Object = UnityEngine.Object;
namespace Abyss.Tests
{
    public sealed partial class Batch4ExpeditionTests
    {
        /// <summary>Reviews the forge in a fresh scene to avoid repeated offscreen canvas conversion artifacts.</summary>
        [UnityTest]
        public IEnumerator ReviewSmithService()
        {
            HubEconomyTrader smith = Trader(TraderKind.Smith); yield return Approach(smith); equipment.SetCondition(0.5f);
            Assert.That(smith.Open(), Is.True); for (int i = 0; i < 8; i++) yield return null;
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
                Batch3ReviewRenderer.Capture(Path.GetFullPath(Path.Combine(Application.dataPath, "../Batch4EconomyReview/smith.png")));
        }
        /// <summary>Reviews the tailor in a fresh scene to avoid repeated offscreen canvas conversion artifacts.</summary>
        [UnityTest]
        public IEnumerator ReviewTailorService()
        {
            HubEconomyTrader tailor = Trader(TraderKind.Tailor); yield return Approach(tailor);
            inventory.TryAdd(inventory.ResolveItem("wolf_pelt"), 5); inventory.TryAdd(inventory.ResolveItem("wood"), 5); inventory.TryAdd(inventory.ResolveItem("quartz"), 5);
            Assert.That(tailor.Open(), Is.True); for (int i = 0; i < 8; i++) yield return null;
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
                Batch3ReviewRenderer.Capture(Path.GetFullPath(Path.Combine(Application.dataPath, "../Batch4EconomyReview/tailor.png")));
        }
        private HubEconomyTrader Trader(TraderKind kind)
        {
            HubEconomyTrader[] all = Object.FindObjectsByType<HubEconomyTrader>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++) if (all[i].Definition.Kind == kind) return all[i];
            Assert.Fail("City service not generated."); return null;
        }
        private IEnumerator Approach(HubEconomyTrader trader)
        { Teleport(trader.transform.position + Vector3.back * (GameBootstrap.Instance.Balance.InteractionRadius * 0.85f) + Vector3.up * 0.1f); yield return Ready(); Assert.That(trader.CanTrade, Is.True, $"active={trader.isActiveAndEnabled} dead={vitals.IsDead} time={Time.timeScale} busy={inventory.GetComponent<CraftingManager>().IsBusy} distance={Vector3.Distance(inventory.transform.position, trader.transform.position)} radius={GameBootstrap.Instance.Balance.InteractionRadius} sameInventory={trader.Inventory == inventory} pos={inventory.transform.position} npc={trader.transform.position}"); }
        /// <summary>Original depth determines price and failures never partially charge, sell or grant.</summary>
        [UnityTest]
        public IEnumerator CitySalesPurchasesCapacityAndOverflowAreAtomic()
        {
            HubEconomyTrader trader = Trader(TraderKind.Merchant); yield return Approach(trader);
            EconomyComponent wallet = trader.Economy; int starting = wallet.Coins;
            ItemDataSO relic = inventory.ResolveItem("bronze_relic");
            Assert.That(inventory.TryAdd(relic, 6, 500f), Is.True); int index = inventory.Find(relic);
            int price = trader.QuoteSale(index); Assert.That(price, Is.EqualTo(50)); // one relic per sale (playtest 5)
            Assert.That(trader.Sell(inventory.SelectedToolIndex), Is.False);
            int observed = -1; Action observer = () => observed = wallet.Coins;
            GameBootstrap.Instance.Events.InventoryChanged += observer;
            Assert.That(trader.Sell(index), Is.True); GameBootstrap.Instance.Events.InventoryChanged -= observer;
            Assert.That(observed, Is.EqualTo(starting + price)); Assert.That(wallet.HasSold(relic.ItemId), Is.True);
            Assert.That(wallet.HasExtracted(relic.ItemId), Is.False); Assert.That(wallet.ResonancePoints, Is.EqualTo(1));
            for (int i = 0; i < 5; i++) Assert.That(trader.Sell(index), Is.True);
            Assert.That(inventory.Count(relic), Is.Zero); price *= 6;
            Assert.That(trader.Sell(index), Is.False); Assert.That(wallet.Coins, Is.EqualTo(starting + price));
            TraderOffer offer = trader.Definition.GetOffer(0); int water = inventory.Count(offer.item);
            Assert.That(trader.Buy(0), Is.True); Assert.That(wallet.Coins, Is.EqualTo(starting + price - offer.price)); Assert.That(inventory.Count(offer.item), Is.EqualTo(water + offer.amount));
            Assert.That(trader.Buy(-1), Is.False);
            ItemDataSO tool = inventory.SelectedTool.Data;
            while (inventory.TryAdd(tool, 1)) { }
            int toolOffer = -1; for (int i = 0; i < trader.Definition.OfferCount; i++) if (trader.Definition.GetOffer(i).item == tool) toolOffer = i;
            string before = JsonUtility.ToJson(session.CaptureState());
            Assert.That(trader.Buy(toolOffer), Is.False); Assert.That(JsonUtility.ToJson(session.CaptureState()), Is.EqualTo(before));
            ExpeditionSaveData poor = session.CaptureState(); poor.coins = 0; Assert.That(session.TryApplyState(poor), Is.True);
            before = JsonUtility.ToJson(session.CaptureState()); Assert.That(trader.Buy(0), Is.False); Assert.That(JsonUtility.ToJson(session.CaptureState()), Is.EqualTo(before));
            for (int i = 0; i < inventory.SlotCount; i++) if (!inventory.GetSlot(i).IsEmpty) inventory.ConsumeSlot(i);
            Assert.That(inventory.TryAdd(relic, 1, 1000f), Is.True); index = inventory.Find(relic);
            ExpeditionSaveData rich = session.CaptureState(); rich.coins = int.MaxValue; Assert.That(session.TryApplyState(rich), Is.True);
            before = JsonUtility.ToJson(session.CaptureState()); Assert.That(trader.Sell(index), Is.False); Assert.That(JsonUtility.ToJson(session.CaptureState()), Is.EqualTo(before));
        }
        /// <summary>Forge restores custom durability caps and retained broken armor only after a complete payment.</summary>
        [UnityTest]
        public IEnumerator ForgeRepairsCraftedCapsAndRejectsDeadOrRemoteTrades()
        {
            HubEconomyTrader smith = Trader(TraderKind.Smith); yield return Approach(smith); CustomizeTool();
            ExpeditionSaveData data = session.CaptureState(); data.coins = 5000; Assert.That(session.TryApplyState(data), Is.True);
            int slot = inventory.SelectedToolIndex, cost = smith.QuoteBackpackRepair(slot), coins = smith.Economy.Coins;
            float cap = inventory.SelectedTool.MaximumDurability; Assert.That(smith.RepairBackpack(slot), Is.True);
            Assert.That(inventory.SelectedTool.CurrentDurability, Is.EqualTo(cap)); Assert.That(smith.Economy.Coins, Is.EqualTo(coins - cost));
            Assert.That(smith.RepairBackpack(slot), Is.False);
            equipment.SetCondition(0f); coins = smith.Economy.Coins; cost = smith.QuoteWornRepair(EquipmentSlot.Torso);
            Assert.That(smith.RepairWorn(EquipmentSlot.Torso), Is.True); Assert.That(smith.Economy.Coins, Is.EqualTo(coins - cost)); Assert.That(equipment.GetPiece(EquipmentSlot.Torso).Condition, Is.EqualTo(1f));
            Assert.That(smith.RepairWorn((EquipmentSlot)99), Is.False);
            Teleport(session.GetCamp(0).SpawnPosition); yield return Ready(); Assert.That(smith.RepairWorn(EquipmentSlot.Head), Is.False);
            yield return Approach(smith); vitals.ApplyDamage(10000f); Assert.That(smith.RepairWorn(EquipmentSlot.Head), Is.False); Assert.That(smith.Open(), Is.False);
        }
        /// <summary>Only successful world extraction earns the first reward, which survives save/load and duplicate notifications.</summary>
        [UnityTest]
        public IEnumerator RelicExtractionLedgerPersistsAndRejectsUnknownEntries()
        {
            EconomyComponent wallet = Trader(TraderKind.Merchant).Economy;
            GameObject root = GameObject.CreatePrimitive(PrimitiveType.Cube); root.SetActive(false); root.transform.position = inventory.transform.position;
            ExtractableNode node = root.AddComponent<ExtractableNode>(); node.Configure(AssetDatabase.LoadAssetAtPath<ResourceNodeSO>(SOGenerators.NodesPath + "relic.asset"), root.GetComponent<Renderer>()); root.SetActive(true);
            try
            {
                bool extracted = node.TryExtract(inventory, inventory.GetComponent<StaminaComponent>(), inventory.GetComponent<EquipmentDegradationHandler>(), vitals, GameBootstrap.Instance.Balance);
                Assert.That(extracted, Is.True); Assert.That(wallet.ResonancePoints, Is.EqualTo(GameBootstrap.Instance.Balance.FirstRelicResonance));
                Assert.That(wallet.HasExtracted("bronze_relic"), Is.True);
                GameBootstrap.Instance.Events.RaiseRelicExtracted("bronze_relic"); GameBootstrap.Instance.Events.RaiseRelicExtracted("unknown");
                Assert.That(wallet.ResonancePoints, Is.EqualTo(1));
                yield return Found(0); Assert.That(session.SaveNow(), Is.True);
                ExpeditionSaveData saved = session.CaptureState(), reset = session.CaptureState(); reset.resonancePoints = 0; reset.extractedRelicIds = Array.Empty<string>(); Assert.That(session.TryApplyState(reset), Is.True);
                Assert.That(session.LoadNow(), Is.True); Assert.That(wallet.HasExtracted("bronze_relic"), Is.True); Assert.That(wallet.ResonancePoints, Is.EqualTo(1));
                GameBootstrap.Instance.Events.RaiseRelicExtracted("bronze_relic"); Assert.That(wallet.ResonancePoints, Is.EqualTo(1));
                string before = JsonUtility.ToJson(session.CaptureState());
                saved.extractedRelicIds = new[] { "wood" }; Assert.That(session.TryApplyState(saved), Is.False);
                saved.extractedRelicIds = new[] { "bronze_relic", "bronze_relic" }; Assert.That(session.TryApplyState(saved), Is.False);
                saved.extractedRelicIds = new[] { "bronze_relic" }; saved.soldRelicIds = new[] { "unknown" }; Assert.That(session.TryApplyState(saved), Is.False);
                Assert.That(JsonUtility.ToJson(session.CaptureState()), Is.EqualTo(before));
            }
            finally { Object.Destroy(root); }
        }
        /// <summary>Tailor uses the existing timed city recipe with atomic completion and no coins spent on cancellation.</summary>
        [UnityTest]
        public IEnumerator TailorCraftsOnlyArmorAndCancelsWhenLeavingCityStation()
        {
            HubEconomyTrader tailor = Trader(TraderKind.Tailor); yield return Approach(tailor);
            CraftingManager jobs = inventory.GetComponent<CraftingManager>(); int recipe = -1, nonArmor = -1;
            ItemDataSO target = inventory.ResolveItem("city_head");
            for (int i = 0; i < jobs.RecipeCount; i++) { if (jobs.GetRecipe(i).Result == target) recipe = i; if (jobs.GetRecipe(i).Result == inventory.ResolveItem("bandage")) nonArmor = i; }
            Assert.That(inventory.TryAdd(inventory.ResolveItem("wolf_pelt"), 2), Is.True); Assert.That(inventory.TryAdd(inventory.ResolveItem("wood"), 2), Is.True);
            Assert.That(jobs.Station, Is.EqualTo(CraftingStation.City)); Assert.That(tailor.CraftArmor(nonArmor), Is.False);
            int coins = tailor.Economy.Coins, pelts = inventory.Count(inventory.ResolveItem("wolf_pelt"));
            Assert.That(tailor.CraftArmor(recipe), Is.True); Assert.That(tailor.CraftArmor(recipe), Is.False); jobs.SetStation(CraftingStation.Backpack);
            Assert.That(jobs.IsBusy, Is.False); Assert.That(inventory.Count(inventory.ResolveItem("wolf_pelt")), Is.EqualTo(pelts));
            jobs.SetStation(CraftingStation.City); Assert.That(tailor.CraftArmor(recipe), Is.True); jobs.Simulate(10f);
            Assert.That(inventory.Count(target), Is.EqualTo(1)); Assert.That(tailor.Economy.Coins, Is.EqualTo(coins));
        }
        /// <summary>Actual E opens the merchant, pointer purchases/sales work and the full-HD service view renders.</summary>
        [UnityTest]
        public IEnumerator ActualMerchantInputPointerAndShopReview()
        {
            HubEconomyTrader merchant = Trader(TraderKind.Merchant); yield return Approach(merchant);
            previousUpdate = InputSystem.settings.updateMode; previousBackground = InputSystem.settings.backgroundBehavior; previousEditor = InputSystem.settings.editorInputBehaviorInPlayMode;
            inputOverridden = true; InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>(); InputSystem.EnableDevice(keyboard);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E)); InputSystem.Update(); yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); InputSystem.Update(); yield return null;
            ShopUI screen = Object.FindAnyObjectByType<ShopUI>(); Assert.That(screen.IsOpen, Is.True); Assert.That(screen.CurrentTrader, Is.SameAs(merchant));
            TraderOffer offer = merchant.Definition.GetOffer(0); int coins = merchant.Economy.Coins, count = inventory.Count(offer.item);
            Canvas.ForceUpdateCanvases(); yield return null; yield return null;
            Transform buy = screen.transform.Find("Service_0");
            Assert.That(buy.GetComponent<Button>().interactable, Is.True, $"can={merchant.CanTrade} wallet={merchant.Economy.Coins}");
            RectTransform rect = (RectTransform)buy; Vector2 point = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
            List<RaycastResult> hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
            string raycast = string.Empty; foreach (RaycastResult hit in hits) raycast += hit.gameObject.name + "/";
            yield return ClickCamp(buy);
            Assert.That(merchant.Economy.Coins, Is.EqualTo(coins - offer.price), $"hits={raycast} point={point} can={merchant.CanTrade}"); Assert.That(inventory.Count(offer.item), Is.EqualTo(count + 1));
            ItemDataSO relic = inventory.ResolveItem("bronze_relic"); Assert.That(inventory.TryAdd(relic, 1, 700f), Is.True); int index = inventory.Find(relic), price = merchant.QuoteSale(index); coins = merchant.Economy.Coins;
            yield return ClickCamp(screen.transform.Find("TradePack_" + index)); Assert.That(merchant.Economy.Coins, Is.EqualTo(coins + price)); Assert.That(inventory.Count(relic), Is.Zero);
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            { string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../Batch4EconomyReview")); Directory.CreateDirectory(directory); Batch3ReviewRenderer.Capture(Path.Combine(directory, "merchant.png")); }
            yield return null; Canvas.ForceUpdateCanvases(); yield return null;
            ui.CloseAll(); HubEconomyTrader smith = Trader(TraderKind.Smith); yield return Approach(smith);
            equipment.SetCondition(0.5f); Assert.That(smith.Open(), Is.True); yield return null;
            coins = smith.Economy.Coins; int repair = smith.QuoteWornRepair(EquipmentSlot.Head);
            Canvas.ForceUpdateCanvases(); yield return ClickCamp(screen.transform.Find("Service_0"));
            Assert.That(smith.Economy.Coins, Is.EqualTo(coins - repair)); Assert.That(equipment.GetPiece(EquipmentSlot.Head).Condition, Is.EqualTo(1f));

            yield return null; Canvas.ForceUpdateCanvases(); yield return null;
            ui.CloseAll(); HubEconomyTrader tailor = Trader(TraderKind.Tailor); yield return Approach(tailor);
            Assert.That(inventory.TryAdd(inventory.ResolveItem("wolf_pelt"), 5), Is.True); Assert.That(inventory.TryAdd(inventory.ResolveItem("wood"), 5), Is.True); Assert.That(inventory.TryAdd(inventory.ResolveItem("quartz"), 5), Is.True);
            CraftingManager jobs = inventory.GetComponent<CraftingManager>(); CraftingRecipeSO first = null;
            for (int i = 0; i < jobs.RecipeCount; i++) if (!jobs.GetRecipe(i).IsRepair && jobs.GetRecipe(i).Result is ArmorItemSO) { first = jobs.GetRecipe(i); break; }
            Assert.That(first, Is.Not.Null);
            for (int i = 0; i < first.IngredientCount; i++)
            { Ingredient need = first.GetIngredient(i); int missing = need.amount - inventory.Count(need.item); if (missing > 0) Assert.That(inventory.TryAdd(need.item, missing), Is.True); }
            count = inventory.Count(first.Result); Assert.That(tailor.Open(), Is.True); yield return null;
            Canvas.ForceUpdateCanvases(); yield return ClickCamp(screen.transform.Find("Service_0")); Assert.That(jobs.IsBusy, Is.True);
            jobs.Simulate(first.Seconds + 1f); Assert.That(inventory.Count(first.Result), Is.EqualTo(count + first.ResultAmount));

            yield return null;
        }
    }
}






