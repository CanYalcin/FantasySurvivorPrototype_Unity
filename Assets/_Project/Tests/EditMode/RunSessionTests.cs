using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>The run tick's order, skills, death resolution and defeat handling (TECHNICAL_DESIGN.md, Section 6).</summary>
    public sealed class RunSessionTests
    {
        private GameObject m_Root;
        private PlayerHealth m_Health;
        private RunSession m_Session;
        private EnemySystem m_Enemies;
        private MeleeArcBehaviour m_Arc;
        private SkillDefinition m_Skill;
        private TestStillBehaviour m_EnemyBehaviour;
        private EnemyDefinition m_EnemyDefinition;

        [SetUp]
        public void SetUp()
        {
            m_Root = new GameObject("Test Root");
            var player = new GameObject("Player");
            player.transform.SetParent(m_Root.transform, false);
            var movement = player.AddComponent<PlayerMovement>(); // no input action in EditMode: Tick does not move
            m_Health = player.AddComponent<PlayerHealth>();
            var prefab = new GameObject("Enemy Prefab").AddComponent<Enemy>();
            prefab.transform.SetParent(m_Root.transform, false);
            m_Enemies = new EnemySystem(prefab, m_Root.transform);

            m_Arc = MeleeArcBehaviourTests.CreateLevelOneArc();
            m_Skill = MeleeArcBehaviourTests.CreateSkill(m_Arc);
            var skills = new SkillSystem();
            skills.Add(m_Skill);
            m_Session = new RunSession(movement, m_Health, m_Enemies, skills);

            m_EnemyBehaviour = ScriptableObject.CreateInstance<TestStillBehaviour>();
            m_EnemyDefinition = ScriptableObject.CreateInstance<EnemyDefinition>();
            var enemy = new SerializedObject(m_EnemyDefinition);
            enemy.FindProperty("m_MaxHealth").floatValue = 10f;
            enemy.FindProperty("m_Behaviour").objectReferenceValue = m_EnemyBehaviour;
            enemy.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Root);
            Object.DestroyImmediate(m_Skill);
            Object.DestroyImmediate(m_Arc);
            Object.DestroyImmediate(m_EnemyDefinition);
            Object.DestroyImmediate(m_EnemyBehaviour);
        }

        [Test]
        public void SwingKillsAndRemovesEnemiesInTheSameTick()
        {
            m_Enemies.Spawn(m_EnemyDefinition, new Vector2(1f, 0f));
            m_Enemies.Spawn(m_EnemyDefinition, new Vector2(1f, 0.3f));
            Enemy behind = m_Enemies.Spawn(m_EnemyDefinition, new Vector2(-1f, 0f));

            m_Session.Tick(0.016f); // the player has not moved: facing is the default, right

            Assert.That(m_Enemies.ActiveCount, Is.EqualTo(1));
            Assert.That(m_Enemies.ActiveEnemies[0], Is.SameAs(behind));
        }

        [Test]
        public void TickAdvancesRunTimeWhilePlaying()
        {
            m_Session.Tick(0.25f);

            Assert.That(m_Session.RunTime, Is.EqualTo(0.25f).Within(1e-6f));
            Assert.That(m_Session.Controller.Phase, Is.EqualTo(RunPhase.Playing));
        }

        [Test]
        public void DeathOutsideTheTickEndsTheRunBeforeAnythingSimulates()
        {
            m_Health.TakeDamage(1000f); // for example, from a developer tool

            m_Session.Tick(0.25f);

            Assert.That(m_Session.Controller.Phase, Is.EqualTo(RunPhase.Ended));
            Assert.That(m_Session.Controller.Outcome, Is.EqualTo(RunOutcome.Defeat));
            Assert.That(m_Session.RunTime, Is.EqualTo(0f));
        }

        [Test]
        public void NothingSimulatesAfterTheRunEnds()
        {
            m_Session.Controller.EndRun(RunOutcome.Defeat);

            m_Session.Tick(0.25f);

            Assert.That(m_Session.RunTime, Is.EqualTo(0f));
        }
    }
}
