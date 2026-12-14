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
        private EnemyDefinition m_Boss;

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

            m_Boss = ScriptableObject.CreateInstance<EnemyDefinition>();
            serialized = new SerializedObject(m_Boss);
            serialized.FindProperty("m_MaxHealth").floatValue = 100f;
            serialized.FindProperty("m_Behaviour").objectReferenceValue = m_Behaviour;
            serialized.FindProperty("m_Role").enumValueIndex = (int)EnemyRole.MiniBoss;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Root);
            Object.DestroyImmediate(m_Chaser);
            Object.DestroyImmediate(m_Boss);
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
                m_Enemies.Spawn(m_Chaser, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 6f); // inside the cull margin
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
        // The view reaches 10 to the sides and 5 up and down; the margin is 2 on every side.
        public void CullsEnemiesTwoUnitsPastTheScreenEdge()
        {
            Enemy onScreen = m_Enemies.Spawn(m_Chaser, new Vector2(2f, 0f));
            Enemy[] kept = { m_Enemies.Spawn(m_Chaser, new Vector2(11.9f, 0f)), m_Enemies.Spawn(m_Chaser, new Vector2(0f, -6.9f)), m_Enemies.Spawn(m_Chaser, new Vector2(-11.9f, 6.9f)) };
            Enemy[] culled = { m_Enemies.Spawn(m_Chaser, new Vector2(12.1f, 0f)), m_Enemies.Spawn(m_Chaser, new Vector2(0f, 7.1f)) };

            Director(Settings(swarms: false, table: new[] { 0 })).Tick(0f, 0.1f, Vector2.zero, View(Vector2.zero));

            Assert.That(onScreen.IsActive, Is.True);
            Assert.That(System.Array.TrueForAll(kept, e => e.IsActive), Is.True);
            Assert.That(System.Array.Exists(culled, e => e.IsActive), Is.False);
        }

        // A ring starts up to 7 units above and below a wide view.
        [Test]
        public void ASwarmIsNotCulledBeforeItWasOnScreen()
        {
            SpawnDirector director = Director(OnlySwarm(SwarmKind.Ring, 24));
            TickFor(director, 0f, 1f, Vector2.zero);
            Assert.That(m_Enemies.ActiveCount, Is.EqualTo(24));

            Enemy enemy = m_Enemies.ActiveEnemies[0];
            enemy.Position = new Vector2(0f, 4f);
            director.Tick(1.1f, 0.1f, Vector2.zero, View(Vector2.zero));
            enemy.Position = new Vector2(0f, 8f);
            director.Tick(1.2f, 0.1f, Vector2.zero, View(Vector2.zero));

            Assert.That(m_Enemies.ActiveCount, Is.EqualTo(23));
        }

        // The view is 20 wide and 10 high. Ahead along the short axis enemies come into view close by, so fewer come from there.
        [TestCase(1f, 0.2f, 0.7f)]
        [TestCase(-0.9f, -0.5f, 0.7f)]
        [TestCase(0.3f, 1f, 0.4f)]
        [TestCase(0.6f, -0.8f, 0.4f)]
        public void ARunningPlayerMeetsNewEnemiesAheadAndAtTheSides(float x, float y, float aheadShare)
        {
            SpawnDirector director = Director(Settings(swarms: false, table: new[] { 150 }));
            Vector2 move = new Vector2(x, y).normalized * 5f;
            Vector2 forward = Mathf.Abs(x) >= Mathf.Abs(y) ? new Vector2(Mathf.Sign(x), 0f) : new Vector2(0f, Mathf.Sign(y));
            int ahead = 0, beside = 0, behind = 0;
            Vector2 player = Vector2.zero;
            director.Tick(0f, 0.1f, player, View(player));
            m_Enemies.DespawnAll();
            for (int i = 1; i <= 400; i++)
            {
                player = move * (i % 2 * 0.1f + i / 2 * 0.2f) * 0.5f; // stays on the map
                director.Tick(1f, 0.1f, player, View(player));
                Rect view = View(player);
                foreach (Enemy enemy in new List<Enemy>(m_Enemies.ActiveEnemies))
                {
                    Vector2 out1 = new Vector2(Outside(enemy.Position.x, view.xMin, view.xMax), Outside(enemy.Position.y, view.yMin, view.yMax));
                    Assert.That(out1, Is.Not.EqualTo(Vector2.zero), "on screen");
                    float along = Vector2.Dot(out1, forward);
                    if (along > 0f) ahead++;
                    else if (along < 0f) behind++;
                    else beside++;

                    // Along the short axis: not from the middle fifth of the edge ahead, and beside only in the front half.
                    Vector2 offset = enemy.Position - view.center;
                    if (forward.x == 0f && along > 0f)
                        Assert.That(Mathf.Abs(offset.x), Is.GreaterThanOrEqualTo(2f - 1e-3f));
                    if (forward.x == 0f && along == 0f)
                        Assert.That(Vector2.Dot(offset, forward), Is.GreaterThanOrEqualTo(-1e-3f));
                    m_Enemies.Despawn(enemy);
                }
            }

            Assert.That(behind, Is.Zero);
            Assert.That(ahead / (float)(ahead + beside), Is.EqualTo(aheadShare).Within(0.08f));
        }

        // In portrait the short axis is the horizontal one.
        [Test]
        public void InPortraitTheSidesAreTheShortAxis()
        {
            SpawnDirector director = Director(Settings(swarms: false, table: new[] { 150 }));
            Rect Tall(Vector2 p) => new Rect(p.x - 5f, p.y - 10f, 10f, 20f);
            int ahead = 0, all = 0;
            for (int i = 1; i <= 400; i++)
            {
                var player = new Vector2(i * 0.25f, 0f);
                director.Tick(1f, 0.1f, player, Tall(player));
                foreach (Enemy enemy in new List<Enemy>(m_Enemies.ActiveEnemies))
                {
                    all++;
                    if (enemy.Position.x > Tall(player).xMax)
                    {
                        ahead++;
                        Assert.That(Mathf.Abs(enemy.Position.y), Is.GreaterThanOrEqualTo(2f - 1e-3f));
                    }

                    m_Enemies.Despawn(enemy);
                }
            }

            Assert.That(ahead / (float)all, Is.EqualTo(0.4f).Within(0.08f));
        }

        private static float Outside(float value, float min, float max) => value < min ? value - min : value > max ? value - max : 0f;

        // Running along the map's edge and into its corner.
        [TestCase(145f, 0f, 0f, 1f)]
        [TestCase(146f, 147f, 1f, 0.2f)]
        public void RefillsAtTheMapsEdgeAreValid(float x, float y, float moveX, float moveY)
        {
            SpawnDirector director = Director(Settings(swarms: false, table: new[] { 150 }));
            var player = new Vector2(x, y);
            Vector2 move = new Vector2(moveX, moveY).normalized * 0.01f;
            int spawned = 0;
            for (int i = 0; i < 100; i++)
            {
                player += move;
                director.Tick(1f + i * 0.001f, 0.001f, player, View(player));
                director.Tick(1f, 0.1f, player + move * 60f, View(player));
                foreach (Enemy enemy in new List<Enemy>(m_Enemies.ActiveEnemies))
                {
                    Assert.That(View(player).Contains(enemy.Position), Is.False);
                    Assert.That(m_World.IsValidSpawn(enemy.Position, enemy.CollisionRadius), Is.True);
                    m_Enemies.Despawn(enemy);
                    spawned++;
                }
            }

            Assert.That(spawned, Is.GreaterThan(90));
        }

        [Test]
        public void NewEnemiesAheadAreSpreadOut()
        {
            SpawnDirector director = Director(Settings(swarms: false, table: new[] { 150 }));
            director.Tick(0f, 0.1f, Vector2.zero, View(Vector2.zero));
            m_Enemies.DespawnAll();

            director.Tick(1f, 0.6f, new Vector2(3f, 0f), View(new Vector2(3f, 0f))); // six at once

            Assert.That(m_Enemies.ActiveCount, Is.EqualTo(6));
            for (int i = 0; i < 6; i++)
                for (int j = 0; j < i; j++)
                    Assert.That(Vector2.Distance(m_Enemies.ActiveEnemies[i].Position, m_Enemies.ActiveEnemies[j].Position), Is.GreaterThan(1f)); // 1.5 where the edge has room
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

        private SpawnSettings BossesAt(int target, params float[] times)
        {
            SpawnSettings settings = Settings(swarms: false, table: new[] { target });
            settings.Bosses = System.Array.ConvertAll(times, t => new BossEvent { TimeSeconds = t, Enemy = m_Boss });
            return settings;
        }

        // Raises the late minutes without touching the bosses (phase 5c).
        [Test]
        public void TheCrowdsDamageFactorLeavesBossesAlone()
        {
            SpawnSettings settings = BossesAt(5, 60f);
            settings.DamagePerMinute = new[] { 1f, 1.5f };
            settings.CrowdDamagePerMinute = new[] { 1f, 1.2f };
            settings.Swarms = new[] { new SwarmEvent { TimeSeconds = 60f, Kind = SwarmKind.Ring, Count = 4, Enemy = m_Chaser } };

            TickFor(Director(settings), 60f, 1f, Vector2.zero);

            Assert.That(CountOf(m_Chaser), Is.GreaterThanOrEqualTo(4));
            foreach (Enemy enemy in m_Enemies.ActiveEnemies)
                Assert.That(enemy.DamageMultiplier, Is.EqualTo(enemy.Definition == m_Boss ? 1.5f : 1.8f).Within(1e-4f));
        }

        [Test]
        public void EntryStopsSpawningAtItsShareOfTheTarget()
        {
            SpawnSettings settings = Settings(swarms: false, table: new[] { 20 });
            settings.Entries = new[]
            {
                new SpawnEntry { Enemy = m_Chaser, ToSeconds = float.PositiveInfinity, Weight = 1f },
                new SpawnEntry { Enemy = m_Boss, ToSeconds = float.PositiveInfinity, Weight = 50f, MaxShare = 0.2f },
            };
            SpawnDirector director = Director(settings);

            TickFor(director, 0f, 4f, Vector2.zero);
            Assert.That(m_Enemies.ActiveCount, Is.EqualTo(20));
            Assert.That(CountOf(m_Boss), Is.EqualTo(4));

            // A killed one frees its place.
            foreach (Enemy enemy in new List<Enemy>(m_Enemies.ActiveEnemies))
                if (enemy.Definition == m_Boss)
                    m_Enemies.Despawn(enemy);
            TickFor(director, 4f, 4f, Vector2.zero);
            Assert.That(CountOf(m_Boss), Is.EqualTo(4));
        }

        [Test]
        public void EntryPausesWhileABossLives()
        {
            SpawnSettings settings = Settings(swarms: false, table: new[] { 10 });
            settings.Entries = new[] { new SpawnEntry { Enemy = m_Chaser, ToSeconds = float.PositiveInfinity, Weight = 1f, NotDuringBosses = true } };
            SpawnDirector director = Director(settings);
            Enemy boss = director.SpawnBoss(m_Boss, View(Vector2.zero));

            TickFor(director, 0f, 3f, Vector2.zero);
            Assert.That(CountOf(m_Chaser), Is.Zero);
            m_Enemies.Despawn(boss);
            TickFor(director, 3f, 3f, Vector2.zero);
            Assert.That(CountOf(m_Chaser), Is.EqualTo(10));
        }

        private int CountOf(EnemyDefinition definition)
        {
            int count = 0;
            foreach (Enemy enemy in m_Enemies.ActiveEnemies)
                if (enemy.Definition == definition)
                    count++;
            return count;
        }

        [Test]
        public void FarBossIsRelocatedAheadOfTheRunningPlayer()
        {
            SpawnDirector director = Director(BossesAt(0));
            foreach (Vector2 direction in new[] { Vector2.up, Vector2.right, Vector2.down, Vector2.left })
            {
                Enemy boss = director.SpawnBoss(m_Boss, View(Vector2.zero));
                for (int seed = 0; seed < 5; seed++)
                {
                    director.Tick(1f, 0.1f, Vector2.zero, View(Vector2.zero));
                    boss.Position = direction * -30f; // left behind
                    Vector2 player = direction * 0.5f;
                    director.Tick(1.1f, 0.1f, player, View(player));
                    Vector2 toBoss = boss.Position - player;
                    Assert.That(Vector2.Angle(direction, toBoss), Is.LessThan(60f), $"running {direction}, boss at {toBoss}");
                    Assert.That(View(player).Contains(boss.Position), Is.False);
                }

                m_Enemies.DespawnAll();
            }
        }

        [Test]
        public void BossEventsFireOncePerTickAcrossASkip()
        {
            SpawnDirector director = Director(BossesAt(0, 300f, 600f));

            director.Tick(299f, 0.1f, Vector2.zero, View(Vector2.zero));
            Assert.That(director.Bosses.Living, Is.Empty);
            director.Tick(650f, 0.1f, Vector2.zero, View(Vector2.zero));
            Assert.That(director.Bosses.Living.Count, Is.EqualTo(1));
            TickFor(director, 650f, 1f, Vector2.zero);
            Assert.That(director.Bosses.Living.Count, Is.EqualTo(2));
            Assert.That(director.Bosses.Spawned(EnemyRole.MiniBoss), Is.EqualTo(2));
            Assert.That(m_Enemies.ActiveCount, Is.EqualTo(2));
            foreach (Enemy boss in director.Bosses.Living)
            {
                Assert.That(View(Vector2.zero).Contains(boss.Position), Is.False);
                Assert.That(boss.CurrentHealth, Is.EqualTo(244f).Within(1e-3f)); // minute 10: ×2.44
            }
        }

        [Test]
        public void BossesAreNeverCulled()
        {
            SpawnDirector director = Director(BossesAt(0));
            Enemy boss = director.SpawnBoss(m_Boss, View(Vector2.zero));
            boss.Position = new Vector2(20f, 0f); // off screen, past the despawn distance of 18

            TickFor(director, 0f, 1f, Vector2.zero);
            Assert.That(boss.IsActive, Is.True);
            Assert.That(boss.Position, Is.EqualTo(new Vector2(20f, 0f)));
        }

        [Test]
        public void FarBossIsRelocatedAndKeepsItsState()
        {
            SpawnDirector director = Director(BossesAt(0));
            Enemy boss = director.SpawnBoss(m_Boss, View(Vector2.zero));
            m_Enemies.ApplyDamage(boss, 40f, 0f);
            int serial = boss.SpawnSerial;
            EnemyBehaviourState state = boss.BehaviourState;
            boss.Position = new Vector2(30f, 0f);

            director.Tick(1f, 0.1f, Vector2.zero, View(Vector2.zero));
            Assert.That(boss.Position.magnitude, Is.LessThan(14f));
            Assert.That(View(Vector2.zero).Contains(boss.Position), Is.False);
            Assert.That(boss.CurrentHealth, Is.EqualTo(60f).Within(1e-4f));
            Assert.That(boss.SpawnSerial, Is.EqualTo(serial));
            Assert.That(boss.BehaviourState, Is.SameAs(state));
            Assert.That(director.Bosses.Living, Is.EqualTo(new[] { boss }));
        }

        [Test]
        public void BossesDoNotCountTowardTheTarget()
        {
            SpawnDirector director = Director(BossesAt(5));
            director.SpawnBoss(m_Boss, View(Vector2.zero));

            TickFor(director, 0f, 2f, Vector2.zero);
            Assert.That(m_Enemies.ActiveCount, Is.EqualTo(6));
        }

        [Test]
        public void ClearedBossLeavesTheTracker()
        {
            SpawnDirector director = Director(BossesAt(0));
            director.SpawnBoss(m_Boss, View(Vector2.zero));
            m_Enemies.DespawnAll();
            director.Enabled = false; // also while the developer toggle is off

            director.Tick(1f, 0.1f, Vector2.zero, View(Vector2.zero));
            Assert.That(director.Bosses.Living, Is.Empty);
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
