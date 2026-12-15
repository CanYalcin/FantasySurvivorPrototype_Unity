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
        private GameObject m_Menu;
        private GameObject m_Confirm;
        private GameObject m_Settings;
        private int m_Abandons;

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
            m_Menu = new GameObject("Menu");
            m_Menu.transform.SetParent(m_ScreenRoot.transform, false);
            m_Confirm = new GameObject("Confirm");
            m_Confirm.transform.SetParent(m_ScreenRoot.transform, false);
            screen.FindProperty("m_Menu").objectReferenceValue = m_Menu;
            screen.FindProperty("m_Confirm").objectReferenceValue = m_Confirm;
            m_Settings = new GameObject("Settings");
            m_Settings.transform.SetParent(m_ScreenRoot.transform, false);
            screen.FindProperty("m_Settings").objectReferenceValue = m_Settings.AddComponent<SettingsScreen>();
            screen.ApplyModifiedPropertiesWithoutUndo();
            m_Abandons = 0;
            m_Screen.Initialize(m_Pause, abandon: () => m_Abandons++);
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
        public void BackFromSettingsReturnsToThePauseMenu()
        {
            m_Pause.Add(PauseReason.PauseMenu);
            Assert.That(m_Settings.activeSelf, Is.False);

            m_Screen.OpenSettings();
            Assert.That(m_Settings.activeSelf, Is.True);

            Assert.That(m_Screen.HandleBack(), Is.True);
            Assert.That(m_Settings.activeSelf, Is.False);
            Assert.That(m_Pause.Has(PauseReason.PauseMenu) && m_Menu.activeSelf, Is.True);
            Assert.That(m_Screen.HandleBack(), Is.False);
        }

        [Test]
        public void LeavingTheAppClosesSettings()
        {
            m_Pause.Add(PauseReason.PauseMenu);
            m_Screen.OpenSettings();

            m_Pause.Add(PauseReason.AppBackground);

            Assert.That(m_Settings.activeSelf, Is.False);
            Assert.That(m_ScreenRoot.activeSelf && m_Menu.activeSelf, Is.True);
        }

        private void AssertShowsConfirmation(bool confirming)
        {
            Assert.That(m_Confirm.activeSelf, Is.EqualTo(confirming));
            Assert.That(m_Menu.activeSelf, Is.EqualTo(!confirming));
        }

        [Test]
        public void AbandonAsksFirst()
        {
            m_Pause.Add(PauseReason.PauseMenu);
            AssertShowsConfirmation(false);

            m_Screen.AskAbandon();

            AssertShowsConfirmation(true);
            Assert.That(m_Abandons, Is.Zero);

            m_Screen.KeepPlaying();

            AssertShowsConfirmation(false);
            Assert.That(m_Pause.IsPaused, Is.True);
            Assert.That(m_Abandons, Is.Zero);
        }

        [Test]
        public void BackClosesTheConfirmationAndStaysPaused()
        {
            m_Pause.Add(PauseReason.PauseMenu);
            m_Screen.AskAbandon();

            Assert.That(m_Screen.HandleBack(), Is.True);
            AssertShowsConfirmation(false);
            Assert.That(m_Pause.Has(PauseReason.PauseMenu), Is.True);

            Assert.That(m_Screen.HandleBack(), Is.False);
        }

        [Test]
        public void ConfirmClosesThePauseMenuAndAbandonsOnce()
        {
            m_Pause.Add(PauseReason.PauseMenu);
            m_Screen.AskAbandon();

            m_Screen.ConfirmAbandon();
            m_Screen.ConfirmAbandon();

            Assert.That(m_Pause.IsPaused, Is.False);
            Assert.That(m_ScreenRoot.activeSelf, Is.False);
            Assert.That(m_Abandons, Is.EqualTo(1));
        }

        [Test]
        public void GoingToTheBackgroundClosesTheConfirmation()
        {
            m_Pause.Add(PauseReason.PauseMenu);
            m_Screen.AskAbandon();

            m_Pause.EnterBackground();
            m_Pause.ReturnFromBackground();

            Assert.That(m_ScreenRoot.activeSelf, Is.True);
            AssertShowsConfirmation(false);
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
