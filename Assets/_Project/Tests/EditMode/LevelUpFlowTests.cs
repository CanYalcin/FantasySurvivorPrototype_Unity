using System.Collections.Generic;
using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>The level-up flow in the run: opening, choosing, queueing, fallback and reroll (TECHNICAL_DESIGN.md, Sections 6 and 7.7).</summary>
    public sealed class LevelUpFlowTests
    {
        private GameObject m_Root;
        private PlayerHealth m_Health;
        private RunSession m_Run;
        private PauseController m_Pause;
        private EconomyConfig m_Economy;
        private MeleeArcBehaviour m_Arc;
        private SkillDefinition m_Skill;
        private SkillInstance m_BasicAttack;
        private List<PassiveDefinition> m_Pool;
        private Loadout m_Loadout;
        private PlayerStats m_Stats;
        private readonly List<Object> m_Created = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            m_Root = new GameObject("Test Root");
            var player = new GameObject("Player");
            player.transform.SetParent(m_Root.transform, false);
            var movement = player.AddComponent<PlayerMovement>();
            m_Health = player.AddComponent<PlayerHealth>();
            var enemyPrefab = new GameObject("Enemy").AddComponent<Enemy>();
            enemyPrefab.transform.SetParent(m_Root.transform, false);
            var pickupPrefab = new GameObject("Pickup").AddComponent<Pickup>();
            pickupPrefab.transform.SetParent(m_Root.transform, false);

            m_Arc = MeleeArcBehaviourTests.CreateLevelOneArc();
            m_Skill = MeleeArcBehaviourTests.CreateSkill(m_Arc);
            var skills = new SkillSystem();
            m_BasicAttack = skills.Add(m_Skill);
            m_Economy = ScriptableObject.CreateInstance<EconomyConfig>(); // XP 5, 8, 11…; heal 20%; gold 25
            m_Run = new RunSession(movement, m_Health, new EnemySystem(enemyPrefab, m_Root.transform), skills,
                new PickupSystem(pickupPrefab, m_Root.transform, PickupSettings.Default), new RunState(m_Economy), new RunEvents());

            m_Pause = new PauseController();
            m_Pool = new List<PassiveDefinition>();
            for (int i = 0; i < 4; i++)
                m_Pool.Add(PlayerStatsTests.CreatePassive((PassiveStat)i, 0.1f));
            m_Loadout = new Loadout();
            m_Stats = new PlayerStats(100f, 5f, 1.5f);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Root);
            Object.DestroyImmediate(m_Economy);
            Object.DestroyImmediate(m_Skill);
            Object.DestroyImmediate(m_Arc);
            foreach (PassiveDefinition p in m_Pool)
                Object.DestroyImmediate(p);
            foreach (Object created in m_Created)
                Object.DestroyImmediate(created);
            m_Created.Clear();
        }

        private SkillDefinition CreateFireball()
        {
            var behaviour = ScriptableObject.CreateInstance<FireballBehaviour>();
            SkillDefinition skill = MeleeArcBehaviourTests.CreateSkill(behaviour);
            m_Created.Add(behaviour);
            m_Created.Add(skill);
            return skill;
        }

        private LevelUpFlow CreateFlow(IReadOnlyList<PassiveDefinition> pool = null, IReadOnlyList<SkillDefinition> skills = null)
        {
            return new LevelUpFlow(m_Run, m_Pause, m_Loadout, m_Stats, skills ?? new List<SkillDefinition>(), pool ?? m_Pool, m_Economy, 1);
        }

        // Gives the basic attack an evolved form that needs Might (m_Pool[Damage]).
        private SkillDefinition MakeBasicAttackEvolvable()
        {
            var behaviour = MeleeArcBehaviourTests.CreateLevelOneArc();
            SkillDefinition evolved = MeleeArcBehaviourTests.CreateSkill(behaviour);
            m_Created.Add(behaviour);
            m_Created.Add(evolved);
            var serialized = new UnityEditor.SerializedObject(m_Skill);
            serialized.FindProperty("m_EvolutionPassive").objectReferenceValue = m_Pool[(int)PassiveStat.Damage];
            serialized.FindProperty("m_EvolvedForm").objectReferenceValue = evolved;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return evolved;
        }

        [Test]
        public void EvolvingReplacesTheSkillInPlace()
        {
            SkillDefinition evolved = MakeBasicAttackEvolvable();
            LevelUpFlow flow = CreateFlow(new List<PassiveDefinition>());
            int added = 0, replaced = 0;
            m_Run.Skills.Added += _ => added++;
            m_Run.Skills.Replaced += (from, to) => replaced++;

            Assert.That(flow.PrepareEvolution(m_Skill), Is.True);
            m_Run.AddXp(5);
            flow.Tick();
            flow.Choose(IndexOf(flow, LevelUpChoiceKind.Evolve));

            Assert.That(m_Run.Skills.Instances.Count, Is.EqualTo(1));
            Assert.That(m_Run.Skills.Instances[0].Definition, Is.SameAs(evolved));
            Assert.That(m_Run.Skills.Instances[0].Level, Is.EqualTo(Loadout.EvolvedLevel));
            Assert.That(m_Loadout.Skills[0], Is.SameAs(evolved));
            Assert.That(replaced, Is.EqualTo(1));
            Assert.That(added, Is.Zero);
        }

        [Test]
        public void NextPendingLevelAfterAnEvolutionOffersNoEvolution()
        {
            SkillDefinition evolved = MakeBasicAttackEvolvable();
            LevelUpFlow flow = CreateFlow(new List<PassiveDefinition>());
            flow.PrepareEvolution(m_Skill);
            m_Run.AddXp(13); // two levels
            flow.Tick();

            flow.Choose(IndexOf(flow, LevelUpChoiceKind.Evolve));

            Assert.That(flow.IsOpen, Is.True);
            Assert.That(IndexOf(flow, LevelUpChoiceKind.Evolve), Is.EqualTo(-1));
            foreach (LevelUpChoice choice in flow.Choices)
                Assert.That(choice.Definition, Is.Not.SameAs(evolved));
        }

        [Test]
        public void GrantRefusesAnEvolvedSkillAndItsBase()
        {
            SkillDefinition evolved = MakeBasicAttackEvolvable();
            LevelUpFlow flow = CreateFlow(new List<PassiveDefinition>());
            flow.PrepareEvolution(m_Skill);
            m_Run.AddXp(5);
            flow.Tick();
            flow.Choose(IndexOf(flow, LevelUpChoiceKind.Evolve));

            Assert.That(flow.GrantSkill(evolved), Is.False);
            Assert.That(flow.GrantSkill(m_Skill), Is.False);
            Assert.That(flow.PrepareEvolution(m_Skill), Is.False);
            Assert.That(m_Run.Skills.Instances.Count, Is.EqualTo(1));
        }

        [Test]
        public void PrepareEvolutionMakesItEligible()
        {
            MakeBasicAttackEvolvable();
            LevelUpFlow flow = CreateFlow(new List<PassiveDefinition>());

            Assert.That(flow.PrepareEvolution(m_Skill), Is.True);
            Assert.That(m_Loadout.SkillLevel(m_Skill), Is.EqualTo(Loadout.MaxLevel));
            Assert.That(m_Loadout.PassiveLevel(m_Pool[(int)PassiveStat.Damage]), Is.EqualTo(1));
            Assert.That(m_Stats.DamageMultiplier, Is.GreaterThan(1f));
            Assert.That(flow.EvolvableSkills, Does.Contain(m_Skill));

            m_Run.AddXp(5);
            flow.Tick();
            Assert.That(IndexOf(flow, LevelUpChoiceKind.Evolve), Is.Not.EqualTo(-1));
        }

        [Test]
        public void PrepareEvolutionRefusesWhenItsPassiveCannotBeAdded()
        {
            MakeBasicAttackEvolvable();
            PassiveDefinition extra = PlayerStatsTests.CreatePassive(PassiveStat.MoveSpeed, 0.1f);
            m_Created.Add(extra);
            LevelUpFlow flow = CreateFlow(new List<PassiveDefinition>());
            foreach (PassiveDefinition passive in new[] { m_Pool[0], m_Pool[1], m_Pool[3], extra })
                LevelUpService.Apply(m_Loadout, new LevelUpChoice(LevelUpChoiceKind.NewPassive, passive, 0, 1));

            Assert.That(flow.PrepareEvolution(m_Skill), Is.False);
            Assert.That(m_Loadout.SkillLevel(m_Skill), Is.EqualTo(1));
        }

        [Test]
        public void ChoosingANewSkillAddsItToTheRun()
        {
            SkillDefinition fireball = CreateFireball();
            LevelUpFlow flow = CreateFlow(new List<PassiveDefinition>(), new List<SkillDefinition> { fireball });
            m_Run.AddXp(5);
            flow.Tick();

            flow.Choose(IndexOf(flow, LevelUpChoiceKind.NewSkill));

            Assert.That(m_Run.Skills.Instances.Count, Is.EqualTo(2));
            Assert.That(m_Run.Skills.Instances[1].Definition, Is.SameAs(fireball));
            Assert.That(m_Loadout.SkillLevel(fireball), Is.EqualTo(1));
        }

        [Test]
        public void GrantAddsThenLevelsASkill()
        {
            SkillDefinition fireball = CreateFireball();
            LevelUpFlow flow = CreateFlow(skills: new List<SkillDefinition> { fireball });

            Assert.That(flow.GrantSkill(fireball), Is.True);
            Assert.That(m_Run.Skills.Instances.Count, Is.EqualTo(2));
            Assert.That(flow.GrantSkill(fireball), Is.True);
            Assert.That(m_Loadout.SkillLevel(fireball), Is.EqualTo(2));
            Assert.That(m_Run.Skills.Instances[1].Level, Is.EqualTo(2));
            Assert.That(m_Run.Skills.Instances.Count, Is.EqualTo(2));
        }

        [Test]
        public void GrantRefusesANewSkillWhenSlotsAreFull()
        {
            var skills = new List<SkillDefinition> { CreateFireball(), CreateFireball(), CreateFireball(), CreateFireball() };
            LevelUpFlow flow = CreateFlow(skills: skills);
            for (int i = 0; i < 3; i++)
                Assert.That(flow.GrantSkill(skills[i]), Is.True);

            Assert.That(flow.GrantSkill(skills[3]), Is.False);
            Assert.That(m_Run.Skills.Instances.Count, Is.EqualTo(4));
            Assert.That(m_Loadout.SkillLevel(skills[3]), Is.Zero);
        }

        [Test]
        public void GrantIsRefusedWhileTheScreenIsOpen()
        {
            SkillDefinition fireball = CreateFireball();
            LevelUpFlow flow = CreateFlow(new List<PassiveDefinition>(), new List<SkillDefinition> { fireball });
            m_Run.AddXp(5);
            flow.Tick();
            int newSkill = IndexOf(flow, LevelUpChoiceKind.NewSkill);

            Assert.That(flow.GrantSkill(fireball), Is.False);
            flow.Choose(newSkill);

            Assert.That(m_Run.Skills.Instances.Count, Is.EqualTo(2));
            Assert.That(m_Loadout.SkillLevel(fireball), Is.EqualTo(1));
        }

        [Test]
        public void GrantRefusesAMaxedSkill()
        {
            LevelUpFlow flow = CreateFlow();
            while (m_Loadout.SkillLevel(m_Skill) < Loadout.MaxLevel)
                Assert.That(flow.GrantSkill(m_Skill), Is.True);

            Assert.That(flow.GrantSkill(m_Skill), Is.False);
            Assert.That(m_BasicAttack.Level, Is.EqualTo(5));
        }

        private int IndexOf(LevelUpFlow flow, LevelUpChoiceKind kind)
        {
            for (int i = 0; i < flow.Choices.Count; i++)
                if (flow.Choices[i].Kind == kind)
                    return i;
            return -1;
        }

        [Test]
        public void PendingLevelOpensAndPauses()
        {
            LevelUpFlow flow = CreateFlow();
            m_Run.AddXp(5);

            flow.Tick();

            Assert.That(flow.IsOpen, Is.True);
            Assert.That(m_Pause.Has(PauseReason.LevelUp), Is.True);
            Assert.That(flow.Choices.Count, Is.EqualTo(3));
        }

        [Test]
        public void ChoosingAppliesAndCloses()
        {
            LevelUpFlow flow = CreateFlow();
            m_Run.AddXp(5);
            flow.Tick();
            int index = IndexOf(flow, LevelUpChoiceKind.NewPassive);
            PassiveDefinition chosen = flow.Choices[index].Passive;

            flow.Choose(index);

            Assert.That(m_Loadout.PassiveLevel(chosen), Is.EqualTo(1));
            Assert.That(m_Run.Progress.PendingLevelUps, Is.EqualTo(0));
            Assert.That(flow.IsOpen, Is.False);
            Assert.That(m_Pause.Has(PauseReason.LevelUp), Is.False);
        }

        [Test]
        public void PassiveChoiceUpdatesTheStats()
        {
            var vitalityOnly = new List<PassiveDefinition> { m_Pool[(int)PassiveStat.MaxHealth] };
            m_BasicAttack.Level = 5;
            LevelUpFlow flow = CreateFlow(vitalityOnly);
            m_Run.AddXp(5);
            flow.Tick();

            flow.Choose(IndexOf(flow, LevelUpChoiceKind.NewPassive));

            Assert.That(m_Stats.MaxHealth, Is.EqualTo(110f).Within(1e-4f));
        }

        [Test]
        public void SeveralPendingLevelsAreOfferedInSequence()
        {
            LevelUpFlow flow = CreateFlow();
            m_Run.AddXp(13); // two levels
            flow.Tick();

            flow.Choose(0);
            Assert.That(flow.IsOpen, Is.True);
            Assert.That(m_Run.Progress.PendingLevelUps, Is.EqualTo(1));
            Assert.That(m_Pause.IsPaused, Is.True);

            flow.Choose(0);
            Assert.That(flow.IsOpen, Is.False);
            Assert.That(m_Pause.IsPaused, Is.False);
        }

        [Test]
        public void NoScreenAfterTheRunEnds()
        {
            LevelUpFlow flow = CreateFlow();
            m_Run.AddXp(5);
            m_Run.Controller.EndRun(RunOutcome.Defeat);

            flow.Tick();

            Assert.That(flow.IsOpen, Is.False);
            Assert.That(m_Pause.Has(PauseReason.LevelUp), Is.False);
        }

        [Test]
        public void AnOpenScreenClosesWhenTheRunEnds()
        {
            LevelUpFlow flow = CreateFlow();
            m_Run.AddXp(5);
            flow.Tick();
            m_Run.Controller.EndRun(RunOutcome.Defeat);

            flow.Tick();

            Assert.That(flow.IsOpen, Is.False);
            Assert.That(m_Pause.Has(PauseReason.LevelUp), Is.False);
        }

        [Test]
        public void HealRestoresTwentyPercentCapped()
        {
            m_BasicAttack.Level = 5;
            LevelUpFlow flow = CreateFlow(new List<PassiveDefinition>()); // nothing left: Heal and Gold
            m_Health.TakeDamage(50f);
            m_Run.AddXp(13); // two levels
            flow.Tick();

            flow.Choose(IndexOf(flow, LevelUpChoiceKind.Heal));
            Assert.That(m_Health.Current, Is.EqualTo(70f).Within(1e-3f));

            m_Health.Heal(100f);
            m_Health.TakeDamage(10f);
            flow.Choose(IndexOf(flow, LevelUpChoiceKind.Heal));
            Assert.That(m_Health.Current, Is.EqualTo(100f).Within(1e-3f));
        }

        [Test]
        public void GoldAddsTwentyFive()
        {
            m_BasicAttack.Level = 5;
            LevelUpFlow flow = CreateFlow(new List<PassiveDefinition>());
            int changed = 0;
            m_Run.Progress.RunGoldChanged += () => changed++;
            m_Run.AddXp(5);
            flow.Tick();

            flow.Choose(IndexOf(flow, LevelUpChoiceKind.Gold));

            Assert.That(m_Run.Progress.RunGold, Is.EqualTo(25));
            Assert.That(changed, Is.EqualTo(1));
        }

        [Test]
        public void SkillUpgradeRaisesTheSkillLevel()
        {
            LevelUpFlow flow = CreateFlow(new List<PassiveDefinition>()); // only the basic attack upgrade remains
            m_Run.AddXp(5);
            flow.Tick();

            flow.Choose(IndexOf(flow, LevelUpChoiceKind.UpgradeSkill));

            Assert.That(m_BasicAttack.Level, Is.EqualTo(2));
            Assert.That(m_Loadout.SkillLevel(m_Skill), Is.EqualTo(2));
        }

        // Only developer damage can do this.
        [Test]
        public void APlayerKilledWhileTheCardsAreOpenChoosesNoMore()
        {
            LevelUpFlow flow = CreateFlow();
            m_Run.AddXp(5);
            flow.Tick();
            Assert.That(flow.IsOpen, Is.True);

            m_Health.TakeDamage(1e6f);
            flow.Tick();

            Assert.That(flow.IsOpen, Is.False);
            Assert.That(m_Pause.Has(PauseReason.LevelUp), Is.False);
        }

        [Test]
        public void RerollOnceThenUnavailable()
        {
            LevelUpFlow flow = CreateFlow(); // 5 candidates
            m_Run.AddXp(5);
            flow.Tick();

            Assert.That(flow.CanReroll, Is.True);
            flow.Reroll();
            Assert.That(flow.CanReroll, Is.False);
            Assert.That(flow.Choices.Count, Is.EqualTo(3));
        }
    }
}
