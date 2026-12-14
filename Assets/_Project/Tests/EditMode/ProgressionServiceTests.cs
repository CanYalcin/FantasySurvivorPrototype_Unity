using System.IO;
using System.Text.RegularExpressions;
using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    /// <summary>The wallet and the results: settled, saved and kept (TECHNICAL_DESIGN.md, Sections 6 and 10).</summary>
    public sealed class ProgressionServiceTests
    {
        private string m_Folder;
        private ProgressionService m_Progression;

        [SetUp]
        public void SetUp()
        {
            m_Folder = Path.Combine(Path.GetTempPath(), "save-test-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(m_Folder);
            m_Progression = Restarted();
        }

        [TearDown]
        public void TearDown()
        {
            Directory.Delete(m_Folder, true);
        }

        /// <summary>What the game has after closing and starting again.</summary>
        private ProgressionService Restarted() => new ProgressionService(new SaveService(m_Folder), 100);

        private static RunSummary Run(bool won, float seconds, int runGold) => new RunSummary(won, seconds, 900f, 10, runGold, 100);

        private string Blocker => Path.Combine(m_Folder, "profile.json.tmp");

        [Test]
        public void AFreshProfileStartsWithTheInitialGoldAndIsWritten()
        {
            Assert.That(m_Progression.Gold, Is.EqualTo(100));
            Assert.That(m_Progression.HasUnsavedChanges, Is.False);
            Assert.That(new SaveService(m_Folder).LoadProfile().Gold, Is.EqualTo(100));
        }

        [Test]
        public void SettlementAddsGoldAndSaves()
        {
            int changes = 0;
            m_Progression.Changed += () => changes++;

            m_Progression.ApplySettlement("stage01", Run(won: false, 60f, 20));
            m_Progression.ApplySettlement("stage01", Run(won: true, 960f, 50));

            Assert.That(m_Progression.Gold, Is.EqualTo(100 + 20 + 150));
            Assert.That(changes, Is.EqualTo(2));
            ProgressionService restarted = Restarted();
            Assert.That(restarted.Gold, Is.EqualTo(270));
            Assert.That(restarted.ResultFor("stage01").FastestVictorySeconds, Is.EqualTo(960));
        }

        [Test]
        public void SettlementReportsANewBest()
        {
            Assert.That(m_Progression.ApplySettlement("stage01", Run(false, 60f, 0)), Is.False);
            Assert.That(m_Progression.ApplySettlement("stage01", Run(false, 61f, 0)), Is.True);
            Assert.That(m_Progression.ApplySettlement("stage02", Run(false, 99f, 0)), Is.False);
        }

        [Test]
        public void FailedSaveKeepsTheGoldAndRetries()
        {
            Directory.CreateDirectory(Blocker);
            LogAssert.Expect(LogType.Warning, new Regex("could not be written"));

            m_Progression.ApplySettlement("stage01", Run(false, 60f, 20));
            Assert.That(m_Progression.Gold, Is.EqualTo(120));
            Assert.That(m_Progression.HasUnsavedChanges, Is.True);

            Directory.Delete(Blocker);
            m_Progression.SaveIfNeeded();
            Assert.That(m_Progression.HasUnsavedChanges, Is.False);
            Assert.That(Restarted().Gold, Is.EqualTo(120));
        }

        [Test]
        public void StartOverRestoresTheInitialGoldAndClearsResults()
        {
            m_Progression.AddGold(50);
            m_Progression.ApplySettlement("stage01", Run(true, 960f, 0));

            m_Progression.StartOver();

            Assert.That(m_Progression.Gold, Is.EqualTo(100));
            Assert.That(m_Progression.ResultFor("stage01"), Is.Null);
            Assert.That(Restarted().Gold, Is.EqualTo(100));
        }
    }
}
