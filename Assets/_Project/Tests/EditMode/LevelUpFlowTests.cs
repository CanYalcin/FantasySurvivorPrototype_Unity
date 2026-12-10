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
        }

        private LevelUpFlow CreateFlow(IReadOnlyList<PassiveDefinition> pool = null)
        {
            return new LevelUpFlow(m_Run, m_Pause, m_Loadout, m_Stats, pool ?? m_Pool, m_Economy, 1);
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
