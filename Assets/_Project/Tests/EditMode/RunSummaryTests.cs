using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>The settled numbers of a finished run (TECHNICAL_DESIGN.md, Section 6).</summary>
    public sealed class RunSummaryTests
    {
        [TestCase(true, 243)]
        [TestCase(false, 143)]
        public void GoldIncludesTheRewardOnlyOnVictory(bool won, int expected)
        {
            Assert.That(new RunSummary(won, 60f, 900f, 0, 143, 100).Gold, Is.EqualTo(expected));
        }

        [TestCase(false, 762.9f, true)]
        [TestCase(false, 899.9f, true)]
        [TestCase(false, 900f, false)]
        [TestCase(true, 800f, false)]
        public void EndedBeforeBossOnlyForADefeatBeforeTheBossTime(bool won, float runTime, bool expected)
        {
            Assert.That(new RunSummary(won, runTime, 900f, 0, 0, 0).EndedBeforeBoss, Is.EqualTo(expected));
        }

        [Test]
        public void SecondsAreWholeSecondsPlayed()
        {
            var summary = new RunSummary(false, 762.9f, 900f, 0, 0, 0);

            Assert.That(summary.Seconds, Is.EqualTo(762));
            Assert.That(summary.BossSeconds, Is.EqualTo(900));
        }
    }
}
