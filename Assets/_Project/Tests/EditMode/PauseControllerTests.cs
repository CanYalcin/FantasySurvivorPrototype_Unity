using System.Collections.Generic;
using Game.Runtime;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>The pause-reason model with its background and back-action flows (TECHNICAL_DESIGN.md, Section 6).</summary>
    public sealed class PauseControllerTests
    {
        private PauseController m_Pause;
        private List<bool> m_PausedChanges;
        private int m_ChangedCount;

        [SetUp]
        public void SetUp()
        {
            m_Pause = new PauseController();
            m_PausedChanges = new List<bool>();
            m_ChangedCount = 0;
            m_Pause.PausedChanged += paused => m_PausedChanges.Add(paused);
            m_Pause.Changed += () => m_ChangedCount++;
        }

        [Test]
        public void NotPausedInitially()
        {
            Assert.That(m_Pause.IsPaused, Is.False);
        }

        [Test]
        public void AddingAReasonPausesAndRemovingTheLastResumes()
        {
            m_Pause.Add(PauseReason.PauseMenu);
            Assert.That(m_Pause.IsPaused, Is.True);

            m_Pause.Remove(PauseReason.PauseMenu);
            Assert.That(m_Pause.IsPaused, Is.False);
        }

        [Test]
        public void TwoReasonsRemovingOneKeepsPaused()
        {
            m_Pause.Add(PauseReason.PauseMenu);
            m_Pause.Add(PauseReason.AppBackground);

            m_Pause.Remove(PauseReason.PauseMenu);

            Assert.That(m_Pause.IsPaused, Is.True);
        }

        [Test]
        public void AnEndedRunStaysPausedWhenOtherReasonsGo()
        {
            m_Pause.Add(PauseReason.LevelUp);
            m_Pause.Add(PauseReason.RunEnded);

            m_Pause.Remove(PauseReason.LevelUp);

            Assert.That(m_Pause.IsPaused, Is.True);
            Assert.That(m_PausedChanges, Is.EqualTo(new[] { true }));
        }

        [Test]
        public void AddingTheSameReasonTwiceIsOneReason()
        {
            m_Pause.Add(PauseReason.PauseMenu);
            m_Pause.Add(PauseReason.PauseMenu);

            m_Pause.Remove(PauseReason.PauseMenu);

            Assert.That(m_Pause.IsPaused, Is.False);
        }

        [Test]
        public void PausedChangedOnlyOnTransitions()
        {
            m_Pause.Add(PauseReason.PauseMenu);
            m_Pause.Add(PauseReason.AppBackground);
            m_Pause.Remove(PauseReason.PauseMenu);
            m_Pause.Remove(PauseReason.AppBackground);

            Assert.That(m_PausedChanges, Is.EqualTo(new[] { true, false }));
        }

        [Test]
        public void ChangedIsRaisedForEveryReasonChange()
        {
            m_Pause.Add(PauseReason.PauseMenu);
            m_Pause.Add(PauseReason.AppBackground);
            m_Pause.Add(PauseReason.AppBackground); // no change
            m_Pause.Remove(PauseReason.PauseMenu);
            m_Pause.Remove(PauseReason.AppBackground);

            Assert.That(m_ChangedCount, Is.EqualTo(4));
        }

        [Test]
        public void EnterBackgroundPauses()
        {
            m_Pause.EnterBackground();

            Assert.That(m_Pause.Has(PauseReason.AppBackground), Is.True);
            Assert.That(m_Pause.IsPaused, Is.True);
        }

        [Test]
        public void ReturnOpensTheMenuBeforeClearingBackground()
        {
            m_Pause.EnterBackground();
            m_Pause.ReturnFromBackground();

            Assert.That(m_Pause.Has(PauseReason.PauseMenu), Is.True);
            Assert.That(m_Pause.Has(PauseReason.AppBackground), Is.False);
            Assert.That(m_Pause.IsPaused, Is.True);
            Assert.That(m_PausedChanges, Is.EqualTo(new[] { true }), "no unpaused moment between background and menu");
        }

        [Test]
        public void ReturnDuringLevelUpDoesNotOpenTheMenu()
        {
            m_Pause.Add(PauseReason.LevelUp);
            m_Pause.EnterBackground();
            m_Pause.ReturnFromBackground();

            Assert.That(m_Pause.Has(PauseReason.PauseMenu), Is.False);
            Assert.That(m_Pause.IsPaused, Is.True);
        }

        [Test]
        public void RepeatedEnterAndReturnBehaveAsOne()
        {
            m_Pause.EnterBackground(); // focus loss
            m_Pause.EnterBackground(); // then background
            m_Pause.ReturnFromBackground();
            m_Pause.ReturnFromBackground();

            Assert.That(m_Pause.Has(PauseReason.PauseMenu), Is.True);
            Assert.That(m_Pause.Has(PauseReason.AppBackground), Is.False);

            m_Pause.Remove(PauseReason.PauseMenu);
            Assert.That(m_Pause.IsPaused, Is.False);
        }

        [Test]
        public void ReturnWithoutEnterDoesNothing()
        {
            m_Pause.ReturnFromBackground();

            Assert.That(m_Pause.IsPaused, Is.False);
            Assert.That(m_ChangedCount, Is.EqualTo(0));
        }

        [Test]
        public void BackOpensTheMenu()
        {
            Assert.That(m_Pause.HandleBack(), Is.True);
            Assert.That(m_Pause.Has(PauseReason.PauseMenu), Is.True);
        }

        [Test]
        public void BackOnTheMenuResumes()
        {
            m_Pause.Add(PauseReason.PauseMenu);

            Assert.That(m_Pause.HandleBack(), Is.True);
            Assert.That(m_Pause.IsPaused, Is.False);
        }

        [Test]
        public void BackDuringLevelUpDoesNothing()
        {
            m_Pause.Add(PauseReason.LevelUp);

            Assert.That(m_Pause.HandleBack(), Is.False);
            Assert.That(m_Pause.Has(PauseReason.PauseMenu), Is.False);
        }

        [Test]
        public void BackWithOnlyBackgroundOpensTheMenu()
        {
            m_Pause.EnterBackground();

            Assert.That(m_Pause.HandleBack(), Is.True);
            Assert.That(m_Pause.Has(PauseReason.PauseMenu), Is.True);
        }
    }
}
