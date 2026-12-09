using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Enemy contact damage through the EnemySystem tick (TECHNICAL_DESIGN.md, Sections 7.3 and 9.1): range, per-enemy
    /// cooldowns in run time, pool reuse, and no damage from an enemy removed during its own tick.
    /// </summary>
    public sealed class EnemyContactTests
    {
        private const float k_Frame = 1f / 60f;

        private GameObject m_Root;
        private EnemySystem m_System;
        private PlayerHealth m_Player;
        private TestStillBehaviour m_Behaviour;
        private EnemyDefinition m_Definition;

        [SetUp]
        public void SetUp()
        {
            m_Root = new GameObject("Test Root");
            var prefab = new GameObject("Enemy Prefab").AddComponent<Enemy>();
            prefab.transform.SetParent(m_Root.transform, false);
            m_System = new EnemySystem(prefab, m_Root.transform);

            m_Player = new GameObject("Player").AddComponent<PlayerHealth>(); // default maximum 100, defence 0
            m_Player.transform.SetParent(m_Root.transform, false);

            m_Behaviour = ScriptableObject.CreateInstance<TestStillBehaviour>();
            m_Definition = CreateDefinition(damage: 1f);
        }

        [TearDown]
        public void TearDown()
        {
            TestStillBehaviour.OnTick = null;
            Object.DestroyImmediate(m_Root);
            Object.DestroyImmediate(m_Definition);
            Object.DestroyImmediate(m_Behaviour);
        }

        private EnemyDefinition CreateDefinition(float damage)
        {
            var definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            var serialized = new SerializedObject(definition);
            serialized.FindProperty("m_MoveSpeed").floatValue = 0f;
            serialized.FindProperty("m_Behaviour").objectReferenceValue = m_Behaviour;
            serialized.FindProperty("m_ContactDamage").floatValue = damage;
            serialized.FindProperty("m_ContactRange").floatValue = 1.1f;
            serialized.FindProperty("m_ContactCooldown").floatValue = 1f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return definition;
        }

        private void Tick(float runTime)
        {
            m_System.Tick(new EnemyTickContext(Vector2.zero, m_System.ActiveEnemies, m_Player, runTime), k_Frame);
        }

        [Test]
        public void HitsWithinRange()
        {
            m_System.Spawn(m_Definition, new Vector2(1.05f, 0f));
            Tick(0f);

            Assert.That(m_Player.Current, Is.EqualTo(99f).Within(1e-4f));
        }

        [Test]
        public void DoesNotHitOutsideRange()
        {
            m_System.Spawn(m_Definition, new Vector2(1.2f, 0f));
            Tick(0f);

            Assert.That(m_Player.Current, Is.EqualTo(100f));
        }

        [Test]
        public void CooldownSpacesAnEnemysHits()
        {
            m_System.Spawn(m_Definition, new Vector2(1.05f, 0f));
            Tick(0f);
            Tick(0.5f);
            Assert.That(m_Player.Current, Is.EqualTo(99f).Within(1e-4f));

            Tick(1f);
            Assert.That(m_Player.Current, Is.EqualTo(98f).Within(1e-4f));
        }

        [Test]
        public void EnemiesHaveIndependentCooldowns()
        {
            m_System.Spawn(m_Definition, new Vector2(1.05f, 0f));
            m_System.Spawn(m_Definition, new Vector2(-1.05f, 0f));
            Tick(0f);
            Tick(0.5f);

            Assert.That(m_Player.Current, Is.EqualTo(98f).Within(1e-4f));
        }

        [Test]
        public void ZeroContactDamageNeverHits()
        {
            EnemyDefinition harmless = CreateDefinition(damage: 0f);
            try
            {
                m_System.Spawn(harmless, new Vector2(1.05f, 0f));
                Tick(0f);

                Assert.That(m_Player.Current, Is.EqualTo(100f));
            }
            finally
            {
                Object.DestroyImmediate(harmless);
            }
        }

        [Test]
        public void ReusedEnemyHasNoLeftoverCooldown()
        {
            Enemy first = m_System.Spawn(m_Definition, new Vector2(1.05f, 0f));
            Tick(0f);
            m_System.Despawn(first);

            Enemy reused = m_System.Spawn(m_Definition, new Vector2(1.05f, 0f));
            Assert.That(reused, Is.SameAs(first), "The test needs the pooled instance to be reused.");
            Tick(0.5f);

            Assert.That(m_Player.Current, Is.EqualTo(98f).Within(1e-4f));
        }

        [Test]
        public void EnemyDespawnedDuringItsTickDealsNoContactDamage()
        {
            TestStillBehaviour.OnTick = enemy => m_System.Despawn(enemy);
            m_System.Spawn(m_Definition, new Vector2(1.05f, 0f));
            Tick(0f);

            Assert.That(m_Player.Current, Is.EqualTo(100f));
            Assert.That(m_System.ActiveCount, Is.EqualTo(0));
        }
    }
}
