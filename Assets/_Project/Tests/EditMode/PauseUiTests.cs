using Game.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>The pause button and pause screen follow the pause reasons and the run (TECHNICAL_DESIGN.md, Section 6).</summary>
    public sealed class PauseUiTests
    {
        private GameObject m_Root;
        private GameObject m_ButtonRoot;
        private GameObject m_ScreenRoot;
        private PauseController m_Pause;
        private RunController m_Run;
        private PauseButton m_Button;
        private PauseScreen m_Screen;

        [SetUp]
        public void SetUp()
        {
            m_Root = new GameObject("Test Root");
            m_Pause = new PauseController();
            m_Run = new RunController();

            m_ButtonRoot = new GameObject("Button Visual");
            m_ButtonRoot.transform.SetParent(m_Root.transform, false);
            m_Button = m_Root.AddComponent<PauseButton>();
            var button = new SerializedObject(m_Button);
            button.FindProperty("m_Root").objectReferenceValue = m_ButtonRoot;
            button.ApplyModifiedPropertiesWithoutUndo();
            m_Button.Initialize(m_Pause, m_Run);

            m_ScreenRoot = new GameObject("Screen Visual");
            m_ScreenRoot.transform.SetParent(m_Root.transform, false);
            m_Screen = m_Root.AddComponent<PauseScreen>();
            var screen = new SerializedObject(m_Screen);
            screen.FindProperty("m_Root").objectReferenceValue = m_ScreenRoot;
            screen.ApplyModifiedPropertiesWithoutUndo();
            m_Screen.Initialize(m_Pause);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Root);
        }

        [Test]
        public void PauseScreenFollowsThePauseMenuReason()
        {
            Assert.That(m_ScreenRoot.activeSelf, Is.False);

            m_Pause.Add(PauseReason.AppBackground);
            Assert.That(m_ScreenRoot.activeSelf, Is.False);

            m_Pause.Add(PauseReason.PauseMenu); // already paused: the screen must still open
            Assert.That(m_ScreenRoot.activeSelf, Is.True);

            m_Screen.Resume();
            Assert.That(m_ScreenRoot.activeSelf, Is.False);
            Assert.That(m_Pause.Has(PauseReason.PauseMenu), Is.False);
        }

        [Test]
        public void PauseButtonHidesWhilePausedAndAfterTheRunEnds()
        {
            Assert.That(m_ButtonRoot.activeSelf, Is.True);

            m_Pause.Add(PauseReason.PauseMenu);
            Assert.That(m_ButtonRoot.activeSelf, Is.False);

            m_Pause.Remove(PauseReason.PauseMenu);
            Assert.That(m_ButtonRoot.activeSelf, Is.True);

            m_Run.EndRun(RunOutcome.Defeat);
            Assert.That(m_ButtonRoot.activeSelf, Is.False);
        }

        [Test]
        public void PressingThePauseButtonOpensTheMenu()
        {
            m_Button.Press();

            Assert.That(m_Pause.Has(PauseReason.PauseMenu), Is.True);
        }
    }
}
