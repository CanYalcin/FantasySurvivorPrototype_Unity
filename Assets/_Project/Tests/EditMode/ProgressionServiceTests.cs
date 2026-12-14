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
        private UpgradeDefinition m_Armor;
        private UpgradeDefinition m_Damage;

        [SetUp]
        public void SetUp()
        {
            m_Folder = Path.Combine(Path.GetTempPath(), "save-test-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(m_Folder);
            m_Armor = UpgradeTests.Create("armor", UpgradeGroup.General, (UpgradeEffect.Defence, 5f), (UpgradeEffect.Defence, 10f));
            m_Damage = UpgradeTests.Create("damage", UpgradeGroup.Warrior, (UpgradeEffect.DamagePercent, 0.03f));
            m_Progression = Restarted();
        }

        [TearDown]
        public void TearDown()
        {
            Directory.Delete(m_Folder, true);
            Object.DestroyImmediate(m_Armor);
            Object.DestroyImmediate(m_Damage);
        }

        /// <summary>What the game has after closing and starting again.</summary>
        private ProgressionService Restarted() => new ProgressionService(new SaveService(m_Folder), 100, new[] { m_Armor, m_Damage });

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

        // Level 1 costs 50, level 2 costs 100.
        [Test]
        public void BuyingTakesTheGoldRaisesTheLevelAndSaves()
        {
            int changes = 0;
            m_Progression.Changed += () => changes++;

            Assert.That(m_Progression.TryBuy(m_Armor), Is.True);

            Assert.That((m_Progression.Gold, m_Progression.LevelOf(m_Armor), changes), Is.EqualTo((50, 1, 1)));
            ProgressionService restarted = Restarted();
            Assert.That((restarted.Gold, restarted.LevelOf(m_Armor)), Is.EqualTo((50, 1)));
            Assert.That(restarted.Totals()[UpgradeEffect.Defence], Is.EqualTo(5f));
        }

        [Test]
        public void BuyingNeedsTheFullPrice()
        {
            m_Progression.AddGold(50); // 150: exactly levels 1 and 2

            Assert.That(m_Progression.TryBuy(m_Armor), Is.True);
            Assert.That(m_Progression.TryBuy(m_Armor), Is.True);
            Assert.That(m_Progression.Gold, Is.Zero);

            Assert.That(m_Progression.TryBuy(m_Damage), Is.False);
            Assert.That((m_Progression.Gold, m_Progression.LevelOf(m_Damage)), Is.EqualTo((0, 0)));
        }

        [Test]
        public void NothingIsSoldAboveTheMaximum()
        {
            m_Progression.AddGold(1000);
            Assert.That(m_Progression.TryBuy(m_Damage), Is.True);
            int gold = m_Progression.Gold;

            Assert.That(m_Progression.IsMaxed(m_Damage), Is.True);
            Assert.That(m_Progression.CanBuy(m_Damage), Is.False);
            Assert.That(m_Progression.TryBuy(m_Damage), Is.False);
            Assert.That(m_Progression.Gold, Is.EqualTo(gold));
        }

        [Test]
        public void ASavedLevelAboveTheMaximumCountsAsTheMaximum()
        {
            ProfileData profile = ProfileData.Fresh(5000);
            profile.SetUpgradeLevel("armor", 9);
            new SaveService(m_Folder).SaveProfile(profile);

            ProgressionService loaded = Restarted();

            Assert.That(loaded.LevelOf(m_Armor), Is.EqualTo(2));
            Assert.That(loaded.TryBuy(m_Armor), Is.False);
            Assert.That(loaded.Totals()[UpgradeEffect.Defence], Is.EqualTo(15f));
        }

        [Test]
        public void SkillUpgradesDoNotCountForThePlayer()
        {
            var fireball = ScriptableObject.CreateInstance<SkillDefinition>();
            var tremor = ScriptableObject.CreateInstance<SkillDefinition>();
            UpgradeDefinition upgrade = UpgradeTests.CreateForSkill(fireball, "skill_fireball", UpgradeGroup.Skill, (UpgradeEffect.SkillDamagePercent, 0.1f));
            var progression = new ProgressionService(new SaveService(m_Folder), 100, new[] { m_Armor, upgrade });
            progression.TryBuy(upgrade);
            progression.TryBuy(m_Armor);

            Assert.That(progression.Totals()[UpgradeEffect.SkillDamagePercent], Is.Zero);
            Assert.That(progression.Totals()[UpgradeEffect.Defence], Is.EqualTo(5f));
            Assert.That(progression.Totals(fireball)[UpgradeEffect.SkillDamagePercent], Is.EqualTo(0.1f));
            Assert.That(progression.Totals(fireball)[UpgradeEffect.Defence], Is.Zero);
            Assert.That(progression.Totals(tremor)[UpgradeEffect.SkillDamagePercent], Is.Zero);
            Object.DestroyImmediate(upgrade);
            Object.DestroyImmediate(fireball);
            Object.DestroyImmediate(tremor);
        }

        [Test]
        public void CanBuyAnyFollowsTheGoldAndTheLevels()
        {
            Assert.That(m_Progression.CanBuyAny, Is.True); // 100 Gold
            m_Progression.TryBuy(m_Armor);
            Assert.That(m_Progression.CanBuyAny, Is.True); // 50 left, Damage costs 50
            m_Progression.TryBuy(m_Damage);
            Assert.That(m_Progression.CanBuyAny, Is.False);

            m_Progression.AddGold(1000);
            m_Progression.TryBuy(m_Armor);
            Assert.That(m_Progression.CanBuyAny, Is.False); // everything is at its maximum
        }

        [Test]
        public void StartOverForgetsTheUpgrades()
        {
            m_Progression.MaxUpgrades();
            Assert.That(m_Progression.IsMaxed(m_Armor) && m_Progression.IsMaxed(m_Damage), Is.True);

            m_Progression.StartOver();

            Assert.That(m_Progression.LevelOf(m_Armor) + m_Progression.LevelOf(m_Damage), Is.Zero);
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
