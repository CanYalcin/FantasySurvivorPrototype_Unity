using Game.Core;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>Run progress and the temporary XP curve (TECHNICAL_DESIGN.md, Section 7.8).</summary>
    public sealed class RunStateTests
    {
        private EconomyConfig m_Economy;
        private RunState m_State;
        private int m_XpChangedCount;

        [SetUp]
        public void SetUp()
        {
            m_Economy = ScriptableObject.CreateInstance<EconomyConfig>(); // base 5, growth 3
            m_State = new RunState(m_Economy);
            m_XpChangedCount = 0;
            m_State.XpChanged += () => m_XpChangedCount++;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Economy);
        }

        [Test]
        public void CurveStepsAreFiveEightEleven()
        {
            Assert.That(XpCurve.ToNextLevel(1, 5, 3), Is.EqualTo(5));
            Assert.That(XpCurve.ToNextLevel(2, 5, 3), Is.EqualTo(8));
            Assert.That(XpCurve.ToNextLevel(3, 5, 3), Is.EqualTo(11));
            Assert.That(XpCurve.ToNextLevel(11, 5, 3, 0.2f), Is.EqualTo(55)); // 5 + 30 + 0.2 × 100
            Assert.That(m_Economy.XpToNextLevel(2), Is.EqualTo(8));
        }

        [Test]
        public void ShippedCurveKeepsUpgradesComingUntilTheStageBoss()
        {
            var economy = UnityEditor.AssetDatabase.LoadAssetAtPath<EconomyConfig>("Assets/_Project/Content/EconomyConfig.asset");
            int total = 0;
            var reached = new System.Collections.Generic.Dictionary<int, int>();
            for (int level = 1; level <= 45; level++)
            {
                reached[level] = total;
                total += economy.XpToNextLevel(level);
            }

            // Every upgrade is taken at level 43. Without permanent upgrades a run collects about 8,700 XP by 15:00 and
            // 750 more are on the ground then (bot, phase 5c), so the build is complete at about the final boss.
            Assert.That(reached[43], Is.InRange(8400, 9300));
            Assert.That(reached[20], Is.LessThanOrEqualTo(1200)); // the first minutes stay as quick as they were
        }

        [Test]
        public void CurveNeverAsksForLessThanOneXp()
        {
            // A misconfigured asset must not make AddXp loop forever.
            Assert.That(XpCurve.ToNextLevel(1, 0, 0), Is.EqualTo(1));
            Assert.That(XpCurve.ToNextLevel(3, -5, 0), Is.EqualTo(1));
        }

        [Test]
        public void StartsAtLevelOneWithNoXp()
        {
            Assert.That(m_State.Level, Is.EqualTo(1));
            Assert.That(m_State.Xp, Is.EqualTo(0));
            Assert.That(m_State.XpToNextLevel, Is.EqualTo(5));
            Assert.That(m_State.PendingLevelUps, Is.EqualTo(0));
        }

        [Test]
        public void GainBelowThresholdKeepsLevel()
        {
            Assert.That(m_State.AddXp(3), Is.EqualTo(0));
            Assert.That(m_State.Level, Is.EqualTo(1));
            Assert.That(m_State.Xp, Is.EqualTo(3));
        }

        [Test]
        public void ExactThresholdLevelsUp()
        {
            Assert.That(m_State.AddXp(5), Is.EqualTo(1));
            Assert.That(m_State.Level, Is.EqualTo(2));
            Assert.That(m_State.Xp, Is.EqualTo(0));
            Assert.That(m_State.XpToNextLevel, Is.EqualTo(8));
            Assert.That(m_State.PendingLevelUps, Is.EqualTo(1));
        }

        [Test]
        public void SurplusCarriesOver()
        {
            m_State.AddXp(7);

            Assert.That(m_State.Level, Is.EqualTo(2));
            Assert.That(m_State.Xp, Is.EqualTo(2));
        }

        [Test]
        public void OneLargeGainCrossesSeveralLevels()
        {
            Assert.That(m_State.AddXp(40), Is.EqualTo(4)); // 5 + 8 + 11 + 14 = 38
            Assert.That(m_State.Level, Is.EqualTo(5));
            Assert.That(m_State.Xp, Is.EqualTo(2));
            Assert.That(m_State.PendingLevelUps, Is.EqualTo(4));
        }

        [Test]
        public void NonPositiveAmountIsIgnored()
        {
            Assert.That(m_State.AddXp(0), Is.EqualTo(0));
            Assert.That(m_State.AddXp(-3), Is.EqualTo(0));
            Assert.That(m_State.Xp, Is.EqualTo(0));
            Assert.That(m_XpChangedCount, Is.EqualTo(0));
        }

        [Test]
        public void XpChangedIsRaisedOncePerGain()
        {
            m_State.AddXp(40);

            Assert.That(m_XpChangedCount, Is.EqualTo(1));
        }
    }
}
