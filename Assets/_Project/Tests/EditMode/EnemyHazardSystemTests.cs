using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Game.Tests
{
    /// <summary>Ground hazards: telegraphed strikes and falling meteors (TECHNICAL_DESIGN.md, Section 9.4; phase 4c-1 design, Section 7.5).</summary>
    public sealed class EnemyHazardSystemTests
    {
        private const float k_PlayerRadius = 0.5f;

        private GameObject m_Root;
        private PlayerHealth m_Player;
        private EnemyHazardSystem m_Hazards;
        private EnemySystem m_Enemies;
        private TestStillBehaviour m_Behaviour;
        private EnemyDefinition m_Definition;

        [SetUp]
        public void SetUp()
        {
            m_Root = new GameObject("Test Root");
            m_Player = new GameObject("Player").AddComponent<PlayerHealth>(); // 100 health, no defence
            m_Player.transform.SetParent(m_Root.transform, false);
            var prefab = new GameObject("Hazard Prefab").AddComponent<EnemyHazard>();
            prefab.transform.SetParent(m_Root.transform, false);
            m_Hazards = new EnemyHazardSystem(prefab, m_Root.transform);

            var enemyPrefab = new GameObject("Enemy Prefab").AddComponent<Enemy>();
            enemyPrefab.transform.SetParent(m_Root.transform, false);
            m_Enemies = new EnemySystem(enemyPrefab, m_Root.transform);
            m_Behaviour = ScriptableObject.CreateInstance<TestStillBehaviour>();
            m_Definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            var serialized = new SerializedObject(m_Definition);
            serialized.FindProperty("m_Behaviour").objectReferenceValue = m_Behaviour;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Root);
            Object.DestroyImmediate(m_Definition);
            Object.DestroyImmediate(m_Behaviour);
        }

        private void Tick(Vector2 player, float seconds, float deltaTime = 0.05f)
        {
            for (int i = Mathf.RoundToInt(seconds / deltaTime); i > 0; i--)
                m_Hazards.Tick(player, k_PlayerRadius, m_Player, deltaTime);
        }

        [Test]
        public void StrikeHitsAPlayerInsideOnceAtTheEnd()
        {
            m_Hazards.Strike(Vector2.zero, 3f, 1f, 15f);
            var inside = new Vector2(2f, 0f);

            Tick(inside, 0.95f);
            Assert.That(m_Player.Current, Is.EqualTo(100f));
            Tick(inside, 0.1f);
            Assert.That(m_Player.Current, Is.EqualTo(85f).Within(1e-4f));
            Tick(inside, 1f);
            Assert.That(m_Player.Current, Is.EqualTo(85f).Within(1e-4f));
            Assert.That(m_Hazards.ActiveCount, Is.Zero);
            Assert.That(m_Hazards.PooledCount, Is.EqualTo(1));
        }

        [Test]
        public void StrikeMissesAPlayerWhoLeft()
        {
            m_Hazards.Strike(Vector2.zero, 3f, 1f, 15f);

            Tick(new Vector2(2f, 0f), 0.9f);
            Tick(new Vector2(4f, 0f), 0.2f); // beyond 3 + 0.5
            Tick(new Vector2(2f, 0f), 1f); // back inside during the flash
            Assert.That(m_Player.Current, Is.EqualTo(100f));
        }

        [Test]
        public void MeteorLandsLikeAStrike()
        {
            m_Hazards.Meteor(Vector2.zero, 1.1f, 1f, 10f);
            EnemyHazard meteor = m_Hazards.Meteor(new Vector2(5f, 0f), 1.1f, 1f, 10f);
            Assert.That(meteor.Kind, Is.EqualTo(EnemyHazardKind.Meteor));
            var underTheFirst = new Vector2(1.5f, 0f); // within 1.1 + 0.5

            Tick(underTheFirst, 0.95f);
            Assert.That(m_Player.Current, Is.EqualTo(100f));
            Tick(underTheFirst, 1f);
            Assert.That(m_Player.Current, Is.EqualTo(90f).Within(1e-4f));
            Assert.That(m_Hazards.ActiveCount, Is.Zero);
        }

        // 4 damage every half second for 5 s, after a 1 s warning.
        private EnemyHazard LavaPool(Enemy owner = null) => m_Hazards.Pool(Vector2.zero, 3f, 1f, 5f, 0.5f, 4f, owner);

        [Test]
        public void PoolBurnsOnlyAfterItsWarning()
        {
            Assert.That(LavaPool().Kind, Is.EqualTo(EnemyHazardKind.Pool));

            Tick(Vector2.zero, 0.95f);
            Assert.That(m_Player.Current, Is.EqualTo(100f));
            Tick(Vector2.zero, 0.1f);
            Assert.That(m_Player.Current, Is.EqualTo(96f).Within(1e-4f));
        }

        [Test]
        public void PoolBurnsEveryIntervalWhileInside()
        {
            LavaPool();

            Tick(Vector2.zero, 1f + 1.6f); // burns at 1.0, 1.5, 2.0 and 2.5 s
            Assert.That(m_Player.Current, Is.EqualTo(84f).Within(1e-4f));
        }

        [Test]
        public void LeavingThePoolStopsTheBurn()
        {
            LavaPool();
            Tick(Vector2.zero, 1.1f);
            var outside = new Vector2(3.3f, 0f); // the centre counts, not the edge

            Tick(outside, 2f);
            Assert.That(m_Player.Current, Is.EqualTo(96f).Within(1e-4f));
        }

        [Test]
        public void PoolEndsAfterItsDuration()
        {
            LavaPool();

            Tick(new Vector2(50f, 0f), 5.9f);
            Assert.That(m_Hazards.CountActive(EnemyHazardKind.Pool), Is.EqualTo(1));
            Tick(new Vector2(50f, 0f), 0.2f);
            Assert.That(m_Hazards.ActiveCount, Is.Zero);
        }

        [Test]
        public void PoolVanishesWithItsOwner()
        {
            Enemy owner = m_Enemies.Spawn(m_Definition, Vector2.zero);
            LavaPool(owner);
            Tick(new Vector2(50f, 0f), 2f);
            m_Enemies.Despawn(owner);

            Tick(Vector2.zero, 1f);
            Assert.That(m_Player.Current, Is.EqualTo(100f));
            Assert.That(m_Hazards.ActiveCount, Is.Zero);
        }

        [Test]
        public void LaneNeverHits()
        {
            m_Hazards.Lane(Vector2.zero, Vector2.right, 10f, 2f, 4f, 0.9f);

            Tick(new Vector2(1f, 0f), 0.85f);
            Assert.That(m_Hazards.CountActive(EnemyHazardKind.Lane), Is.EqualTo(1));
            Tick(new Vector2(1f, 0f), 0.3f);
            Assert.That(m_Hazards.ActiveCount, Is.Zero);
            Assert.That(m_Player.Current, Is.EqualTo(100f));
        }

        [Test]
        public void OwnerDeathCancelsTheHazard()
        {
            Enemy owner = m_Enemies.Spawn(m_Definition, Vector2.zero);
            m_Hazards.Strike(Vector2.zero, 3f, 1f, 15f, owner);
            m_Hazards.Meteor(Vector2.zero, 1.1f, 1f, 10f, owner);

            Tick(Vector2.zero, 0.5f);
            m_Enemies.ApplyDamage(owner, 1000f, 0f);
            Tick(Vector2.zero, 2f);
            Assert.That(m_Player.Current, Is.EqualTo(100f));
            Assert.That(m_Hazards.ActiveCount, Is.Zero);
        }

        [Test]
        public void ReusedOwnerSlotStillCancels()
        {
            Enemy owner = m_Enemies.Spawn(m_Definition, Vector2.zero);
            m_Hazards.Strike(Vector2.zero, 3f, 1f, 15f, owner);
            m_Enemies.Despawn(owner);
            Assert.That(m_Enemies.Spawn(m_Definition, Vector2.zero), Is.SameAs(owner));

            Tick(Vector2.zero, 2f);
            Assert.That(m_Player.Current, Is.EqualTo(100f));
        }

        [Test]
        public void ReusedHazardComesBackClean()
        {
            EnemyHazard first = m_Hazards.Strike(Vector2.zero, 3f, 0.1f, 15f, m_Enemies.Spawn(m_Definition, Vector2.zero));
            m_Enemies.DespawnAll();
            Tick(Vector2.zero, 0.05f);
            Assert.That(m_Hazards.ActiveCount, Is.Zero);

            Assert.That(m_Hazards.Strike(Vector2.zero, 3f, 1f, 15f), Is.SameAs(first)); // no owner: nothing cancels it
            Tick(Vector2.zero, 0.95f);
            Assert.That(m_Player.Current, Is.EqualTo(100f));
            Tick(Vector2.zero, 0.1f);
            Assert.That(m_Player.Current, Is.EqualTo(85f).Within(1e-4f));
        }

        [Test]
        public void HazardTickAllocatesNothingOnceWarm()
        {
            var far = new Vector2(50f, 0f);
            m_Hazards.Strike(Vector2.zero, 3f, 10f, 15f);
            m_Hazards.Meteor(Vector2.zero, 1.1f, 10f, 10f);
            m_Hazards.Pool(Vector2.zero, 3f, 0.1f, 10f, 0.5f, 4f);
            m_Hazards.Lane(Vector2.zero, Vector2.right, 10f, 2f, 4f, 10f);
            Tick(far, 0.5f);

            Assert.That(() => m_Hazards.Tick(far, k_PlayerRadius, m_Player, 0.05f), Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void HittingThePlayerAllocatesNothingOnceWarm()
        {
            void Place()
            {
                m_Hazards.Strike(Vector2.zero, 3f, 0.01f, 1f);
                m_Hazards.Meteor(Vector2.zero, 1.1f, 0.01f, 1f);
                m_Hazards.Pool(Vector2.zero, 3f, 0f, 10f, 0.01f, 1f);
            }

            Place();
            Tick(Vector2.zero, 0.05f);
            Place();
            float before = m_Player.Current;

            Assert.That(() => m_Hazards.Tick(Vector2.zero, k_PlayerRadius, m_Player, 0.05f), Is.Not.AllocatingGCMemory());
            Assert.That(m_Player.Current, Is.LessThan(before)); // it did hit
        }
    }
}
