using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>The ranged enemy: holding distance, firing only on screen (TECHNICAL_DESIGN.md, Sections 7.3 and 7.4).</summary>
    public sealed class RangedBehaviourTests
    {
        private static readonly Rect s_View = new Rect(-10f, -5f, 20f, 10f);

        private GameObject m_Root;
        private EnemySystem m_Enemies;
        private PlayerHealth m_Player;
        private EnemyProjectileSystem m_Shots;
        private RangedBehaviour m_Ranged;
        private EnemyDefinition m_Definition;

        [SetUp]
        public void SetUp()
        {
            m_Root = new GameObject("Test Root");
            var prefab = new GameObject("Enemy Prefab").AddComponent<Enemy>();
            prefab.transform.SetParent(m_Root.transform, false);
            m_Enemies = new EnemySystem(prefab, m_Root.transform);
            m_Player = new GameObject("Player").AddComponent<PlayerHealth>();
            m_Player.transform.SetParent(m_Root.transform, false);
            var shotPrefab = new GameObject("Shot Prefab").AddComponent<EnemyShot>();
            shotPrefab.transform.SetParent(m_Root.transform, false);
            m_Shots = new EnemyProjectileSystem(shotPrefab, m_Root.transform);

            m_Ranged = ScriptableObject.CreateInstance<RangedBehaviour>();
            m_Definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            var serialized = new SerializedObject(m_Definition);
            serialized.FindProperty("m_MaxHealth").floatValue = 15f;
            serialized.FindProperty("m_MoveSpeed").floatValue = 2.2f;
            serialized.FindProperty("m_Behaviour").objectReferenceValue = m_Ranged;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Root);
            Object.DestroyImmediate(m_Definition);
            Object.DestroyImmediate(m_Ranged);
        }

        private void Tick(float runTime, float deltaTime = 0.1f)
        {
            m_Enemies.Tick(new EnemyTickContext(Vector2.zero, m_Enemies.ActiveEnemies, m_Player, runTime, null, s_View, m_Shots), deltaTime);
        }

        [Test]
        public void ApproachesToTheHoldDistanceAndStops()
        {
            Enemy enemy = m_Enemies.Spawn(m_Definition, new Vector2(9f, 0f));
            for (int i = 1; i <= 30; i++)
                Tick(i * 0.1f);

            Assert.That(enemy.Position.magnitude, Is.EqualTo(6f).Within(0.05f));
        }

        [Test]
        public void ApproachesUntilOnScreenEvenWithinHoldDistance()
        {
            Enemy enemy = m_Enemies.Spawn(m_Definition, new Vector2(0f, 5.8f));
            for (int i = 1; i <= 20; i++)
            {
                if (enemy.Position.y > 4.5f)
                    Assert.That(m_Shots.ActiveCount, Is.Zero, "no shot while off screen");
                Tick(i * 0.1f);
            }

            Assert.That(enemy.Position.y, Is.LessThanOrEqualTo(4.5f + 1e-3f));
            Assert.That(enemy.Position.y, Is.GreaterThan(4f));
        }

        [Test]
        public void StackedRangedEnemiesSpreadApart()
        {
            Enemy first = m_Enemies.Spawn(m_Definition, new Vector2(5f, 0f));
            Enemy second = m_Enemies.Spawn(m_Definition, new Vector2(5f, 0f));
            for (int i = 1; i <= 50; i++)
                Tick(i * 0.1f);

            // A gentle push: they end side by side (spacing 0.9), not far apart.
            Assert.That((first.Position - second.Position).magnitude, Is.InRange(0.7f, 0.9f));
        }

        [Test]
        public void WaitsABeatAfterComingIntoView()
        {
            Enemy enemy = m_Enemies.Spawn(m_Definition, new Vector2(0f, 5.8f));
            float enteredView = -1f, firstShot = -1f;
            for (int i = 1; i <= 50 && firstShot < 0f; i++)
            {
                float t = i * 0.1f;
                if (enteredView < 0f && enemy.Position.y <= 4.5f)
                    enteredView = t;
                Tick(t);
                if (m_Shots.ActiveCount > 0)
                    firstShot = t;
            }

            Assert.That(enteredView, Is.GreaterThan(0f));
            Assert.That(firstShot - enteredView, Is.InRange(0.9f, 2.1f));
        }

        [Test]
        public void FiresEveryTwoSecondsWhileOnScreen()
        {
            m_Enemies.Spawn(m_Definition, new Vector2(5f, 0f), 1f, 1.5f);

            Tick(0f);
            Assert.That(m_Shots.ActiveCount, Is.EqualTo(1));
            Assert.That(m_Shots.ActiveShots[0].Velocity.normalized.x, Is.EqualTo(-1f).Within(1e-4f));
            Assert.That(m_Shots.ActiveShots[0].Damage, Is.EqualTo(4.5f).Within(1e-4f));

            for (int i = 1; i <= 19; i++)
                Tick(i * 0.1f);
            Assert.That(m_Shots.ActiveCount, Is.EqualTo(1));
            Tick(2f);
            Assert.That(m_Shots.ActiveCount, Is.EqualTo(2));
        }

        [Test]
        public void DoesNotFireWhenStunned()
        {
            Enemy enemy = m_Enemies.Spawn(m_Definition, new Vector2(5f, 0f));
            m_Enemies.ApplyStun(enemy, 10f, 0f);
            for (int i = 0; i <= 30; i++)
                Tick(i * 0.1f);

            Assert.That(m_Shots.ActiveCount, Is.Zero);
        }

        [Test]
        public void SlowedRangedMovesSlower()
        {
            Enemy enemy = m_Enemies.Spawn(m_Definition, new Vector2(9f, 0f));
            m_Enemies.ApplySlow(enemy, 0.5f, 10f, 0f);
            Tick(0.1f);

            Assert.That(enemy.Position.x, Is.EqualTo(9f - 2.2f * 0.1f * 0.5f).Within(1e-4f));
        }
    }
}
