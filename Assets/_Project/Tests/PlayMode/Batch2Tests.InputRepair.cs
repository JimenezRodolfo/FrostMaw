using System.Collections;
using Abyss.Systems;
using Abyss.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Abyss.Tests
{
    public sealed partial class Batch2Tests
    {
        private Mouse repairMouse;
        private Vector2 mousePosition;
        private void MouseInput(Vector2 position, bool left = false, bool right = false, float wheel = 0f)
        {
            if (repairMouse == null) { repairMouse = InputSystem.AddDevice<Mouse>(); InputSystem.EnableDevice(repairMouse); }
            MouseState state = new MouseState { position = position, delta = position - mousePosition, scroll = new Vector2(0f, wheel) };
            state = state.WithButton(MouseButton.Left, left).WithButton(MouseButton.Right, right);
            mousePosition = position; InputSystem.QueueStateEvent(repairMouse, state); InputSystem.Update();
        }
        private static Vector2 Center(Transform target)
        { RectTransform rect = (RectTransform)target; return RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center)); }
        private IEnumerator Click(Transform target, bool right = false)
        {
            Vector2 point = Center(target); MouseInput(point); yield return null;
            MouseInput(point, !right, right); yield return null;
            MouseInput(point); yield return null; yield return null;
        }
        /// <summary>Exercises pointer routing, tool selection, drag feedback, drop, right click, consumption and crafting.</summary>
        [UnityTest]
        public IEnumerator ActualPointerSelectsDragsSplitsUsesAndCrafts()
        {
            InventoryUI screen = rig.GetComponentInChildren<InventoryUI>();
            InputSystemUIInputModule module = rig.GetComponentInChildren<InputSystemUIInputModule>();
            Assert.That(module.point, Is.Not.Null); Assert.That(module.leftClick, Is.Not.Null); Assert.That(module.rightClick, Is.Not.Null);
            Press(Key.I); yield return null; Press(); yield return null;
            Assert.That(screen.IsOpen, Is.True);
            Canvas.ForceUpdateCanvases();
            Transform grid = screen.transform.Find("ItemGrid");
            int knife = inventory.Find(Item("knife"));
            yield return Click(grid.Find("Slot" + knife));
            Assert.That(inventory.SelectedTool.Data, Is.SameAs(Item("knife")), "A real mouse click must select the knife.");
            Assert.That(grid.Find("Slot" + knife + "/SelectedTool").gameObject.activeSelf, Is.True);
            int source = inventory.Find(Item("wood")), destination = inventory.SlotCount - 1;
            Vector2 origin = Center(grid.Find("Slot" + source)), target = Center(grid.Find("Slot" + destination));
            MouseInput(origin); yield return null; MouseInput(origin, true); yield return null;
            MouseInput(origin + new Vector2(20f, 0f), true); yield return null;
            Assert.That(screen.IsDragging, Is.True);
            CanvasGroup ghost = rig.transform.Find("Menus/SafeArea/InventoryDrag").GetComponent<CanvasGroup>();
            Assert.That(ghost.alpha, Is.GreaterThan(0f)); Assert.That(ghost.blocksRaycasts, Is.False);
            MouseInput(target, true); yield return null; MouseInput(target); yield return null; yield return null;
            Assert.That(screen.IsDragging, Is.False); Assert.That(ghost.alpha, Is.Zero);
            Assert.That(inventory.GetSlot(destination).Data, Is.SameAs(Item("wood")), "Drop must move the complete stack.");
            Assert.That(inventory.GetSlot(source).IsEmpty, Is.True);
            Assert.That(inventory.SelectedTool.Data, Is.SameAs(Item("knife")), "Dragging must not trigger a tool click.");
            yield return Click(grid.Find("Slot" + destination), true);
            Assert.That(inventory.GetSlot(destination).Amount, Is.EqualTo(4)); Assert.That(inventory.Count(Item("wood")), Is.EqualTo(8));
            int food = inventory.Find(Item("cooked_meat")), quantity = inventory.Count(Item("cooked_meat"));
            vitals.SetStat("hunger", 0f); yield return Click(grid.Find("Slot" + food));
            Assert.That(inventory.Count(Item("cooked_meat")), Is.EqualTo(quantity - 1)); Assert.That(vitals.Hunger, Is.GreaterThan(0f));
            int bandages = inventory.Count(Item("bandage")); yield return Click(screen.transform.Find("Recipe0"));
            Assert.That(crafting.IsBusy, Is.True); yield return new WaitForSeconds(1.1f);
            Assert.That(inventory.Count(Item("bandage")), Is.EqualTo(bandages + 1));
            yield return Click(screen.transform.Find("Close")); Assert.That(screen.IsOpen, Is.False);
        }
        /// <summary>Verifies physical scroll input cycles both ways, wraps, and remains gated by menus and death.</summary>
        [UnityTest]
        public IEnumerator MouseWheelCyclesToolsWithGameplayGates()
        {
            Assert.That(inventory.SelectedTool.Data, Is.SameAs(Item("pickaxe")));
            MouseInput(new Vector2(10f, 10f), wheel: 120f); yield return null;
            Assert.That(inventory.SelectedTool.Data, Is.SameAs(Item("knife")));
            MouseInput(mousePosition); yield return null;
            MouseInput(mousePosition, wheel: 120f); yield return null;
            Assert.That(inventory.SelectedTool.Data, Is.SameAs(Item("pickaxe")), "Forward cycling wraps.");
            MouseInput(mousePosition); yield return null;
            MouseInput(mousePosition, wheel: -120f); yield return null;
            Assert.That(inventory.SelectedTool.Data, Is.SameAs(Item("knife")), "Reverse cycling wraps.");
            MouseInput(mousePosition); yield return null; Press(Key.I); yield return null; Press(); yield return null;
            MouseInput(mousePosition, wheel: 120f); yield return null;
            Assert.That(inventory.SelectedTool.Data, Is.SameAs(Item("knife")), "Menu scrolling must not change tools.");
            MouseInput(mousePosition); yield return null; Press(Key.I); yield return null; Press(); yield return null;
            vitals.SetStat("health", 0f); MouseInput(mousePosition, wheel: 120f); yield return null;
            Assert.That(inventory.SelectedTool.Data, Is.SameAs(Item("knife")), "Death must gate tool input.");
        }
        private static void AssertInside(RectTransform parent, RectTransform child)
        {
            Vector3[] corners = new Vector3[4]; child.GetWorldCorners(corners);
            for (int i = 0; i < corners.Length; i++)
            {
                Vector3 local = parent.InverseTransformPoint(corners[i]);
                Assert.That(local.x, Is.InRange(parent.rect.xMin - 1f, parent.rect.xMax + 1f), child.name + " horizontal bounds");
                Assert.That(local.y, Is.InRange(parent.rect.yMin - 1f, parent.rect.yMax + 1f), child.name + " vertical bounds");
            }
        }
        /// <summary>Checks quick keys/names and the inventory menu at HD, Full HD and ultrawide canvas sizes.</summary>
        [UnityTest]
        public IEnumerator QuickbarNamesAndInventoryRemainInsideSafeArea()
        {
            GameObject host = new GameObject("AspectTest", typeof(RectTransform)); host.SetActive(false);
            RectTransform area = (RectTransform)host.transform;
            Transform sourceQuick = rig.transform.Find("HUD/SafeArea/Quickbar");
            GameObject quick = Object.Instantiate(sourceQuick.gameObject, area, false);
            GameObject menu = Object.Instantiate(rig.GetComponentInChildren<InventoryUI>().gameObject, area, false);
            UIFitWithinParent fit = menu.GetComponent<UIFitWithinParent>();
            Vector2[] viewports = { new Vector2(1280f, 720f), new Vector2(1920f, 1080f), new Vector2(2560f, 1080f), new Vector2(3440f, 1440f) };
            try
            {
                for (int i = 0; i < viewports.Length; i++)
                {
                    float scale = Mathf.Sqrt(viewports[i].x / 1920f * viewports[i].y / 1080f);
                    area.sizeDelta = viewports[i] / scale; area.ForceUpdateRectTransforms();
                    fit.Configure(area, new Vector2(1805f, 972f)); fit.Fit();
                    AssertInside(area, (RectTransform)quick.transform); AssertInside(area, (RectTransform)menu.transform);
                    AssertInside(area, (RectTransform)menu.transform.Find("Close"));
                    for (int slot = 0; slot < 4; slot++)
                    {
                        TMP_Text name = quick.transform.Find("QuickName" + slot).GetComponent<TMP_Text>();
                        Assert.That(string.IsNullOrWhiteSpace(name.text), Is.False);
                        AssertInside(area, name.rectTransform);
                        AssertInside(area, (RectTransform)quick.transform.Find("Key" + (slot + 1)));
                    }
                }
            }
            finally { Object.Destroy(host); }
            yield return null;
        }
    }
}
