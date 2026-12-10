using System.Collections.Generic;
using System.Linq;
using Game.Core;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>Level-up choice generation, slots, fallback and reroll rules (TECHNICAL_DESIGN.md, Section 7.7).</summary>
    public sealed class LevelUpServiceTests
    {
        private SkillDefinition m_BasicAttack;
        private List<PassiveDefinition> m_Pool;
        private Loadout m_Loadout;
        private readonly List<LevelUpChoice> m_Choices = new List<LevelUpChoice>();
        private readonly List<SkillDefinition> m_NoSkills = new List<SkillDefinition>();
        private readonly List<SkillDefinition> m_Skills = new List<SkillDefinition>();

        [SetUp]
        public void SetUp()
        {
            m_BasicAttack = ScriptableObject.CreateInstance<SkillDefinition>();
            m_Pool = new List<PassiveDefinition>();
            for (int i = 0; i < 5; i++)
                m_Pool.Add(PlayerStatsTests.CreatePassive((PassiveStat)(i % 4), 0.1f));
            m_Loadout = new Loadout();
            m_Loadout.AddSkill(m_BasicAttack);
            m_Choices.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_BasicAttack);
            foreach (PassiveDefinition p in m_Pool)
                Object.DestroyImmediate(p);
            foreach (SkillDefinition s in m_Skills)
                Object.DestroyImmediate(s);
            m_Skills.Clear();
        }

        private SkillDefinition NewSkill()
        {
            var skill = ScriptableObject.CreateInstance<SkillDefinition>();
            m_Skills.Add(skill);
            return skill;
        }

        [Test]
        public void OffersNewSkillsWhileASkillSlotIsFree()
        {
            var pool = new List<SkillDefinition> { NewSkill(), NewSkill(), NewSkill() };
            var offered = new HashSet<SkillDefinition>();
            for (int seed = 0; seed < 50; seed++)
            {
                LevelUpService.Generate(m_Loadout, pool, new List<PassiveDefinition>(), new System.Random(seed), m_Choices);
                foreach (LevelUpChoice choice in m_Choices.Where(c => c.Kind == LevelUpChoiceKind.NewSkill))
                {
                    Assert.That(choice.FromLevel, Is.EqualTo(0));
                    Assert.That(choice.ToLevel, Is.EqualTo(1));
                    offered.Add(choice.Skill);
                }
            }

            Assert.That(offered, Is.EquivalentTo(pool));
            Assert.That(LevelUpService.CountCandidates(m_Loadout, pool, new List<PassiveDefinition>()), Is.EqualTo(4));
        }

        [Test]
        public void NoNewSkillWhenSkillSlotsAreFull()
        {
            for (int i = 0; i < 3; i++)
                m_Loadout.AddSkill(NewSkill());
            var pool = new List<SkillDefinition> { NewSkill() };

            for (int seed = 0; seed < 50; seed++)
            {
                LevelUpService.Generate(m_Loadout, pool, m_Pool, new System.Random(seed), m_Choices);
                Assert.That(m_Choices.Any(c => c.Kind == LevelUpChoiceKind.NewSkill), Is.False);
            }

            Assert.That(LevelUpService.CountCandidates(m_Loadout, pool, new List<PassiveDefinition>()), Is.EqualTo(4));
        }

        [Test]
        public void ApplyingANewSkillAddsItAtLevelOne()
        {
            SkillDefinition skill = NewSkill();
            LevelUpService.Apply(m_Loadout, new LevelUpChoice(LevelUpChoiceKind.NewSkill, skill, 0, 1));

            Assert.That(m_Loadout.Skills, Does.Contain(skill));
            Assert.That(m_Loadout.SkillLevel(skill), Is.EqualTo(1));
        }

        private void MaxOut(PassiveDefinition passive)
        {
            for (int level = 0; level < Loadout.MaxLevel; level++)
                LevelUpService.Apply(m_Loadout, new LevelUpChoice(
                    m_Loadout.PassiveLevel(passive) == 0 ? LevelUpChoiceKind.NewPassive : LevelUpChoiceKind.UpgradePassive,
                    passive, m_Loadout.PassiveLevel(passive), m_Loadout.PassiveLevel(passive) + 1));
        }

        private void MaxBasicAttack()
        {
            while (m_Loadout.SkillLevel(m_BasicAttack) < Loadout.MaxLevel)
            {
                int level = m_Loadout.SkillLevel(m_BasicAttack);
                LevelUpService.Apply(m_Loadout, new LevelUpChoice(LevelUpChoiceKind.UpgradeSkill, m_BasicAttack, level, level + 1));
            }
        }

        [Test]
        public void OffersThreeDistinctChoices()
        {
            LevelUpService.Generate(m_Loadout, m_NoSkills, m_Pool, new System.Random(1), m_Choices);

            Assert.That(m_Choices.Count, Is.EqualTo(3));
            Assert.That(m_Choices.Select(c => c.Definition).Distinct().Count(), Is.EqualTo(3));
        }

        [Test]
        public void NeverOffersAMaxedItem()
        {
            MaxBasicAttack();
            for (int seed = 0; seed < 50; seed++)
            {
                LevelUpService.Generate(m_Loadout, m_NoSkills, m_Pool, new System.Random(seed), m_Choices);
                Assert.That(m_Choices.Any(c => c.Definition == m_BasicAttack), Is.False);
            }
        }

        [Test]
        public void NoNewPassiveWhenPassiveSlotsAreFull()
        {
            for (int i = 0; i < 4; i++)
                LevelUpService.Apply(m_Loadout, new LevelUpChoice(LevelUpChoiceKind.NewPassive, m_Pool[i], 0, 1));

            for (int seed = 0; seed < 50; seed++)
            {
                LevelUpService.Generate(m_Loadout, m_NoSkills, m_Pool, new System.Random(seed), m_Choices);
                Assert.That(m_Choices.Any(c => c.Definition == m_Pool[4]), Is.False, "the fifth passive cannot be taken");
                Assert.That(m_Choices.All(c => c.Kind != LevelUpChoiceKind.NewPassive), Is.True);
            }
        }

        [Test]
        public void OffersFewerWhenFewerRemain()
        {
            var onePassivePool = new List<PassiveDefinition> { m_Pool[0] };

            LevelUpService.Generate(m_Loadout, m_NoSkills, onePassivePool, new System.Random(1), m_Choices);

            Assert.That(m_Choices.Count, Is.EqualTo(2)); // basic attack upgrade and the one new passive
        }

        [Test]
        public void OffersExactlyHealAndGoldWhenNothingRemains()
        {
            MaxBasicAttack();
            for (int i = 0; i < 4; i++)
                MaxOut(m_Pool[i]);

            LevelUpService.Generate(m_Loadout, m_NoSkills, m_Pool, new System.Random(1), m_Choices);

            Assert.That(m_Choices.Select(c => c.Kind), Is.EqualTo(new[] { LevelUpChoiceKind.Heal, LevelUpChoiceKind.Gold }));
        }

        [Test]
        public void ApplyRaisesLevelsAndFillsSlots()
        {
            LevelUpService.Apply(m_Loadout, new LevelUpChoice(LevelUpChoiceKind.UpgradeSkill, m_BasicAttack, 1, 2));
            LevelUpService.Apply(m_Loadout, new LevelUpChoice(LevelUpChoiceKind.NewPassive, m_Pool[0], 0, 1));

            Assert.That(m_Loadout.SkillLevel(m_BasicAttack), Is.EqualTo(2));
            Assert.That(m_Loadout.PassiveLevel(m_Pool[0]), Is.EqualTo(1));
            Assert.That(m_Loadout.Passives, Is.EqualTo(new[] { m_Pool[0] }));
        }

        [Test]
        public void SameSeedSameChoices()
        {
            var other = new List<LevelUpChoice>();
            LevelUpService.Generate(m_Loadout, m_NoSkills, m_Pool, new System.Random(9), m_Choices);
            LevelUpService.Generate(m_Loadout, m_NoSkills, m_Pool, new System.Random(9), other);

            Assert.That(other, Is.EqualTo(m_Choices));
        }

        [Test]
        public void RerollAvailableOnceWithMoreThanThreeCandidates()
        {
            LevelUpService.Generate(m_Loadout, m_NoSkills, m_Pool, new System.Random(1), m_Choices);
            int candidates = LevelUpService.CountCandidates(m_Loadout, m_NoSkills, m_Pool);

            Assert.That(candidates, Is.EqualTo(6)); // basic attack + five new passives
            Assert.That(LevelUpService.CanReroll(true, m_Choices, candidates), Is.True);
            Assert.That(LevelUpService.CanReroll(false, m_Choices, candidates), Is.False, "already used");
        }

        [Test]
        public void RerollUnavailableDuringTheFallback()
        {
            MaxBasicAttack();
            for (int i = 0; i < 4; i++)
                MaxOut(m_Pool[i]);
            LevelUpService.Generate(m_Loadout, m_NoSkills, m_Pool, new System.Random(1), m_Choices);

            Assert.That(LevelUpService.CanReroll(true, m_Choices, LevelUpService.CountCandidates(m_Loadout, m_NoSkills, m_Pool)), Is.False);
        }

        [Test]
        public void RerollUnavailableWithThreeOrFewerCandidates()
        {
            var smallPool = new List<PassiveDefinition> { m_Pool[0], m_Pool[1] };
            LevelUpService.Generate(m_Loadout, m_NoSkills, smallPool, new System.Random(1), m_Choices);
            int candidates = LevelUpService.CountCandidates(m_Loadout, m_NoSkills, smallPool);

            Assert.That(candidates, Is.EqualTo(3));
            Assert.That(LevelUpService.CanReroll(true, m_Choices, candidates), Is.False);
        }
    }
}
