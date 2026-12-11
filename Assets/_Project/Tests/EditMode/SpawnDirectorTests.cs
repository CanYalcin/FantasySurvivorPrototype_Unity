using System.Collections.Generic;
using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Game.Tests
{
    /// <summary>The spawn director: refill, cap, swarms, thresholds and culling (TECHNICAL_DESIGN.md, Section 7.5).</summary>
    public sealed class SpawnDirectorTests
    {
        private GameObject m_Root;
        private EnemySystem m_Enemies;
        private StageWorld m_World;
        private TestStillBehaviour m_Behaviour;
        private EnemyDefinition m_Chaser;

        [SetUp]
        public void SetUp()
        {
            m_Root = new GameObject("Test Root");
            var prefab = new GameObject("Enemy Prefab").AddComponent<Enemy>();
            prefab.transform.SetParent(m_Root.transform, false);
            m_Enemies = new EnemySystem(prefab, m_Root.transform);
            m_World = new StageWorld(new Vector2(300f, 300f), new List<ObstacleData>());
            m_Behaviour = ScriptableObject.CreateInstance<TestStillBehaviour>();
            m_Chaser = ScriptableObject.CreateInstance<EnemyDefinition>();
            var serialized = new SerializedObject(m_Chaser);
            serialized.FindProperty("m_MaxHealth").floatValue = 10f;
            serialized.FindProperty("m_Behaviour").objectReferenceValue = m_Behaviour;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Root);
            Object.DestroyImmediate(m_Chaser);
            Object.DestroyImmediate(m_Behaviour);
        }

        // The default schedule with every enemy slot filled in; optionally without swarms or with another table.
        private SpawnSettings Settings(bool swarms = true, int[] table = null)
        {
            SpawnSettings settings = SpawnSettings.Default;
            for (int i = 0; i < settings.Entries.Length; i++)
                settings.Entries[i].Enemy = m_Chaser;
            for (int i = 0; i < settings.Swarms.Length; i++)
                settings.Swarms[i].Enemy = m_Chaser;
            if (!swarms)
                settings.Swarms = new SwarmEvent[0];
            if (table != null)
                settings.TargetAlivePerMinute = table;
            return settings;
        }

        private SpawnDirector Director(SpawnSettings settings) => new SpawnDirector(settings, m_Enemies, m_World, new System.Random(1));

        private static Rect View(Vector2 player) => new Rect(player.x - 10f, player.y - 5f, 20f, 10f);

        private static void TickFor(SpawnDirector director, float from, float seconds, Vector2 player, float step = 0.1f)
        {
            int ticks = Mathf.RoundToInt(seconds / step);
            for (int i = 1; i <= ticks; i++)
                director.Tick(from + i * step, step, player, View(player));
        }

        private SpawnSettings OnlySwarm(SwarmKind kind, int count)
        {
            SpawnSettings settings = Settings(table: new[] { 0 });
            settings.Swarms = new[] { new SwarmEvent { TimeSeconds = 0f, Kind = kind, Count = count, Enemy = m_Chaser } };
            settings.Breathers = new float[0];
            return settings;
        }

        [Test]
        public void RefillsTowardTheTargetAtTheRate()
        {
            SpawnDirector director = Director(Settings(swarms: false));

            director.Tick(0f, 0.1f, Vector2.zero, View(Vector2.zero));
            Assert.That(m_Enemies.ActiveCount, Is.EqualTo(1));

            TickFor(director, 0f, 2f, Vector2.zero);
            Assert.That(m_Enemies.ActiveCount, Is.EqualTo(15));
            TickFor(director, 2f, 2f, Vector2.zero);
            Assert.That(m_Enemies.ActiveCount, Is.EqualTo(15));
        }

        [Test]
        public void RefillStopsAtTheCap()
        {
            SpawnDirector director = Director(Settings(swarms: false, table: new[] { 500 }));

            TickFor(director, 0f, 20f, Vector2.zero, 0.5f);
            Assert.That(m_Enemies.ActiveCount, Is.EqualTo(150));
        }

        [Test]
        public void SwarmSpawnsInFullAtTheCap()
        {
            for (int i = 0; i < 150; i++)
            {
                float angle = i * 0.042f;
                m_Enemies.Spawn(m_Chaser, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 13f);
            }

            SpawnDirector director = Director(Settings());
            director.Tick(120f, 0.1f, Vector2.zero, View(Vector2.zero));
            Assert.That(m_Enemies.ActiveCount, Is.EqualTo(174));

            TickFor(director, 120f, 3f, Vector2.zero);
            Assert.That(m_Enemies.ActiveCount, Is.EqualTo(174));
        }

        [Test]
        public void RingSurroundsThePlayerOffScreen()
        {
            Director(OnlySwarm(SwarmKind.Ring, 24)).Tick(0f, 0.1f, Vector2.zero, View(Vector2.zero));

            Assert.That(m_Enemies.ActiveCount, Is.EqualTo(24));
            var octants = new HashSet<int>();
            foreach (Enemy enemy in m_Enemies.ActiveEnemies)
            {
                Assert.That(View(Vector2.zero).Contains(enemy.Position), Is.False);
                octants.Add(Mathf.FloorToInt((Mathf.Atan2(enemy.Position.y, enemy.Position.x) + Mathf.PI) / (Mathf.PI / 4f)));
            }

            Assert.That(octants.Count, Is.GreaterThanOrEqualTo(6));
        }

        [Test]
        public void StampedeComesFromOneSide()
        {
            Director(OnlySwarm(SwarmKind.Stampede, 30)).Tick(0f, 0.1f, Vector2.zero, View(Vector2.zero));

            Assert.That(m_Enemies.ActiveCount, Is.EqualTo(30));
            Rect view = View(Vector2.zero);
            int left = 0, right = 0, below = 0, above = 0;
            foreach (Enemy enemy in m_Enemies.ActiveEnemies)
            {
                if (enemy.Position.x < view.xMin) left++;
                if (enemy.Position.x > view.xMax) right++;
                if (enemy.Position.y < view.yMin) below++;
                if (enemy.Position.y > view.yMax) above++;
            }

            Assert.That(Mathf.Max(Mathf.Max(left, right), Mathf.Max(below, above)), Is.EqualTo(30));
        }

        [Test]
        public void SwarmNearTheEdgeStaysOffScreenAndInside()
        {
            var player = new Vector2(145f, 0f);
            Director(OnlySwarm(SwarmKind.Ring, 24)).Tick(0f, 0.1f, player, View(player));

            Assert.That(m_Enemies.ActiveCount, Is.GreaterThan(0));
            foreach (Enemy enemy in m_Enemies.ActiveEnemies)
            {
                Assert.That(m_World.IsValidSpawn(enemy.Position, m_Chaser.CollisionRadius), Is.True);
                Assert.That(View(player).Contains(enemy.Position), Is.False);
            }
        }

        [Test]
        public void SpawnsUseThresholdMultipliers()
        {
            SpawnDirector director = Director(Settings(swarms: false));
            director.Tick(650f, 0.1f, Vector2.zero, View(Vector2.zero));

            Assert.That(m_Enemies.ActiveEnemies[0].CurrentHealth, Is.EqualTo(24.4f).Within(1e-4f)); // minute 10: ×2.44
        }

        [Test]
        public void CullsDistantOffScreenEnemiesOnly()
        {
            Enemy far = m_Enemies.Spawn(m_Chaser, new Vector2(30f, 0f));
            Enemy onScreen = m_Enemies.Spawn(m_Chaser, new Vector2(2f, 0f));
            Enemy nearOffScreen = m_Enemies.Spawn(m_Chaser, new Vector2(0f, 15f));

            Director(Settings(swarms: false, table: new[] { 0 })).Tick(0f, 0.1f, Vector2.zero, View(Vector2.zero));

            Assert.That(far.IsActive, Is.False);
            Assert.That(onScreen.IsActive, Is.True);
            Assert.That(nearOffScreen.IsActive, Is.True);
        }

        [Test]
        public void DisabledDirectorNeitherSpawnsNorCulls()
        {
            Enemy far = m_Enemies.Spawn(m_Chaser, new Vector2(30f, 0f));
            SpawnDirector director = Director(Settings());
            director.Enabled = false;

            TickFor(director, 119f, 3f, Vector2.zero);
            Assert.That(far.IsActive, Is.True);
            Assert.That(m_Enemies.ActiveCount, Is.EqualTo(1));
        }

        [Test]
        public void DirectorTickAllocatesNothingOnceWarm()
        {
            SpawnDirector director = Director(Settings(swarms: false));
            TickFor(director, 0f, 3f, Vector2.zero);

            float time = 3f;
            Assert.That(() =>
            {
                time += 0.1f;
                director.Tick(time, 0.1f, Vector2.zero, View(Vector2.zero));
            }, Is.Not.AllocatingGCMemory());
        }
    
        [Test]
        public void StampedeNearTheEdgeStaysOnOneSide()
        {
            var player = new Vector2(145f, 0f);
            Rect view = View(player);
            for (int seed = 1; seed <= 8; seed++)
            {
                m_Enemies.DespawnAll();
                var director = new SpawnDirector(OnlySwarm(SwarmKind.Stampede, 30), m_Enemies, m_World, new System.Random(seed));
                director.Tick(0f, 0.1f, player, view);

                int left = 0, right = 0, below = 0, above = 0;
                foreach (Enemy enemy in m_Enemies.ActiveEnemies)
                {
                    if (enemy.Position.x < view.xMin) left++;
                    if (enemy.Position.x > view.xMax) right++;
                    if (enemy.Position.y < view.yMin) below++;
                    if (enemy.Position.y > view.yMax) above++;
                }

                Assert.That(Mathf.Max(Mathf.Max(left, right), Mathf.Max(below, above)), Is.EqualTo(m_Enemies.ActiveCount), $"seed {seed}");
            }
        }

        [Test]
        public void RingNearTheEdgeDoesNotStackEnemies()
        {
            var player = new Vector2(145f, 0f);
            Director(OnlySwarm(SwarmKind.Ring, 24)).Tick(0f, 0.1f, player, View(player));

            IReadOnlyList<Enemy> enemies = m_Enemies.ActiveEnemies;
            for (int i = 0; i < enemies.Count; i++)
                for (int j = i + 1; j < enemies.Count; j++)
                    Assert.That((enemies[i].Position - enemies[j].Position).sqrMagnitude, Is.GreaterThan(0.01f));
        }
    }
}
