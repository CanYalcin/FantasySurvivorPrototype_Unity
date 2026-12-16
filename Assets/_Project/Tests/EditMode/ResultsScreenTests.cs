using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using TMPro;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>The Results screen shown when a run ends (TECHNICAL_DESIGN.md, Sections 6 and 11).</summary>
    public sealed class ResultsScreenTests
    {
        private GameObject m_Root;
        private GameObject m_Visual;
        private GameObject m_Defeat;
        private GameObject m_Victory;
        private GameObject m_NewBest;
        private GameObject m_SaveFailed;
        private TMP_Text m_Time;
        private TMP_Text m_Kills;
        private TMP_Text m_Gold;
        private ResultsScreen m_Screen;
        private CanvasGroup m_Group;
        private GameObject m_Statistics;
        private int m_Continues;

        [SetUp]
        public void SetUp()
        {
            m_Root = new GameObject("Test Root", typeof(RectTransform));
            m_Visual = Child("Visual");
            m_Group = m_Visual.AddComponent<CanvasGroup>();
            m_Defeat = Child("Defeat");
            m_Victory = Child("Victory");
            m_Time = Child("Time").AddComponent<TextMeshProUGUI>();
            m_Kills = Child("Kills").AddComponent<TextMeshProUGUI>();
            m_Gold = Child("Gold").AddComponent<TextMeshProUGUI>();
            m_NewBest = Child("New Best");
            m_SaveFailed = Child("Save Failed");
            m_Screen = m_Root.AddComponent<ResultsScreen>();
            TestAttack.Set(m_Screen, ("m_Root", m_Visual), ("m_Group", m_Group), ("m_DefeatTitle", m_Defeat), ("m_VictoryTitle", m_Victory),
                ("m_NewBest", m_NewBest), ("m_SaveFailed", m_SaveFailed), ("m_Time", m_Time), ("m_Kills", m_Kills), ("m_Gold", m_Gold), ("m_Build", Child("Build").AddComponent<SlotRowsView>()), ("m_Statistics", (m_Statistics = Child("Statistics")).AddComponent<StatisticsPanel>()));
            m_Continues = 0;
            m_Screen.Initialize(new Loadout(), () => m_Continues++);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Root);
        }

        private GameObject Child(string name)
        {
            var child = new GameObject(name, typeof(RectTransform));
            child.transform.SetParent(m_Root.transform, false);
            return child;
        }

        private static RunSummary Summary(bool won = false, float seconds = 60f) => new RunSummary(won, seconds, 900f, 1284, 143, 100);

        [Test]
        public void IsHiddenUntilTheRunEnds()
        {
            Assert.That(m_Visual.activeSelf, Is.False);
            m_Screen.Continue();
            Assert.That(m_Continues, Is.Zero);

            m_Screen.Show(Summary());

            Assert.That(m_Visual.activeSelf, Is.True);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ShowsTheTitleOfTheOutcome(bool won)
        {
            m_Screen.Show(Summary(won));

            Assert.That(m_Victory.activeSelf, Is.EqualTo(won));
            Assert.That(m_Defeat.activeSelf, Is.EqualTo(!won));
        }

        [TestCase(false, 762f, "12:42 / 15:00")]
        [TestCase(false, 968f, "16:08")]
        [TestCase(true, 968f, "16:08")]
        public void ShowsTheTimeAndBeforeTheBossItsGoal(bool won, float seconds, string expected)
        {
            m_Screen.Show(Summary(won, seconds));

            Assert.That(m_Time.text, Is.EqualTo(expected));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ShowsNewBestOnlyWhenItIsOne(bool newBest)
        {
            m_Screen.Show(Summary(), newBest: newBest);

            Assert.That(m_NewBest.activeSelf, Is.EqualTo(newBest));
            Assert.That(m_SaveFailed.activeSelf, Is.False);
        }

        [Test]
        public void ShowsTheSaveWarningOnlyWhenSavingFailed()
        {
            m_Screen.Show(Summary(), saveFailed: true);

            Assert.That(m_SaveFailed.activeSelf, Is.True);
            Assert.That(m_NewBest.activeSelf, Is.False);
        }

        [Test]
        public void ShowsKillsAndGold()
        {
            m_Screen.Show(Summary(won: true));

            Assert.That(m_Kills.text, Is.EqualTo("1284"));
            Assert.That(m_Gold.text, Is.EqualTo("+243"));
        }

        [Test]
        public void BackClosesTheStatisticsFirst()
        {
            m_Screen.Show(Summary());
            m_Screen.Tick(1f);
            Assert.That(m_Statistics.activeSelf, Is.False);

            m_Screen.OpenStatistics();
            m_Screen.HandleBack();
            Assert.That(m_Statistics.activeSelf, Is.False);
            Assert.That(m_Continues, Is.Zero);

            m_Screen.HandleBack();
            Assert.That(m_Continues, Is.EqualTo(1));
        }

        [Test]
        public void ContinueIsLockedDuringTheFade()
        {
            m_Screen.Show(Summary());

            m_Screen.Tick(0.49f);
            m_Screen.Continue();
            Assert.That(m_Continues, Is.Zero);

            m_Screen.Tick(0.02f);
            m_Screen.Continue();
            Assert.That(m_Continues, Is.EqualTo(1));
        }

        // A button clicks on release, so a press made during the fade would still count after it.
        [Test]
        public void PressesDuringTheFadeDoNotReachTheButton()
        {
            m_Screen.Show(Summary());
            Assert.That(m_Group.blocksRaycasts, Is.False);

            m_Screen.Tick(0.49f);
            Assert.That(m_Group.blocksRaycasts, Is.False);

            m_Screen.Tick(0.02f);
            Assert.That(m_Group.blocksRaycasts, Is.True);
        }

        [Test]
        public void ContinueFiresOnce()
        {
            m_Screen.Show(Summary());
            m_Screen.Tick(1f);

            m_Screen.Continue();
            m_Screen.Continue();

            Assert.That(m_Continues, Is.EqualTo(1));
        }
    }
}
