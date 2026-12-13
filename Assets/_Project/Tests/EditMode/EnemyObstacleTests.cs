using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>Enemies slide around obstacles and stay inside the play area (TECHNICAL_DESIGN.md, Section 7.10).</summary>
    public sealed class EnemyObstacleTests
    {
        private const float k_Frame = 1f / 60f;

        private GameObject m_Root;
        private EnemySystem m_System;
        private PlayerHealth m_Player;
        private ChaseBehaviour m_Chase;
        private EnemyDefinition m_Definition;

        [SetUp]
        public void SetUp()
        {
            m_Root = new GameObject("Test Root");
            var prefab = new GameObject("Enemy Prefab").AddComponent<Enemy>();
            prefab.transform.SetParent(m_Root.transform, false);
            m_System = new EnemySystem(prefab, m_Root.transform);
            m_Player = new GameObject("Player").AddComponent<PlayerHealth>();
            m_Player.transform.SetParent(m_Root.transform, false);

            m_Chase = ScriptableObject.CreateInstance<ChaseBehaviour>(); // default configuration
            m_Definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            var serialized = new SerializedObject(m_Definition);
            serialized.FindProperty("m_MoveSpeed").floatValue = 2.7f;
            serialized.FindProperty("m_Behaviour").objectReferenceValue = m_Chase;
            serialized.FindProperty("m_CollisionRadius").floatValue = 0.4f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Root);
            Object.DestroyImmediate(m_Definition);
            Object.DestroyImmediate(m_Chase);
        }

        [Test]
        public void ChaserSlidesPastAnObstacle()
        {
            var obstacle = new ObstacleData { Position = new Vector2(3f, 0f), Radius = 1f };
            var world = new StageWorld(new Vector2(300f, 300f), new[] { obstacle });
            Enemy chaser = m_System.Spawn(m_Definition, Vector2.zero);
            var player = new Vector2(6f, 0.8f);

            for (int frame = 0; frame < 240; frame++)
            {
                m_System.Tick(new EnemyTickContext(player, m_System.ActiveEnemies, m_Player, frame * k_Frame, world), k_Frame);
                Assert.That(Vector2.Distance(chaser.Position, obstacle.Position), Is.GreaterThanOrEqualTo(1.4f - 1e-3f), $"frame {frame}");
            }

            Assert.That(chaser.Position.x, Is.GreaterThan(4f), "got past the obstacle");
        }

        [Test]
        public void EnemyStaysInsideTheArea()
        {
            var world = new StageWorld(new Vector2(10f, 10f), new ObstacleData[0]);
            Enemy chaser = m_System.Spawn(m_Definition, Vector2.zero);

            for (int frame = 0; frame < 240; frame++)
                m_System.Tick(new EnemyTickContext(new Vector2(20f, 0f), m_System.ActiveEnemies, m_Player, frame * k_Frame, world), k_Frame);

            Assert.That(chaser.Position.x, Is.LessThanOrEqualTo(4.6f + 1e-4f));
        }

        [Test]
        public void BossStaysInTheArenaAndAChaserMayLeave()
        {
            var world = new StageWorld(new Vector2(300f, 300f), new ObstacleData[0]);
            world.RaiseArena(Vector2.zero, 5f);
            Enemy chaser = m_System.Spawn(m_Definition, Vector2.zero);
            EnemyDefinition bossDefinition = Object.Instantiate(m_Definition);
            TestAttack.Set(bossDefinition, ("m_Role", (int)EnemyRole.StageBoss));
            Enemy boss = m_System.Spawn(bossDefinition, Vector2.zero);

            for (int frame = 0; frame < 300; frame++)
                m_System.Tick(new EnemyTickContext(new Vector2(20f, 0f), m_System.ActiveEnemies, m_Player, frame * k_Frame, world), k_Frame);

            Object.DestroyImmediate(bossDefinition);
            Assert.That(boss.Position.magnitude, Is.LessThanOrEqualTo(4.6f + 1e-3f));
            Assert.That(chaser.Position.x, Is.GreaterThan(6f));
        }
    }
}
