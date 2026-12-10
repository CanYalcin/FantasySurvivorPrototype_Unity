using Game.Runtime;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>The run timer counts down to the stage boss and stays red at 00:00 (TECHNICAL_DESIGN.md, Section 7.9).</summary>
    public sealed class RunTimerTests
    {
        private static readonly Color s_Expired = Color.red;

        private GameObject m_Root;
        private RunTimer m_Timer;
        private TMP_Text m_Text;

        [SetUp]
        public void SetUp()
        {
            m_Root = new GameObject("RunTimer", typeof(RectTransform));
            m_Text = m_Root.AddComponent<TextMeshProUGUI>();
            m_Timer = m_Root.AddComponent<RunTimer>();
            var serialized = new SerializedObject(m_Timer);
            serialized.FindProperty("m_Text").objectReferenceValue = m_Text;
            serialized.FindProperty("m_NormalColor").colorValue = Color.white;
            serialized.FindProperty("m_ExpiredColor").colorValue = s_Expired;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Root);
        }

        [Test]
        public void SecondsRemainingRoundsUpAndNeverGoesNegative()
        {
            Assert.That(RunTimer.SecondsRemaining(900f, 0f), Is.EqualTo(900));
            Assert.That(RunTimer.SecondsRemaining(900f, 0.5f), Is.EqualTo(900));
            Assert.That(RunTimer.SecondsRemaining(900f, 899.5f), Is.EqualTo(1));
            Assert.That(RunTimer.SecondsRemaining(900f, 900f), Is.EqualTo(0));
            Assert.That(RunTimer.SecondsRemaining(900f, 950f), Is.EqualTo(0));
        }

        [Test]
        public void ShowsFifteenMinutesAtStart()
        {
            m_Timer.SetBossTime(900f);
            m_Timer.Refresh(0f);

            Assert.That(m_Text.text, Is.EqualTo("15:00"));
            Assert.That(m_Text.color, Is.EqualTo(Color.white));
        }

        [Test]
        public void ShowsTheLastSecond()
        {
            m_Timer.SetBossTime(900f);
            m_Timer.Refresh(899.5f);

            Assert.That(m_Text.text, Is.EqualTo("00:01"));
        }

        [Test]
        public void TurnsRedAndStaysAtZero()
        {
            m_Timer.SetBossTime(900f);
            m_Timer.Refresh(900f);
            Assert.That(m_Text.text, Is.EqualTo("00:00"));
            Assert.That(m_Text.color, Is.EqualTo(s_Expired));

            m_Timer.Refresh(950f);
            Assert.That(m_Text.text, Is.EqualTo("00:00"));
            Assert.That(m_Text.color, Is.EqualTo(s_Expired));
        }

        [Test]
        public void FormatsLongTimesInMinutes()
        {
            m_Timer.SetBossTime(3665f);
            m_Timer.Refresh(0f);

            Assert.That(m_Text.text, Is.EqualTo("61:05"));
        }
    }
}
