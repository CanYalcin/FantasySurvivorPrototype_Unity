using Game.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// The health bar above the player follows the health fraction from its left edge and updates when health visibly
    /// changes, not on every regeneration tick (TECHNICAL_DESIGN.md, Section 7.9).
    /// </summary>
    public sealed class HealthBarTests
    {
        private const float k_Width = 1f;

        private GameObject m_Player;
        private GameObject m_Bar;
        private PlayerHealth m_Health;
        private Transform m_Fill;

        [SetUp]
        public void SetUp()
        {
            m_Player = new GameObject("Player");
            m_Health = m_Player.AddComponent<PlayerHealth>(); // default maximum 100
            m_Bar = new GameObject("HealthBar");
            m_Fill = new GameObject("Fill").transform;
            m_Fill.SetParent(m_Bar.transform, false);
            m_Fill.localScale = new Vector3(k_Width, 0.15f, 1f); // full bar, centred on the bar
            var bar = m_Bar.AddComponent<HealthBar>();
            var serialized = new SerializedObject(bar);
            serialized.FindProperty("m_Fill").objectReferenceValue = m_Fill;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            bar.Initialize(m_Health);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Bar);
            Object.DestroyImmediate(m_Player);
        }

        private float LeftEdge => m_Fill.localPosition.x - m_Fill.localScale.x * 0.5f;

        [Test]
        public void ShowsTheHealthFractionFromTheLeftEdge()
        {
            m_Health.TakeDamage(50f);

            Assert.That(m_Fill.localScale.x, Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(LeftEdge, Is.EqualTo(-0.5f).Within(1e-5f));
        }

        [Test]
        public void IgnoresARegenerationTickTooSmallToSee()
        {
            m_Health.TakeDamage(50f);
            m_Health.Tick(1f / 60f); // 0.5 health per second for one frame

            Assert.That(m_Fill.localScale.x, Is.EqualTo(0.5f).Within(1e-5f));
        }

        [Test]
        public void ShowsAccumulatedRegenerationOnceVisible()
        {
            m_Health.TakeDamage(50f);
            for (int i = 0; i < 120; i++)
                m_Health.Tick(1f / 60f); // two seconds: +1 health

            Assert.That(m_Fill.localScale.x, Is.EqualTo(0.51f).Within(1e-3f));
        }

        [Test]
        public void ReachesEmptyAndFullExactly()
        {
            m_Health.TakeDamage(99.9f);
            m_Health.Heal(100f);
            Assert.That(m_Fill.localScale.x, Is.EqualTo(1f));

            m_Health.TakeDamage(1000f);
            Assert.That(m_Fill.localScale.x, Is.EqualTo(0f));
            Assert.That(LeftEdge, Is.EqualTo(-0.5f).Within(1e-5f));
        }
    }
}
