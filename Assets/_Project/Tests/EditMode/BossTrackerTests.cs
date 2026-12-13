using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>The list of living bosses (TECHNICAL_DESIGN.md, Section 7.5; phase 4c-1 design, Section 7.3).</summary>
    public sealed class BossTrackerTests
    {
        private GameObject m_Root;
        private EnemySystem m_Enemies;
        private TestStillBehaviour m_Behaviour;
        private EnemyDefinition m_Boss;
        private BossTracker m_Tracker;

        [SetUp]
        public void SetUp()
        {
            m_Root = new GameObject("Test Root");
            var prefab = new GameObject("Enemy Prefab").AddComponent<Enemy>();
            prefab.transform.SetParent(m_Root.transform, false);
            m_Enemies = new EnemySystem(prefab, m_Root.transform);
            m_Behaviour = ScriptableObject.CreateInstance<TestStillBehaviour>();
            m_Boss = ScriptableObject.CreateInstance<EnemyDefinition>();
            var serialized = new SerializedObject(m_Boss);
            serialized.FindProperty("m_Behaviour").objectReferenceValue = m_Behaviour;
            serialized.FindProperty("m_Role").enumValueIndex = (int)EnemyRole.MiniBoss;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            m_Tracker = new BossTracker();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Root);
            Object.DestroyImmediate(m_Boss);
            Object.DestroyImmediate(m_Behaviour);
        }

        private Enemy SpawnTracked()
        {
            Enemy boss = m_Enemies.Spawn(m_Boss, Vector2.zero);
            m_Tracker.Track(boss);
            return boss;
        }

        [Test]
        public void TwoBossesAreTrackedIndependently()
        {
            Enemy first = SpawnTracked();
            Enemy second = SpawnTracked();

            Assert.That(m_Tracker.OnKilled(first), Is.True);
            Assert.That(m_Tracker.Living, Is.EqualTo(new[] { second }));
            Assert.That(m_Tracker.Spawned(EnemyRole.MiniBoss), Is.EqualTo(2));
            Assert.That(m_Tracker.Defeated(EnemyRole.MiniBoss), Is.EqualTo(1));
            Assert.That(m_Tracker.Defeated(EnemyRole.StageBoss), Is.Zero);
        }

        [Test]
        public void PruneDropsDespawnedBosses()
        {
            Enemy boss = SpawnTracked();
            Enemy other = SpawnTracked();
            m_Enemies.Despawn(boss);

            m_Tracker.Prune();
            Assert.That(m_Tracker.Living, Is.EqualTo(new[] { other }));
            Assert.That(m_Tracker.Defeated(EnemyRole.MiniBoss), Is.Zero);
        }

        [Test]
        public void PruneDropsAReusedInstance()
        {
            Enemy boss = SpawnTracked();
            m_Enemies.Despawn(boss);
            Assert.That(m_Enemies.Spawn(m_Boss, Vector2.zero), Is.SameAs(boss));

            m_Tracker.Prune();
            Assert.That(m_Tracker.Living, Is.Empty);
        }
    }
}
