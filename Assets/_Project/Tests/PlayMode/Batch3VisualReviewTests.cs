using System.Collections;
using System.IO;
using Abyss.Core;
using Abyss.EditorTools;
using Abyss.Player;
using Abyss.Systems;
using Abyss.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Abyss.Tests
{
    /// <summary>Captures the actual delivered scene and both UI tabs when a graphics device is available.</summary>
    public sealed class Batch3VisualReviewTests
    {
        private Scene scene;
        private string directory;
        /// <summary>Opens the generated scene and exports review images of the requested presentation and corrected rim.</summary>
        [UnityTest]
        public IEnumerator CaptureDeliveredScene()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Visual capture requires a graphics device.");
            directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../Batch3Review/" + System.Guid.NewGuid().ToString("N")));
            Directory.CreateDirectory(directory);
            scene = EditorSceneManager.LoadSceneInPlayMode(BatchSceneBuilder.Batch3ScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            for (int i = 0; i < 30; i++) yield return null;
            InventoryComponent inventory = Object.FindFirstObjectByType<InventoryComponent>(); EquipmentComponent equipment = Object.FindFirstObjectByType<EquipmentComponent>();
            Object.FindFirstObjectByType<EquipmentChest>().TryOpen(inventory);
            equipment.TryEquip(inventory.Find(AssetDatabase.LoadAssetAtPath<ArmorItemSO>(SOGenerators.ArmorPath + "frostpine_torso.asset")));
            InventoryUI screen = Object.FindFirstObjectByType<InventoryUI>(FindObjectsInactive.Include);
            GameBootstrap.Instance.Services.TryGet(out UIManager manager); manager.Push(screen);
            for (int i = 0; i < 10; i++) yield return null;
            yield return Capture("inventory_equipment");
            screen.GetComponent<InventoryTabs>().ShowCrafting(); for (int i = 0; i < 5; i++) yield return null;
            yield return Capture("crafting");
            manager.CloseAll();
            Camera camera = Camera.main; Object.FindFirstObjectByType<CameraRig>().enabled = false;
            Unity.Cinemachine.CinemachineBrain brain = camera.GetComponent<Unity.Cinemachine.CinemachineBrain>(); brain.enabled = false;
            Object.FindFirstObjectByType<ThirdPersonClimbController>().enabled = false;
            Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None); for (int i = 0; i < canvases.Length; i++) canvases[i].enabled = false;
            camera.transform.position = new Vector3(25f, 35f, 28f); camera.transform.LookAt(new Vector3(0f, -2f, 0f)); camera.farClipPlane = 1000f;
            for (int i = 0; i < 5; i++) yield return null;
            yield return Capture("hub_base");
            Debug.Log("BATCH3_REVIEW " + directory);
        }
        private IEnumerator Capture(string name)
        {
            string path = Path.Combine(directory, name + ".png"); Batch3ReviewRenderer.Capture(path);
            Assert.That(File.Exists(path) && new FileInfo(path).Length > 1024, Is.True, "Screenshot was not written: " + path); yield return null;
        }
        /// <summary>Unloads review objects and restores session ownership.</summary>
        [UnityTearDown]
        public IEnumerator TearDown()
        { if (scene.IsValid() && scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene); }
    }
}
