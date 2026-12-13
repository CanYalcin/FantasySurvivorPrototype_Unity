using Game.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Tests
{
    /// <summary>
    /// The safe-area margin, the low-health edge tint and the defeat overlay (GAME_DESIGN_OVERVIEW.md, Gameplay HUD and
    /// player feedback; TECHNICAL_DESIGN.md, Sections 7.1 and 7.9).
    /// </summary>
    public sealed class HudFeedbackTests
    {
        private GameObject m_Root;

        [SetUp]
        public void SetUp()
        {
            m_Root = new GameObject("Test Root");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Root);
        }

        [TestCase(160f, 1f, 16f)]
        [TestCase(480f, 1f, 48f)]
        [TestCase(320f, 2f, 16f)]
        [TestCase(0f, 1f, 16f)]
        [TestCase(float.NaN, 1f, 16f)]
        [TestCase(160f, 0f, 16f)]
        public void SafeAreaMarginIsSixteenDp(float dpi, float canvasScale, float expectedCanvasUnits)
        {
            Assert.That(SafeAreaFitter.MarginInCanvasUnits(16f, dpi, canvasScale), Is.EqualTo(expectedCanvasUnits).Within(1e-4f));
        }

        [Test]
        public void LowHealthTintShowsOnlyBelowThirtyPercent()
        {
            PlayerHealth health = CreateChild("Player").AddComponent<PlayerHealth>(); // maximum 100
            Image image = CreateChild("Overlay").AddComponent<Image>();
            var overlay = image.gameObject.AddComponent<LowHealthOverlay>();
            var serialized = new SerializedObject(overlay);
            serialized.FindProperty("m_Overlay").objectReferenceValue = image;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            overlay.Initialize(health);
            Assert.That(image.enabled, Is.False, "full health");

            health.TakeDamage(70f);
            Assert.That(image.enabled, Is.False, "exactly 30%");

            health.TakeDamage(1f);
            Assert.That(image.enabled, Is.True, "29%");

            health.Heal(2f);
            Assert.That(image.enabled, Is.False, "31%");
        }

        [TestCase(RunOutcome.Defeat)]
        [TestCase(RunOutcome.Victory)]
        public void OverlayShowsTheOutcome(RunOutcome outcome)
        {
            GameObject defeat = CreateChild("Defeat");
            GameObject victory = CreateChild("Victory");
            defeat.SetActive(false);
            victory.SetActive(false);
            var overlay = CreateChild("Run End Overlay").AddComponent<RunEndOverlay>();
            TestAttack.Set(overlay, ("m_DefeatRoot", defeat), ("m_VictoryRoot", victory));
            var controller = new RunController();
            overlay.Initialize(controller);
            Assert.That(defeat.activeSelf || victory.activeSelf, Is.False);

            controller.EndRun(outcome);
            Assert.That(defeat.activeSelf, Is.EqualTo(outcome == RunOutcome.Defeat));
            Assert.That(victory.activeSelf, Is.EqualTo(outcome == RunOutcome.Victory));
        }

        private GameObject CreateChild(string name)
        {
            var child = new GameObject(name, typeof(RectTransform));
            child.transform.SetParent(m_Root.transform, false);
            return child;
        }
    }
}
