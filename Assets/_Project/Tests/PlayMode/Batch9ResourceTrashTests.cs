using System;
using System.Collections;
using System.Collections.Generic;
using Abyss.Core;
using Abyss.EditorTools;
using Abyss.Player;
using Abyss.Systems;
using Abyss.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Abyss.Tests
{
    /// <summary>Playtest fixes 4 (2026-12-14): more quartz, relic and herb spots, the backpack trash can, and a quest compass
    /// that finds relics beyond the streaming window instead of pointing at the camp where a relic was already mined.</summary>
    public sealed class Batch9ResourceTrashTests
    {
        private Scene original, scene;
        private AbyssLayerManager world;
        private ThirdPersonClimbController movement;
        private ExpeditionController expedition;
        private InventoryComponent inventory;
        private GameBalanceSO balance;
        private float capture;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            capture = Time.captureDeltaTime; Time.captureDeltaTime = 1f / 60f; original = SceneManager.GetActiveScene();
            yield return SceneManager.LoadSceneAsync(BatchSceneBuilder.Batch7ScenePath, LoadSceneMode.Additive);
            scene = SceneManager.GetSceneByPath(BatchSceneBuilder.Batch7ScenePath);
            Object.FindAnyObjectByType<GameStateManager>().BeginPlaying();
            movement = Object.FindAnyObjectByType<ThirdPersonClimbController>();
            world = Object.FindAnyObjectByType<AbyssLayerManager>();
            expedition = Object.FindAnyObjectByType<ExpeditionController>();
            inventory = movement.GetComponent<InventoryComponent>();
            balance = GameBootstrap.Instance.Balance;
            expedition.SetSavePath(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../ExpeditionTestSaves/" + Guid.NewGuid().ToString("N") + "/save.json")));
            yield return Settle();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f; Time.captureDeltaTime = capture;
            if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
            if (scene.IsValid() && scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
            yield return null;
        }

        private IEnumerator Settle()
        {
            yield return null;
            float end = Time.realtimeSinceStartup + 30f; while ((!world.IsReady || !world.IsSettled) && Time.realtimeSinceStartup < end) yield return null;
            Assert.That(world.IsReady, Is.True, "world streaming");
        }

        private static List<ExtractableNode> Nodes(string id)
        {
            List<ExtractableNode> list = new List<ExtractableNode>();
            foreach (ExtractableNode n in Object.FindObjectsByType<ExtractableNode>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (n.Definition != null && n.Definition.Drop != null && n.Definition.Drop.ItemId == id && !n.IsFloatingDrop) list.Add(n);
            return list;
        }

        /// <summary>Each layer has more quartz, relic and herb spots, and none of the new ones sits on a camp.</summary>
        [Test]
        public void MoreQuartzRelicAndHerbSpots()
        {
            int quartz = Nodes("quartz").Count, herbs = Nodes("herb").Count, frost = Nodes("layer_1_relic").Count;
            TestContext.WriteLine("quartz " + quartz + " herbs " + herbs + " frost relics " + frost + " jade " + Nodes("layer_2_relic").Count + " ash " + Nodes("layer_3_relic").Count + " prism " + Nodes("layer_4_relic").Count + " meadow " + Nodes("layer_5_relic").Count + " bronze " + Nodes("bronze_relic").Count);
            Assert.That(quartz, Is.GreaterThanOrEqualTo(75), "quartz spots (51 before)");
            Assert.That(herbs, Is.GreaterThanOrEqualTo(140), "herb spots (115 before)");
            Assert.That(frost, Is.GreaterThanOrEqualTo(8), "frost relic spots (4 before)");
            Transform crater = null;
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (t.name == "CraterResources") { crater = t; break; }
            Assert.That(crater, Is.Not.Null);
            for (int c = 1; c < expedition.CampCount; c++)
            {
                Vector3 camp = expedition.GetCamp(c).Position;
                foreach (Transform node in crater)
                {
                    Vector3 d = node.position - camp;
                    if (Mathf.Abs(d.y) < 3f) Assert.That(new Vector2(d.x, d.z).magnitude, Is.GreaterThan(4f), node.name + " sits on " + expedition.GetCamp(c).CampId);
                }
            }
        }

        /// <summary>From the tutorial camp the frost relics lie below the streaming window: the compass must still find one, and
        /// once a relic is mined out it must point at another one, never at the empty spot (or the camp) again.</summary>
        [UnityTest]
        public IEnumerator CompassFindsDeepRelicsAndSkipsMinedOnes()
        {
            CampDefinitionSO camp = expedition.GetCamp(Mathf.Clamp(balance.TutorialStartCamp, 0, expedition.CampCount - 1));
            expedition.BeginNewProfile(); expedition.RelocatePlayer(camp.SpawnPosition); yield return Settle();
            List<ExtractableNode> relics = Nodes("layer_1_relic");
            int hidden = 0;
            foreach (ExtractableNode n in relics) if (Mathf.Abs(n.transform.position.y - movement.transform.position.y) > balance.StreamPreloadDistance + balance.StreamRetentionDistance) hidden++;
            Assert.That(hidden, Is.GreaterThan(0), "some frost relics lie beyond the streaming window");
            Assert.That(ObjectiveTargets.TryNearest("layer_1_relic", movement.transform.position, out Vector3 first), Is.True, "compass target");

            ExtractableNode target = null;
            foreach (ExtractableNode n in relics) if ((n.transform.position - first).sqrMagnitude < 0.01f) target = n;
            Assert.That(target, Is.Not.Null);
            Assert.That(inventory.GiveItem("pickaxe", 1), Is.True);
            for (int i = 0; i < inventory.SlotCount; i++) { ItemInstance s = inventory.GetSlot(i); if (!s.IsEmpty && s.Data.ItemId == "pickaxe") { inventory.SelectTool(i); break; } }
            Vector3 stand = target.transform.position + (movement.transform.position - target.transform.position).normalized * 1.2f; stand.y = target.transform.position.y + 0.3f;
            expedition.RelocatePlayer(stand); yield return Settle();
            StaminaComponent stamina = movement.GetComponent<StaminaComponent>(); VitalsComponent vitals = movement.GetComponent<VitalsComponent>();
            EquipmentDegradationHandler wear = movement.GetComponent<EquipmentDegradationHandler>();
            float end = Time.time + 20f;
            while (target.Charges > 0 && Time.time < end)
            {
                target.TryExtract(inventory, stamina, wear, vitals, balance);
                float wait = Time.time + balance.MiningInterval + 0.05f; while (Time.time < wait) yield return null;
                if (stamina.Current < balance.MiningStamina * 2f) stamina.Restore(stamina.Maximum);
            }
            Assert.That(target.Charges, Is.EqualTo(0), "relic mined out");
            Assert.That(target.ObjectiveOpen, Is.False);
            Assert.That(target.GetComponent<Collider>().enabled, Is.False, "no invisible block where the relic was");
            Assert.That(ObjectiveTargets.TryNearest("layer_1_relic", movement.transform.position, out Vector3 next), Is.True, "another relic is tracked");
            Assert.That((next - target.transform.position).magnitude, Is.GreaterThan(1f), "the compass leaves the mined relic");
            Assert.That((next - camp.Position).magnitude, Is.GreaterThan(4.5f), "and does not fall back to the camp");
        }

        /// <summary>Each drop on the trash can discards one unit, never the whole stack; a click takes the discarded units back;
        /// closing the backpack makes the discard final.</summary>
        [UnityTest]
        public IEnumerator TrashDiscardsOneAtATimeRecoversAndForgets()
        {
            UIManager manager = Object.FindAnyObjectByType<UIManager>(FindObjectsInactive.Include);
            InventoryUI screen = Object.FindAnyObjectByType<InventoryUI>(FindObjectsInactive.Include);
            InventoryTrashView trash = screen.GetComponentInChildren<InventoryTrashView>(true);
            Assert.That(trash, Is.Not.Null, "trash can built");
            Assert.That(trash.transform.Find("TrashIcon").GetComponent<UnityEngine.UI.Image>().sprite, Is.Not.Null, "trash icon");
            ItemDataSO quartz = inventory.ResolveItem("quartz");
            inventory.TryRemove(quartz, inventory.Count(quartz));
            Assert.That(inventory.TryAdd(quartz, 5), Is.True);
            manager.Push(screen); yield return null;
            Assert.That(screen.IsOpen, Is.True);

            screen.BeginDrag(Slot(quartz)); screen.DropToTrash(); yield return null;
            Assert.That(inventory.Count(quartz), Is.EqualTo(4), "one unit per drop");
            screen.BeginDrag(Slot(quartz)); screen.DropToTrash(); yield return null;
            Assert.That(inventory.Count(quartz), Is.EqualTo(3));
            Assert.That(screen.LastDiscarded.Amount, Is.EqualTo(2), "the discarded units pile up in the can");
            screen.RecoverDiscarded(); yield return null;
            Assert.That(inventory.Count(quartz), Is.EqualTo(5), "taken back");
            Assert.That(screen.LastDiscarded.IsEmpty, Is.True);

            screen.BeginDrag(Slot(quartz)); screen.DropToTrash(); yield return null;
            manager.Pop(); yield return null;
            Assert.That(screen.IsOpen, Is.False);
            Assert.That(screen.LastDiscarded.IsEmpty, Is.True, "closing the backpack empties the can");
            Assert.That(inventory.Count(quartz), Is.EqualTo(4), "the discard is final");
        }

        private int Slot(ItemDataSO item)
        { for (int i = 0; i < inventory.SlotCount; i++) if (!inventory.GetSlot(i).IsEmpty && inventory.GetSlot(i).Data == item) return i; return -1; }

        /// <summary>Each sale at the merchant sells one unit of the stack at the one-unit price.</summary>
        [UnityTest]
        public IEnumerator MerchantSellsOneUnitPerClick()
        {
            HubEconomyTrader merchant = null;
            foreach (HubEconomyTrader t in Object.FindObjectsByType<HubEconomyTrader>(FindObjectsSortMode.None)) if (t.Definition.Kind == TraderKind.Merchant) { merchant = t; break; }
            Assert.That(merchant, Is.Not.Null);
            expedition.RelocatePlayer(merchant.transform.position + Vector3.back * (balance.InteractionRadius * 0.85f) + Vector3.up * 0.1f);
            yield return Settle(); for (int i = 0; i < 10; i++) yield return null;
            Assert.That(merchant.CanTrade, Is.True, "at the merchant");
            ItemDataSO quartz = inventory.ResolveItem("quartz"), relic = inventory.ResolveItem("bronze_relic");
            inventory.TryRemove(quartz, inventory.Count(quartz)); inventory.TryRemove(relic, inventory.Count(relic));
            Assert.That(inventory.TryAdd(quartz, 3), Is.True); Assert.That(inventory.TryAdd(relic, 2, 500f), Is.True);
            int coins = merchant.Economy.Coins, price = merchant.QuoteSale(Slot(quartz));
            Assert.That(price, Is.GreaterThan(0));
            Assert.That(merchant.Sell(Slot(quartz)), Is.True);
            Assert.That(inventory.Count(quartz), Is.EqualTo(2), "one quartz per sale");
            Assert.That(merchant.Economy.Coins, Is.EqualTo(coins + price));
            coins = merchant.Economy.Coins; price = merchant.QuoteSale(Slot(relic));
            Assert.That(merchant.Sell(Slot(relic)), Is.True);
            Assert.That(inventory.Count(relic), Is.EqualTo(1), "one relic per sale");
            Assert.That(merchant.Economy.Coins, Is.EqualTo(coins + price));
            Assert.That(merchant.Sell(Slot(relic)), Is.True); Assert.That(inventory.Count(relic), Is.Zero);
        }
    }
}
