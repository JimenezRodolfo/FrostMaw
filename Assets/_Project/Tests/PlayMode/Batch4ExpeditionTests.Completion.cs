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
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;
namespace Abyss.Tests
{
    public sealed partial class Batch4ExpeditionTests
    {
        /// <summary>Both story NPCs share portrait/localization but never expose or execute merchant services.</summary>
        [UnityTest]
        public IEnumerator FiveNpcHubStoryAndSafeDebugDestinations()
        {
            Assert.That(Object.FindObjectsByType<HubEconomyTrader>(FindObjectsSortMode.None).Length, Is.EqualTo(5));
            Assert.That(Object.FindObjectsByType<WorldNpcMarker>(FindObjectsSortMode.None).Length, Is.EqualTo(5));
            for (int i = 3; i < 5; i++)
            {
                HubEconomyTrader npc = Trader((TraderKind)i); yield return Approach(npc); Assert.That(npc.Open(), Is.True);
                ShopUI screen = Object.FindAnyObjectByType<ShopUI>(); Assert.That(screen.CurrentTrader, Is.SameAs(npc));
                Assert.That(screen.transform.Find("StoryGuide").gameObject.activeInHierarchy, Is.True); Assert.That(screen.transform.Find("Service_0").gameObject.activeInHierarchy, Is.False);
                Assert.That(npc.Buy(0), Is.False); Assert.That(npc.Sell(0), Is.False); ui.CloseAll();
            }
            DebugCheatConsole console = Object.FindAnyObjectByType<DebugCheatConsole>();
            for (int i = 1; i <= 6; i++)
            {
                console.Submit("teleport " + i); yield return Ready();
                Assert.That(world.State.LayerId, Is.EqualTo(i)); Assert.That(inventory.transform.position, Is.EqualTo(session.GetCamp(i).SpawnPosition));
            }
        }
        /// <summary>Deep harvest retains charges across terrain unload/reload and every relic records its actual origin.</summary>
        [UnityTest]
        public IEnumerator DeepRelicsMaterialsAndChargeRetentionAcrossStreaming()
        {
            DepthResourceVisibility[] all = Object.FindObjectsByType<DepthResourceVisibility>(FindObjectsSortMode.None); Assert.That(all.Length, Is.EqualTo(8));
            ExtractableNode relic = null;
            for (int i = 0; i < all.Length; i++) if (all[i].name == "Layer_2_Relic") relic = all[i].GetComponent<ExtractableNode>();
            Assert.That(relic, Is.Not.Null); Teleport(relic.transform.position + Vector3.back * 0.7f); yield return Ready();
            movement.enabled = true; for (int frame = 0; frame < 30; frame++) yield return null; movement.enabled = false; Assert.That(movement.Mode, Is.EqualTo(TraversalMode.Grounded));
            int charges = relic.Charges; FlowInput(); yield return Press(Key.E); Assert.That(relic.Charges, Is.EqualTo(charges - 1), "Real E must target the nearby visible relic, not a distant disabled collider.");
            ItemDataSO drop = inventory.ResolveItem("layer_2_relic"); ItemInstance item = inventory.GetSlot(inventory.Find(drop)); Assert.That(item, Is.Not.Null);
            Assert.That(item.ExtractionDepth, Is.EqualTo(-relic.transform.position.y)); int remaining = relic.Charges;
            Teleport(session.GetCamp(0).SpawnPosition); yield return Ready(); Assert.That(relic.GetComponent<Renderer>().enabled, Is.False); Assert.That(relic.GetComponent<Collider>().enabled, Is.False);
            Teleport(relic.transform.position + Vector3.back * 0.7f); yield return Ready(); Assert.That(relic.Charges, Is.EqualTo(remaining)); Assert.That(remaining, Is.EqualTo(charges - 1));
            foreach (string id in new[] { "resin", "chitin" })
            {
                ExtractableNode node = null; for (int i = 0; i < all.Length; i++) if (all[i].name == (id == "resin" ? "JungleResin" : "FossilChitin")) node = all[i].GetComponent<ExtractableNode>();
                Teleport(node.transform.position + Vector3.back * 0.7f); yield return Ready();
                Assert.That(inventory.SelectTool(inventory.Find(inventory.ResolveItem(id == "resin" ? "knife" : "pickaxe"))), Is.True);
                Assert.That(node.TryExtract(inventory, inventory.GetComponent<StaminaComponent>(), inventory.GetComponent<EquipmentDegradationHandler>(), vitals, GameBootstrap.Instance.Balance), Is.True);
                Assert.That(inventory.Count(inventory.ResolveItem(id)), Is.GreaterThan(0));
            }
        }
        /// <summary>A queued respawn accepts one destination and ignores repeated input during pending recovery.</summary>
        [UnityTest]
        public IEnumerator RespawnChoiceIsCommittedOnce()
        {
            yield return Found(2); vitals.ApplyDamage(10000f); yield return null;
            session.RequestRespawn(); session.RequestRespawn(true); Assert.That(session.LastCampIndex, Is.EqualTo(2));
            float deadline = Time.realtimeSinceStartup + 15f; while (vitals.IsDead && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(vitals.IsDead, Is.False); yield return Ready(); Assert.That(session.LastCampIndex, Is.EqualTo(2));
        }
        /// <summary>Final main-menu snapshot verifies a wired non-destructive entry point in the cumulative scene.</summary>
        [UnityTest]
        public IEnumerator ReviewCompletedBatch4MainMenu()
        {
            GameStateManager flow = Object.FindAnyObjectByType<GameStateManager>(); flow.ShowMenu(); yield return null; yield return null;
            Assert.That(Object.FindAnyObjectByType<GameFlowScreen>().IsOpen, Is.True);
            EnvironmentFeedback feedback = Object.FindAnyObjectByType<EnvironmentFeedback>(); Assert.That(feedback.transform.Find("LayerBanner").GetComponent<CanvasGroup>().alpha, Is.Zero);
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            {
                string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../Batch4FinalReview")); Directory.CreateDirectory(directory);
                Batch3ReviewRenderer.Capture(Path.Combine(directory, "main_menu.png"));
            }
        }
    }
}




