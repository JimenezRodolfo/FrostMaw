using System.Collections;
using Abyss.EditorTools;
using Abyss.Systems;
using Abyss.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;
namespace Abyss.Tests
{
    public sealed partial class Batch6HeartbeatTests
    {
        private static Image ItemImage(IconSlot slot) => (Image)new SerializedObject(slot).FindProperty("icon").objectReferenceValue;
        /// <summary>Real inventory refresh, drag ghost and equipment changes use final catalog sprites.</summary>
        [UnityTest]
        public IEnumerator GeneratedIconsFollowInventoryDragAndEquipmentEvents()
        {
            Assert.That(GeneratedIconBindings.Validate(), Is.Zero);
            InventoryComponent pack = movement.GetComponent<InventoryComponent>(); EquipmentComponent armor = movement.GetComponent<EquipmentComponent>();
            InventoryUI view = Object.FindAnyObjectByType<InventoryUI>(FindObjectsInactive.Include); UIManager manager = Object.FindAnyObjectByType<UIManager>();
            manager.Push(view); view.GetComponent<InventoryTabs>().ShowGear();
            InventorySlotView[] cells = view.GetComponentsInChildren<InventorySlotView>(true); int occupied = 0;
            foreach (InventorySlotView cell in cells)
            {
                int index = new SerializedObject(cell).FindProperty("index").intValue; ItemInstance item = pack.GetSlot(index);
                if (item == null || item.IsEmpty) continue;
                Assert.That(ItemImage(cell.GetComponentInChildren<IconSlot>(true)).sprite, Is.SameAs(item.Data.Icon)); occupied++;
            }
            Assert.That(occupied, Is.GreaterThan(0));
            int first = 0; while (pack.GetSlot(first).IsEmpty) first++;
            view.BeginDrag(first);
            IconSlot ghost = (IconSlot)new SerializedObject(view).FindProperty("dragView").objectReferenceValue;
            Assert.That(ItemImage(ghost).sprite, Is.SameAs(pack.GetSlot(first).Data.Icon)); view.EndDrag();
            ArmorItemSO hood = AssetDatabase.LoadAssetAtPath<ArmorItemSO>(SOGenerators.ArmorPath + "silent_head.asset");
            Assert.That(pack.TryAdd(hood, 1), Is.True); Assert.That(armor.TryEquip(pack.Find(hood)), Is.True);
            EquipmentSlotView[] pieces = view.GetComponentsInChildren<EquipmentSlotView>(true); int checkedSlots = 0;
            foreach (EquipmentSlotView piece in pieces)
            {
                EquipmentSlot id = (EquipmentSlot)new SerializedObject(piece).FindProperty("slot").enumValueIndex;
                ArmorInstance current = armor.GetPiece(id); if (current.IsEmpty) continue;
                Assert.That(ItemImage(piece.GetComponentInChildren<IconSlot>(true)).sprite, Is.SameAs(current.Data.Icon)); checkedSlots++;
            }
            Assert.That(checkedSlots, Is.EqualTo(5)); Assert.That(armor.GetPiece(EquipmentSlot.Head).Data, Is.SameAs(hood));
            manager.CloseAll(); yield return null;
        }
    }
}
