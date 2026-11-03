using System;
using System.Collections;
using System.IO;
using Abyss.Core;
using Abyss.EditorTools;
using Abyss.Player;
using Abyss.Systems;
using Abyss.UI;
using TMPro;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;
namespace Abyss.Tests
{
    public sealed partial class Batch4ExpeditionTests
    {
        /// <summary>Disk round-trip preserves exact equipment/backpack caps, stashes, skills, vitals and one-shot chest state.</summary>
        [UnityTest]
        public IEnumerator AtomicDiskRoundTripAndLastGoodBackup()
        {
            yield return Found(2); CustomizeTool();
            PlayerStatsModifier stats = inventory.GetComponent<PlayerStatsModifier>();
            stats.SetSkills(new PlayerStatsModifier.Contribution { staminaBonus = 0.2f, durabilityReduction = 0.2f, warmth = 5f, environmentalPenaltyReduction = 0.5f });
            Assert.That(inventory.TryDeposit(session.GetStash(2), inventory.SelectedToolIndex, 1), Is.True);
            ItemRecord[] gear = equipment.CaptureState(); gear[(int)EquipmentSlot.Torso].maximumDurability *= 1.25f; gear[(int)EquipmentSlot.Torso].currentDurability = 5f;
            Assert.That(equipment.TryRestoreState(gear), Is.True);
            Assert.That(Object.FindAnyObjectByType<EquipmentChest>().TryOpen(inventory), Is.True);
            Assert.That(inventory.SelectedTool, Is.Null, "Refilling the deposited tool slot with armor must not select armor as a tool.");
            Assert.That(inventory.TryAdd(inventory.ResolveItem("bronze_relic"), 2, 925.5f), Is.True);
            vitals.SetStat("hunger", 62.5f); vitals.SetStat("thirst", 48f); vitals.ApplyStatus(SurvivalStatus.Bleeding, 30f, 0.4f);
            Assert.That(session.SaveNow(), Is.True); vitals.SetStat("thirst", 47f); Assert.That(session.SaveNow(), Is.True);
            Assert.That(ExpeditionSaveSerializer.TryRead(session.SavePath + ".bak", GameBootstrap.Instance.Balance.MaximumSaveBytes, out ExpeditionSaveData backup), Is.True);
            Assert.That(backup.thirst, Is.EqualTo(48f)); Assert.That(File.ReadAllText(session.SavePath), Does.Not.Contain("instanceID"));
            equipment.SetCondition(0f); stats.SetSkills(default); vitals.SetStat("hunger", 1f);
            Teleport(session.GetCamp(0).SpawnPosition); yield return Ready();
            Assert.That(session.LoadNow(), Is.True); yield return Ready();
            Assert.That(session.LastCampIndex, Is.EqualTo(2)); Assert.That(inventory.transform.position, Is.EqualTo(session.GetCamp(2).SpawnPosition));
            Assert.That(session.GetStash(2).GetSlot(0).CurrentDurability, Is.EqualTo(31.25f));
            Assert.That(session.GetStash(2).GetSlot(0).MaximumDurability, Is.EqualTo(75f));
            Assert.That(equipment.GetPiece(EquipmentSlot.Torso).MaximumDurability, Is.EqualTo(gear[(int)EquipmentSlot.Torso].maximumDurability));
            Assert.That(equipment.GetPiece(EquipmentSlot.Torso).CurrentDurability, Is.EqualTo(5f));
            Assert.That(stats.SkillState.staminaBonus, Is.EqualTo(0.2f)); Assert.That(vitals.Hunger, Is.EqualTo(62.5f).Within(0.05f));
            Assert.That(vitals.GetStatus(SurvivalStatus.Bleeding).Severity, Is.EqualTo(0.4f)); Assert.That(Object.FindAnyObjectByType<EquipmentChest>().Available, Is.False);
            Assert.That(inventory.Count(inventory.ResolveItem("bronze_relic")), Is.EqualTo(2));
        }
        /// <summary>Bad versions, unknown IDs, slot mismatches, NaNs and truncated files never partially mutate live state.</summary>
        [UnityTest]
        public IEnumerator InvalidPayloadsLeaveTheWholeExpeditionUnchanged()
        {
            yield return Found(0); string before = JsonUtility.ToJson(session.CaptureState());
            for (int failure = 0; failure < 6; failure++)
            {
                ExpeditionSaveData bad = JsonUtility.FromJson<ExpeditionSaveData>(before);
                switch (failure)
                {
                    case 0: bad.saveVersion = 99; break;
                    case 1: bad.backpack[0].itemId = "unknown_item"; break;
                    case 2: bad.equipment[0] = bad.equipment[1]; break;
                    case 3: bad.camps[0].campId = "unknown_camp"; break;
                    case 4: bad.position.y = float.NaN; break;
                    default: bad.skillModifiers.warmth = float.PositiveInfinity; break;
                }
                Assert.That(session.TryApplyState(bad), Is.False); Assert.That(JsonUtility.ToJson(session.CaptureState()), Is.EqualTo(before));
            }
            Assert.That(ExpeditionSaveSerializer.TryParse("{", GameBootstrap.Instance.Balance.MaximumSaveBytes, out _), Is.False);
            Assert.That(ExpeditionSaveSerializer.TryParse(before, 1, out _), Is.False);
            ExpeditionSaveData compatible = JsonUtility.FromJson<ExpeditionSaveData>(before); compatible.saveVersion = 0;
            Assert.That(ExpeditionSaveSerializer.TryMigrate(compatible), Is.True); Assert.That(compatible.saveVersion, Is.EqualTo(1));
            File.WriteAllText(session.SavePath, "{"); Assert.That(session.LoadNow(), Is.False);
            Assert.That(JsonUtility.ToJson(session.CaptureState()), Is.EqualTo(before));
            session.RequestSave(); session.RequestLoad(); for (int i = 0; i < 3; i++) yield return null;
            Assert.That(File.ReadAllText(session.SavePath), Is.EqualTo("{"), "Failed load must cancel the queued autosave.");
            Assert.That(JsonUtility.ToJson(session.CaptureState()), Is.EqualTo(before));
        }
        /// <summary>Persisted death bags survive reload and applying the same payload twice never duplicates cargo.</summary>
        [UnityTest]
        public IEnumerator DeathBagsPersistAndRepeatedLoadDoesNotDuplicate()
        {
            CustomizeTool(); Vector3 location = new Vector3(0f, -150f, GameBootstrap.Instance.Balance.ShaftRadius - 0.7f);
            Teleport(location); yield return Ready(); vitals.ApplyDamage(10000f); for (int i = 0; i < 3; i++) yield return null; yield return Respawn();
            ExpeditionSaveData data = session.CaptureState(); Assert.That(data.bags.Length, Is.EqualTo(1));
            Assert.That(session.TryApplyState(data), Is.True); Assert.That(session.TryApplyState(data), Is.True); Assert.That(session.BagCount, Is.EqualTo(1));
            Teleport(location); yield return Ready(); LootBag bag = null;
            for (int i = 0; i < 4; i++) { LootBag candidate = session.GetBag(i); if (candidate != null && candidate.HasLoot) bag = candidate; }
            Assert.That(bag, Is.Not.Null); Assert.That(bag.TryRecover(inventory), Is.True); Assert.That(session.BagCount, Is.Zero);
            Assert.That(inventory.SelectedTool.CurrentDurability, Is.EqualTo(31.25f));
        }
        /// <summary>Real E input opens storage; real pointer clicks deposit/withdraw and the screen renders at full HD.</summary>
        [UnityTest]
        public IEnumerator ActualCampInputPointerAndExistingSaveProtection()
        {
            yield return Found(0); Assert.That(session.SaveNow(), Is.True); string before = File.ReadAllText(session.SavePath);
            session.SetSavePath(session.SavePath); ui.CloseAll();
            previousUpdate = InputSystem.settings.updateMode; previousBackground = InputSystem.settings.backgroundBehavior; previousEditor = InputSystem.settings.editorInputBehaviorInPlayMode;
            inputOverridden = true; InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>(); InputSystem.EnableDevice(keyboard);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E)); InputSystem.Update(); yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); InputSystem.Update(); yield return null;
            CampUI screen = Object.FindAnyObjectByType<CampUI>(); Assert.That(screen.IsOpen, Is.True);
            Assert.That(File.ReadAllText(session.SavePath), Is.EqualTo(before), "Opening Hub storage must preserve an existing profile before explicit load/save.");
            int slot = inventory.SelectedToolIndex; ItemDataSO tool = inventory.SelectedTool.Data;
            Canvas.ForceUpdateCanvases(); yield return ClickCamp(screen.transform.Find("Backpack_" + slot));
            Assert.That(session.GetStash(0).GetSlot(0).Data, Is.SameAs(tool));
            yield return ClickCamp(screen.transform.Find("Stash_0")); Assert.That(session.GetStash(0).IsEmpty, Is.True);
            Assert.That(screen.transform.Find("Save/Label").GetComponent<TMP_Text>().text, Is.EqualTo(Loc.Get("camp.save")));
            Assert.That(screen.transform.Find("Stash_0/Label").GetComponent<TMP_Text>().text, Is.EqualTo(Loc.Get("camp.empty")));
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            {
                string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../Batch4CampReview")); Directory.CreateDirectory(directory);
                Batch3ReviewRenderer.Capture(Path.Combine(directory, "camp_storage.png"));
            }
            yield return null; Canvas.ForceUpdateCanvases(); yield return null;
            yield return ClickCamp(screen.transform.Find("Cook")); Assert.That(screen.IsOpen, Is.False);
            Assert.That(Object.FindAnyObjectByType<InventoryUI>().IsOpen, Is.True);
        }
        private IEnumerator ClickCamp(Transform target)
        {
            if (mouse == null) { mouse = InputSystem.AddDevice<Mouse>(); InputSystem.EnableDevice(mouse); }
            RectTransform rect = (RectTransform)target; Vector2 point = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point }); InputSystem.Update(); yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point }.WithButton(MouseButton.Left, true)); InputSystem.Update(); yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point }); InputSystem.Update(); yield return null; yield return null;
        }
    }
}

