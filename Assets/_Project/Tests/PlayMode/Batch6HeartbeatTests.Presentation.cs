using System.Collections;
using System.IO;
using Abyss.Core;
using Abyss.EditorTools;
using Abyss.Systems;
using Abyss.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;
namespace Abyss.Tests
{
    public sealed partial class Batch6HeartbeatTests
    {
        /// <summary>Real ordered unlocks enable a live peak-colored ring; reduced effects preserve its readable static timing.</summary>
        [UnityTest]
        public IEnumerator LearnedCardiacSynchronyTracksTheRealBiomePulse()
        {
            SkillTreeManager skills = movement.GetComponent<SkillTreeManager>(); Teleport(skills.Shrine.position + Vector3.back * 1.5f); yield return Ready();
            for (int i = 10; i <= 13; i++) Assert.That(skills.TryUnlock(i), Is.True);
            Teleport(new Vector3(0f, -2424f, 10f)); yield return Ready(); yield return null;
            HeartbeatHUD hud = Object.FindAnyObjectByType<HeartbeatHUD>(); Assert.That(hud.Visible, Is.True);
            pulse.Simulate(Balance.HeartbeatPeriod * (1f - pulse.Phase) + 0.01f); yield return null;
            UIThemeSO theme = UnityEditor.AssetDatabase.LoadAssetAtPath<UIThemeSO>(UIBuilder.ThemePath); Image ring = hud.GetComponent<Image>();
            Assert.That(pulse.IsBeating, Is.True); Assert.That(ring.color, Is.EqualTo(theme.Warning));
            pulse.Simulate(Balance.HeartbeatPeriod * 0.5f); yield return null; Assert.That(pulse.IsBeating, Is.False); Assert.That(ring.color, Is.EqualTo(theme.LayerAccent(6)));
            EnvironmentFeedback effects = Object.FindAnyObjectByType<EnvironmentFeedback>(); effects.ToggleReducedEffects(); yield return null;
            Assert.That(ring.rectTransform.localScale, Is.EqualTo(Vector3.one)); Assert.That(hud.GetComponent<CanvasGroup>().alpha, Is.EqualTo(1f));
            Directory.CreateDirectory("Batch6Review"); Batch3ReviewRenderer.Capture("Batch6Review/heartbeat_ring.png");
        }
    }
}
