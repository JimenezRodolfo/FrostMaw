using System.Collections;
using Abyss.Core;
using Abyss.EditorTools;
using Abyss.Systems;
using Abyss.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;
namespace Abyss.Tests
{
    /// <summary>Exercises actual shared shop dialogue with generated NPC expression pairs.</summary>
    public sealed class Batch7PortraitTests
    {
        private Scene scene, previous;
        private UIManager ui;
        /// <summary>Starts a cumulative expedition with final portrait bindings.</summary>
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            previous = SceneManager.GetActiveScene();
            yield return SceneManager.LoadSceneAsync(BatchSceneBuilder.Batch6ScenePath, LoadSceneMode.Additive);
            scene = SceneManager.GetSceneByPath(BatchSceneBuilder.Batch6ScenePath);
            Object.FindAnyObjectByType<GameStateManager>().BeginPlaying(); ui = Object.FindAnyObjectByType<UIManager>();
            Object.FindAnyObjectByType<ExpeditionController>().SetSavePath(System.IO.Path.GetFullPath("ExpeditionTestSaves/portrait_" + System.Guid.NewGuid().ToString("N") + "/save.json"));
            AbyssLayerManager world = Object.FindAnyObjectByType<AbyssLayerManager>();
            float deadline = Time.realtimeSinceStartup + 15f; while (!world.IsReady && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(world.IsReady, Is.True);
        }
        /// <summary>Releases the portrait expedition and streamed segments.</summary>
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            if (ui != null) ui.CloseAll();
            if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            if (scene.IsValid() && scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
            for (int i = 0; i < 15; i++) yield return null;
        }
        /// <summary>Every city identity displays its own sprite and actual distinct speaking expression.</summary>
        [UnityTest]
        public IEnumerator AllNpcEventsSelectTheirOwnDistinctExpressionPairs()
        {
            PortraitLibrarySO library = AssetDatabase.LoadAssetAtPath<PortraitLibrarySO>(BindGeneratedAssets.LibraryPath);
            Assert.That(library.Count, Is.EqualTo(6));
            PortraitDialogueController dialogue = Object.FindAnyObjectByType<PortraitDialogueController>();
            string[] ids = { "merchant", "smith", "tailor", "cartographer", "elder" };
            for (int i = 0; i < ids.Length; i++)
            {
                GameBootstrap.Instance.Events.RaiseTraderOpened(ids[i]);
                Assert.That(dialogue.CurrentPortrait, Is.SameAs(library.Get(i + 1, 0)), ids[i]);
                dialogue.SetExpression(1); Assert.That(dialogue.CurrentPortrait, Is.SameAs(library.Get(i + 1, 1)), ids[i]);
                Assert.That(library.Get(i + 1, 0), Is.Not.SameAs(library.Get(i + 1, 1)));
                Image image = dialogue.transform.Find("GeneratedPortrait").GetComponent<Image>();
                Assert.That(image.color, Is.EqualTo(Color.white)); Assert.That(image.preserveAspect, Is.True); Assert.That(image.raycastTarget, Is.False);
                Assert.That(dialogue.transform.Find("Hood").gameObject.activeSelf, Is.False);
                dialogue.SetExpression(0); Assert.That(dialogue.CurrentPortrait, Is.SameAs(library.Get(i + 1, 0)));
                ui.CloseAll();
            }
            yield return null;
        }
        /// <summary>Generated art preserves typewriter skip, paused-time reveal and localization behavior.</summary>
        [UnityTest]
        public IEnumerator PortraitExpressionsRemainBoundDuringPauseSkipAndLanguageChange()
        {
            GameBootstrap.Instance.Events.RaiseTraderOpened("cartographer");
            PortraitDialogueController dialogue = Object.FindAnyObjectByType<PortraitDialogueController>();
            Time.timeScale = 0f; yield return new WaitForSecondsRealtime(0.1f);
            dialogue.Advance(); Assert.That(dialogue.IsComplete, Is.True); Assert.That(dialogue.Expression, Is.Zero);
            dialogue.Advance(); Assert.That(dialogue.Expression, Is.EqualTo(1));
            GameBootstrap.Instance.Services.TryGet(out LocalizationService loc); bool language = loc.English; loc.SetEnglish(!language);
            Assert.That(dialogue.IsComplete, Is.False); Assert.That(dialogue.CurrentPortrait, Is.Not.Null);
            loc.SetEnglish(language); Time.timeScale = 1f;
        }
    }
}
