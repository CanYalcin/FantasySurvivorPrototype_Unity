using System.Collections.Generic;
using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>Tremor and the SkillSystem's Added event (TECHNICAL_DESIGN.md, Section 7.6; phase 3b-2 design, Sections 7.2 and 7.4).</summary>
    public sealed class TremorBehaviourTests
    {
        private GameObject m_Root;
        private Vector2 m_Player;
        private EnemySystem m_Enemies;
        private TestStillBehaviour m_EnemyBehaviour;
        private EnemyDefinition m_EnemyDefinition;
        private TremorBehaviour m_Tremor;
        private SkillDefinition m_Skill;
        private SkillSystem m_Skills;
        private SkillInstance m_Instance;
        private readonly List<(float reach, float angle, float seconds)> m_Pulses = new List<(float, float, float)>();

        [SetUp]
        public void SetUp()
        {
            m_Pulses.Clear();
            m_Player = Vector2.zero;
            m_Root = new GameObject("Test Root");
            var enemyPrefab = new GameObject("Enemy Prefab").AddComponent<Enemy>();
            enemyPrefab.transform.SetParent(m_Root.transform, false);
            m_Enemies = new EnemySystem(enemyPrefab, m_Root.transform);

            m_EnemyBehaviour = ScriptableObject.CreateInstance<TestStillBehaviour>();
            m_EnemyDefinition = ScriptableObject.CreateInstance<EnemyDefinition>();
            var serialized = new SerializedObject(m_EnemyDefinition);
            serialized.FindProperty("m_MaxHealth").floatValue = 100f;
            serialized.FindProperty("m_Behaviour").objectReferenceValue = m_EnemyBehaviour;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            m_Tremor = ScriptableObject.CreateInstance<TremorBehaviour>();
            m_Skill = MeleeArcBehaviourTests.CreateSkill(m_Tremor);
            m_Skills = new SkillSystem();
            m_Instance = m_Skills.Add(m_Skill);
            m_Instance.Activated += (direction, reach, angle, seconds) => m_Pulses.Add((reach, angle, seconds));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Root);
            Object.DestroyImmediate(m_EnemyDefinition);
            Object.DestroyImmediate(m_EnemyBehaviour);
            Object.DestroyImmediate(m_Skill);
            Object.DestroyImmediate(m_Tremor);
        }

        private Enemy Spawn(float x) => m_Enemies.Spawn(m_EnemyDefinition, new Vector2(x, 0f));

        // One pulse, until its ring has run out.
        private void Pulse()
        {
            Tick(0f);
            Tick(0.4f);
        }

        private void Tick(float runTime, float might = 1f, float cooldown = 1f, float area = 1f)
        {
            m_Skills.Tick(new SkillTickContext(m_Player, Vector2.right, m_Enemies, runTime, might,
                cooldownMultiplier: cooldown, areaMultiplier: area), 0.1f);
        }

        [Test]
        public void TremorDamagesAndStunsEnemiesInRadius()
        {
            Enemy inside = Spawn(2f);
            Enemy outside = Spawn(3f);

            Pulse();
            Assert.That(inside.CurrentHealth, Is.EqualTo(92f));
            Assert.That(inside.IsStunned, Is.True);
            Assert.That(outside.CurrentHealth, Is.EqualTo(100f));
            Assert.That(outside.IsStunned, Is.False);
        }

        // The ring runs from a quarter of its reach (2.1) to all of it in 0.4 s; an enemy is hit when it arrives (user's test of 7a).
        [Test]
        public void EnemiesAreHitWhenTheRingTouchesThem()
        {
            Enemy near = Spawn(0.9f);
            Enemy far = Spawn(2f);

            Tick(0f);
            Assert.That(near.CurrentHealth, Is.EqualTo(92f));
            Tick(0.2f); // the ring is at 1.31
            Assert.That(far.CurrentHealth, Is.EqualTo(100f));
            Assert.That(far.IsStunned, Is.False);
            Tick(0.3f); // at 1.71
            Assert.That(far.CurrentHealth, Is.EqualTo(92f));
            Assert.That(far.IsStunned, Is.True);

            Tick(0.4f);
            Tick(1f);
            Assert.That(near.CurrentHealth, Is.EqualTo(92f)); // once per pulse
            Assert.That(far.CurrentHealth, Is.EqualTo(92f));
        }

        [Test]
        public void TheRunningRingFollowsThePlayer()
        {
            Enemy ahead = Spawn(3f);
            Enemy behind = Spawn(-2f);

            Tick(0f);
            m_Player = new Vector2(1f, 0f);
            Tick(0.4f);
            Assert.That(ahead.CurrentHealth, Is.EqualTo(92f));
            Assert.That(behind.CurrentHealth, Is.EqualTo(100f));
        }

        [Test]
        public void HitsAnEnemyWhoseEdgeIsInside()
        {
            var serialized = new SerializedObject(m_EnemyDefinition);
            serialized.FindProperty("m_CollisionRadius").floatValue = 0.65f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Enemy touching = Spawn(2.6f);
            Enemy outside = Spawn(2.8f);

            Pulse();
            Assert.That(touching.CurrentHealth, Is.EqualTo(92f));
            Assert.That(outside.CurrentHealth, Is.EqualTo(100f));
        }

        [Test]
        public void TremorFiresWithoutEnemies()
        {
            Tick(0f);

            Assert.That(m_Pulses.Count, Is.EqualTo(1));
            Assert.That(m_Pulses[0].reach, Is.EqualTo(2.1f));
            Assert.That(m_Pulses[0].angle, Is.EqualTo(360f));
            Assert.That(m_Pulses[0].seconds, Is.EqualTo(0.4f).Within(1e-5f));
        }

        [Test]
        public void TremorIgnoresDeadEnemies()
        {
            Enemy dead = Spawn(1f);
            m_Enemies.ApplyDamage(dead, 100f, 0f);

            Pulse();
            Assert.That(dead.IsStunned, Is.False);
        }

        [Test]
        public void TremorFollowsHasteAndExpanse()
        {
            Enemy far = Spawn(3.3f); // radius 2.1 × 1.4 = 2.94, plus the enemy's 0.4

            Tick(0f, cooldown: 0.5f, area: 1.4f);
            Tick(0.4f, cooldown: 0.5f, area: 1.4f);
            Assert.That(far.IsStunned, Is.True);
            Assert.That(m_Pulses[0].reach, Is.EqualTo(2.94f).Within(1e-5f));

            Tick(1.49f, cooldown: 0.5f, area: 1.4f);
            Assert.That(m_Pulses.Count, Is.EqualTo(1));
            Tick(1.5f, cooldown: 0.5f, area: 1.4f);
            Assert.That(m_Pulses.Count, Is.EqualTo(2)); // cooldown 3 × 0.5
        }

        [Test]
        public void TremorScalesDamageWithMight()
        {
            Enemy enemy = Spawn(1f);

            Tick(0f, might: 1.5f);
            Tick(0.4f);
            Assert.That(enemy.CurrentHealth, Is.EqualTo(88f).Within(1e-4f));
        }

        [Test]
        public void TremorDescribesLevels()
        {
            var lines = new List<StatLine>();
            m_Tremor.DescribeLevel(1, lines);
            Assert.That(lines, Is.EqualTo(new[]
            {
                new StatLine("stat.damage", "8"), new StatLine("stat.cooldown", "3.0 s"), new StatLine("stat.radius", "2.1"),
                new StatLine("stat.stun", "0.5 s"),
            }));

            m_Tremor.DescribeLevel(4, lines);
            Assert.That(lines[1], Is.EqualTo(new StatLine("stat.cooldown", "2.6 s")));
            Assert.That(lines[3], Is.EqualTo(new StatLine("stat.stun", "0.8 s")));
        }

        [Test]
        public void AddedIsRaisedOnlyWhenASkillJoins()
        {
            var skills = new SkillSystem();
            int added = 0;
            skills.Added += _ => added++;

            SkillInstance instance = skills.Add(m_Skill);
            instance.Level = 3;

            Assert.That(added, Is.EqualTo(1));
        }
    }
}
