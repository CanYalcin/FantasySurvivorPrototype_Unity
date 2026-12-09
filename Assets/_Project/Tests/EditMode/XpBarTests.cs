using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>The XP bar and level text follow the run's progress (TECHNICAL_DESIGN.md, Section 7.9).</summary>
    public sealed class XpBarTests
    {
        private GameObject m_Root;
        private EconomyConfig m_Economy;
        private RunState m_Progress;
        private RectTransform m_Fill;
        private TMP_Text m_Text;

        [SetUp]
        public void SetUp()
        {
            m_Root = new GameObject("XpBar", typeof(RectTransform));
            m_Fill = new GameObject("Fill", typeof(RectTransform)).GetComponent<RectTransform>();
            m_Fill.SetParent(m_Root.transform, false);
            m_Text = new GameObject("Level", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            m_Text.transform.SetParent(m_Root.transform, false);
            var bar = m_Root.AddComponent<XpBar>();
            var serialized = new SerializedObject(bar);
            serialized.FindProperty("m_Fill").objectReferenceValue = m_Fill;
            serialized.FindProperty("m_LevelText").objectReferenceValue = m_Text;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            m_Economy = ScriptableObject.CreateInstance<EconomyConfig>(); // base 5, growth 3
            m_Progress = new RunState(m_Economy);
            bar.Initialize(m_Progress);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Root);
            Object.DestroyImmediate(m_Economy);
        }

        [Test]
        public void StartsEmptyAtLevelOne()
        {
            Assert.That(m_Fill.anchorMax.x, Is.EqualTo(0f));
            Assert.That(m_Text.text, Is.EqualTo("Lv 1"));
        }

        [Test]
        public void FillFollowsXp()
        {
            m_Progress.AddXp(2);

            Assert.That(m_Fill.anchorMax.x, Is.EqualTo(0.4f).Within(1e-5f));
        }

        [Test]
        public void LevelUpResetsFillAndUpdatesText()
        {
            m_Progress.AddXp(6);

            Assert.That(m_Text.text, Is.EqualTo("Lv 2"));
            Assert.That(m_Fill.anchorMax.x, Is.EqualTo(1f / 8f).Within(1e-5f));
        }
    }
}
