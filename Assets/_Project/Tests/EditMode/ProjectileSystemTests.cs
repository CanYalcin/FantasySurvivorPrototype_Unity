using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Game.Tests
{
    /// <summary>Pooled projectiles, swept hits, pierce, range and explosions (TECHNICAL_DESIGN.md, Section 9.2).</summary>
    public sealed class ProjectileSystemTests
    {
        private const float k_Frame = 1f / 60f;

        private GameObject m_Root;
        private EnemySystem m_Enemies;
        private ProjectileSystem m_Projectiles;
        private TestStillBehaviour m_Behaviour;
        private EnemyDefinition m_Definition; // health 100, collision radius 0.4
        private float m_RunTime;

        [SetUp]
        public void SetUp()
        {
            m_RunTime = 0f;
            m_Root = new GameObject("Test Root");
            var enemyPrefab = new GameObject("Enemy Prefab").AddComponent<Enemy>();
            enemyPrefab.transform.SetParent(m_Root.transform, false);
            m_Enemies = new EnemySystem(enemyPrefab, m_Root.transform);
            var projectilePrefab = new GameObject("Projectile Prefab").AddComponent<Projectile>();
            projectilePrefab.transform.SetParent(m_Root.transform, false);
            m_Projectiles = new ProjectileSystem(projectilePrefab, m_Root.transform, new System.Random(1));

            m_Behaviour = ScriptableObject.CreateInstance<TestStillBehaviour>();
            m_Definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            var serialized = new SerializedObject(m_Definition);
            serialized.FindProperty("m_MaxHealth").floatValue = 100f;
            serialized.FindProperty("m_CollisionRadius").floatValue = 0.4f;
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

        private static ProjectileSpec Spec(Vector2 velocity, float damage = 10f, int maxHits = 1, float range = 20f)
        {
            return new ProjectileSpec
            {
                Position = Vector2.zero, Velocity = velocity, Radius = 0.2f, Damage = damage, MaxHits = maxHits, Range = range,
                Color = Color.white, Size = Vector2.one,
            };
        }

        private Enemy Spawn(float x, float y = 0f) => m_Enemies.Spawn(m_Definition, new Vector2(x, y));

        private void Tick(int frames = 1)
        {
            for (int i = 0; i < frames; i++)
            {
                m_RunTime += k_Frame;
                m_Projectiles.Tick(m_Enemies, m_RunTime, k_Frame, Vector2.zero);
            }
        }

        [Test]
        public void HitsAnEnemyOnItsPath()
        {
            Enemy enemy = Spawn(2f);
            m_Projectiles.Spawn(Spec(new Vector2(5f, 0f)));

            Tick(30);
            Assert.That(enemy.CurrentHealth, Is.EqualTo(90f));
            Assert.That(m_Projectiles.ActiveCount, Is.Zero);
        }

        [Test]
        public void FastProjectileDoesNotTunnel()
        {
            Enemy enemy = Spawn(1.5f);
            m_Projectiles.Spawn(Spec(new Vector2(180f, 0f))); // 3 units in one frame

            Tick();
            Assert.That(enemy.CurrentHealth, Is.EqualTo(90f));
        }

        [Test]
        public void MeetsAnEnemyComingTowardsIt()
        {
            Enemy enemy = Spawn(1.2f);
            m_Enemies.Tick(new EnemyTickContext(Vector2.zero, m_Enemies.ActiveEnemies, null, 0f), k_Frame); // previous = 1.2
            enemy.Position = new Vector2(-1f, 0f); // crossed the projectile's start during the enemy step
            m_Projectiles.Spawn(Spec(new Vector2(30f, 0f))); // 0 → 0.5 this frame

            Tick();
            Assert.That(enemy.CurrentHealth, Is.EqualTo(90f));
        }

        [Test]
        public void NonPiercingStopsAtFirstHit()
        {
            Enemy near = Spawn(2f);
            Enemy far = Spawn(3f);
            m_Projectiles.Spawn(Spec(new Vector2(240f, 0f)));

            Tick();
            Assert.That(near.CurrentHealth, Is.EqualTo(90f));
            Assert.That(far.CurrentHealth, Is.EqualTo(100f));
            Assert.That(m_Projectiles.ActiveCount, Is.Zero);
        }

        [Test]
        public void PiercesUpToMaxHitsAndNeverTwice()
        {
            Enemy[] line = { Spawn(1f), Spawn(2f), Spawn(3f), Spawn(4f) };
            m_Projectiles.Spawn(Spec(new Vector2(5f, 0f), maxHits: 3));

            Tick(60);
            Assert.That(line[0].CurrentHealth, Is.EqualTo(90f));
            Assert.That(line[1].CurrentHealth, Is.EqualTo(90f));
            Assert.That(line[2].CurrentHealth, Is.EqualTo(90f));
            Assert.That(line[3].CurrentHealth, Is.EqualTo(100f));
            Assert.That(m_Projectiles.ActiveCount, Is.Zero);
        }

        [Test]
        public void PiercingProjectileNeverHitsTheSameEnemyTwice()
        {
            Enemy rider = Spawn(0.5f);
            Projectile projectile = m_Projectiles.Spawn(Spec(new Vector2(5f, 0f), maxHits: 3));

            for (int i = 0; i < 20; i++)
            {
                rider.Position = projectile.Position;
                Tick();
            }

            Assert.That(rider.CurrentHealth, Is.EqualTo(90f));
            Assert.That(m_Projectiles.ActiveCount, Is.EqualTo(1));
        }

        [Test]
        public void DespawnsAtItsRange()
        {
            m_Projectiles.Spawn(Spec(new Vector2(10f, 0f), range: 10f));

            Tick(59);
            Assert.That(m_Projectiles.ActiveCount, Is.EqualTo(1));
            Tick(2);
            Assert.That(m_Projectiles.ActiveCount, Is.Zero);
            Assert.That(m_Projectiles.PooledCount, Is.EqualTo(1));
        }

        [Test]
        public void AGrowingShotReachesWiderFartherOut()
        {
            Enemy near = Spawn(1f, 0.7f);
            Enemy far = Spawn(9f, 0.7f); // the shot reaches 0.2 + 0.4 at first and 0.4 + 0.4 at the end
            ProjectileSpec spec = Spec(new Vector2(60f, 0f), maxHits: 5, range: 10f);
            spec.Growth = 1f;
            Projectile shot = m_Projectiles.Spawn(spec);

            Assert.That(shot.transform.localScale.y, Is.EqualTo(1f).Within(1e-4f));
            Tick(5);
            Assert.That(shot.transform.localScale.y, Is.EqualTo(1.5f).Within(1e-3f));
            Tick(5);
            Assert.That(near.CurrentHealth, Is.EqualTo(100f));
            Assert.That(far.CurrentHealth, Is.EqualTo(90f));
        }

        [Test]
        public void AGrownShotNarrowsAgainOnItsWayBack()
        {
            ProjectileSpec spec = Spec(new Vector2(60f, 0f), maxHits: 5, range: 10f);
            spec.Growth = 1f;
            spec.Returns = true;
            Projectile shot = m_Projectiles.Spawn(spec);

            Tick(10);
            Assert.That(shot.IsReturning, Is.True);
            Assert.That(shot.HitRadius, Is.EqualTo(0.4f).Within(1e-4f));
            Assert.That(shot.transform.localScale.y, Is.EqualTo(2f).Within(1e-3f));

            float last = shot.HitRadius;
            while (shot.Position.x > 2.5f) // the player stands at the start
            {
                Tick();
                Assert.That(shot.HitRadius, Is.LessThanOrEqualTo(last));
                last = shot.HitRadius;
            }

            // Its first size times 1 to 1.4: a quarter of the way is left, plus the 1.6 units of one frame.
            Assert.That(shot.HitRadius, Is.InRange(0.2f, 0.285f));
            Assert.That(shot.transform.localScale.y, Is.EqualTo(shot.HitRadius / 0.2f).Within(1e-3f));
        }

        [Test]
        public void DoesNotHitBeyondItsRange()
        {
            Enemy enemy = Spawn(2.7f); // reach 0.2 + 0.4, so only a path past x = 2.1 could touch it
            m_Projectiles.Spawn(Spec(new Vector2(180f, 0f), range: 2f));

            Tick(3);
            Assert.That(enemy.CurrentHealth, Is.EqualTo(100f));
            Assert.That(m_Projectiles.ActiveCount, Is.Zero);
        }

        [Test]
        public void DeadEnemiesAreIgnored()
        {
            Enemy dead = Spawn(1f);
            m_Enemies.ApplyDamage(dead, 100f, 0f);
            Enemy alive = Spawn(2f);
            m_Projectiles.Spawn(Spec(new Vector2(180f, 0f)));

            Tick();
            Assert.That(alive.CurrentHealth, Is.EqualTo(90f));
        }

        [Test]
        public void ReusedProjectileComesBackClean()
        {
            Enemy enemy = Spawn(1f);
            Projectile first = m_Projectiles.Spawn(Spec(new Vector2(120f, 0f)));
            Tick();
            Assert.That(m_Projectiles.ActiveCount, Is.Zero);

            Projectile second = m_Projectiles.Spawn(Spec(new Vector2(120f, 0f)));
            Assert.That(second, Is.SameAs(first));
            Assert.That(second.Position, Is.EqualTo(Vector2.zero));
            Tick();
            Assert.That(enemy.CurrentHealth, Is.EqualTo(80f));
        }

        [Test]
        public void ExplosionHitsOthersOnceForHalfDamage()
        {
            Enemy target = Spawn(2f);
            Enemy near = Spawn(2f, 1f);
            Enemy far = Spawn(2f, 2f);
            ProjectileSpec spec = Spec(new Vector2(180f, 0f), damage: 20f);
            spec.ExplosionRadius = 1.2f;
            m_Projectiles.Spawn(spec);

            Tick(3);
            Assert.That(target.CurrentHealth, Is.EqualTo(80f));
            Assert.That(near.CurrentHealth, Is.EqualTo(90f));
            Assert.That(far.CurrentHealth, Is.EqualTo(100f));
        }

        // A fireball that hits nothing bursts where it ends instead of vanishing (user's test of 7a).
        [TestCase(1.2f, 90f)]
        [TestCase(0f, 100f)]
        public void AMissExplodesAtTheEndOfItsRange(float blast, float health)
        {
            Enemy beside = Spawn(5f, 1f);
            ProjectileSpec spec = Spec(new Vector2(60f, 0f), damage: 20f, range: 5f);
            spec.ExplosionRadius = blast;
            m_Projectiles.Spawn(spec);

            Tick(4);
            Assert.That(beside.CurrentHealth, Is.EqualTo(100f));
            Tick(2);
            Assert.That(beside.CurrentHealth, Is.EqualTo(health));
            Assert.That(m_Projectiles.ActiveCount, Is.Zero);
        }

        [Test]
        public void ExplosionReachesTheEnemyEdge()
        {
            Spawn(2f);
            Enemy touching = Spawn(2f, 1.1f);
            ProjectileSpec spec = Spec(new Vector2(180f, 0f), damage: 20f);
            spec.ExplosionRadius = 0.8f;
            m_Projectiles.Spawn(spec);

            Tick(3);
            Assert.That(touching.CurrentHealth, Is.EqualTo(90f));
        }

        [Test]
        public void AppliesBurnAndSlowOnHit()
        {
            Enemy burned = Spawn(1f);
            Enemy spared = Spawn(0f, 1f);
            ProjectileSpec spec = Spec(new Vector2(120f, 0f));
            spec.BurnChance = 1f;
            spec.BurnDps = 2f;
            spec.BurnDuration = 3f;
            spec.SlowFactor = 0.3f;
            spec.SlowDuration = 1.5f;
            m_Projectiles.Spawn(spec);

            spec.Velocity = new Vector2(0f, 120f);
            spec.BurnChance = 0f;
            m_Projectiles.Spawn(spec);

            Tick();
            Assert.That(burned.IsBurning, Is.True);
            Assert.That(burned.IsSlowed, Is.True);
            Assert.That(spared.IsBurning, Is.False);
            Assert.That(spared.IsSlowed, Is.True);
        }

        [TestCase(1f, true)]
        [TestCase(0f, false)]
        public void ExplosionVictimsRollBurnIndependently(float chance, bool burning)
        {
            Spawn(2f);
            Enemy a = Spawn(2f, 1f);
            Enemy b = Spawn(2f, -1f);
            ProjectileSpec spec = Spec(new Vector2(180f, 0f));
            spec.ExplosionRadius = 1.2f;
            spec.BurnChance = chance;
            spec.BurnDps = 2f;
            spec.BurnDuration = 3f;
            m_Projectiles.Spawn(spec);

            Tick();
            Assert.That(a.IsBurning, Is.EqualTo(burning));
            Assert.That(b.IsBurning, Is.EqualTo(burning));
        }

        [Test]
        public void ProjectileTickAllocatesNothingOnceWarm()
        {
            for (int i = 0; i < 20; i++)
                Spawn(1f + i);
            m_Projectiles.Spawn(Spec(new Vector2(5f, 0f), damage: 0.01f, maxHits: 100, range: 100f));
            Tick(30);

            Assert.That(() => Tick(), Is.Not.AllocatingGCMemory());
        }
    }
}
