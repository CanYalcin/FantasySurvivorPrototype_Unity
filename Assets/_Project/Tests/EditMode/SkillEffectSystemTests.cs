using System.Collections.Generic;
using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Game.Tests
{
    /// <summary>Ice pits, explosion flashes and returning blades (TECHNICAL_DESIGN.md, Sections 7.6 and 9.2).</summary>
    public sealed class SkillEffectSystemTests
    {
        private const float k_Frame = 1f / 60f;

        private readonly List<Object> m_Created = new List<Object>();
        private GameObject m_Root;
        private PlayerHealth m_Player;
        private EnemySystem m_Enemies;
        private ProjectileSystem m_Projectiles;
        private SkillEffectSystem m_Effects;
        private EnemyDefinition m_Definition;
        private Vector2 m_PlayerPosition;
        private float m_Time;

        [SetUp]
        public void SetUp()
        {
            m_Root = new GameObject("Test Root");
            m_Created.Add(m_Root);
            m_Player = Prefab<PlayerHealth>();
            m_Enemies = new EnemySystem(Prefab<Enemy>(), m_Root.transform);
            m_Effects = new SkillEffectSystem(Prefab<SkillEffect>(), m_Root.transform);
            m_Projectiles = new ProjectileSystem(Prefab<Projectile>(), m_Root.transform, new System.Random(1), m_Effects);
            m_Definition = Definition(EnemyRole.Ordinary, 1f);
            m_PlayerPosition = Vector2.zero;
            m_Time = 0f;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object created in m_Created)
                Object.DestroyImmediate(created);
            m_Created.Clear();
        }

        private T Prefab<T>() where T : Component
        {
            var component = new GameObject(typeof(T).Name).AddComponent<T>();
            component.transform.SetParent(m_Root.transform, false);
            return component;
        }

        private EnemyDefinition Definition(EnemyRole role, float slowResistance)
        {
            var behaviour = ScriptableObject.CreateInstance<TestStillBehaviour>();
            var definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            m_Created.Add(behaviour);
            m_Created.Add(definition);
            TestAttack.Set(definition, ("m_MaxHealth", 1000f), ("m_CollisionRadius", 0.4f), ("m_Behaviour", behaviour), ("m_Role", (int)role), ("m_SlowResistance", slowResistance));
            return definition;
        }

        private Enemy Spawn(float x, float y = 0f) => m_Enemies.Spawn(m_Definition, new Vector2(x, y));

        private void Run(float seconds)
        {
            for (int i = Mathf.RoundToInt(seconds / k_Frame); i > 0; i--)
            {
                m_Time += k_Frame;
                m_Enemies.Tick(new EnemyTickContext(m_PlayerPosition, m_Enemies.ActiveEnemies, m_Player, m_Time), k_Frame);
                m_Projectiles.Tick(m_Enemies, m_Time, k_Frame, m_PlayerPosition);
                m_Effects.Tick(m_Enemies, m_Time);
            }
        }

        private static ProjectileSpec Blade(int maxHits = 5) => new ProjectileSpec
        {
            Velocity = new Vector2(10f, 0f), Radius = 0.5f, Damage = 10f, MaxHits = maxHits, Range = 5f, Returns = true, Color = Color.white, Size = Vector2.one,
        };

        private static ProjectileSpec Shard() => new ProjectileSpec
        {
            Velocity = new Vector2(10f, 0f), Radius = 0.2f, Damage = 1f, MaxHits = 1, Range = 10f, SlowFactor = 0.4f, SlowDuration = 2f,
            PitRadius = 1f, PitSeconds = 2.5f, Color = Color.white, Size = Vector2.one,
        };

        [Test]
        public void AReturningBladeHitsAgainOnItsWayBack()
        {
            Enemy enemy = Spawn(3f);
            m_Projectiles.Spawn(Blade());

            Run(0.45f);
            Assert.That(enemy.CurrentHealth, Is.EqualTo(990f));
            Run(0.3f);
            Assert.That(enemy.CurrentHealth, Is.EqualTo(985f)); // half damage
            Run(0.5f);
            Assert.That(m_Projectiles.ActiveCount, Is.Zero);
        }

        [TestCase(0f, 0f, 0.5f)]
        [TestCase(-3f, 4f, 0.9f)] // 8.9 units at 10 per second
        [TestCase(5f, 0f, 0.05f)]
        public void AReturningBladeEndsAtThePlayer(float x, float y, float atMost)
        {
            m_Projectiles.Spawn(Blade());
            Run(0.4f);
            m_PlayerPosition = new Vector2(x, y);

            Run(0.12f + atMost + 0.05f);

            Assert.That(m_Projectiles.ActiveCount, Is.Zero);
        }

        // The user's test of 5d: a blade that flew back to where the player had been looked wrong.
        [Test]
        public void AReturningBladeFollowsTheMovingPlayerAndIsFaster()
        {
            m_Projectiles.Spawn(Blade());
            Run(0.55f); // turned at 5 units
            Assert.That(m_Projectiles.ActiveProjectiles[0].Spec.Velocity.magnitude, Is.EqualTo(16f).Within(1e-3f));

            m_PlayerPosition = new Vector2(0f, -6f);
            Run(0.1f);
            Projectile blade = m_Projectiles.ActiveProjectiles[0];
            Assert.That(Vector2.Angle(blade.Spec.Velocity, m_PlayerPosition - blade.Position), Is.LessThan(5f));

            Run(1f);
            Assert.That(m_Projectiles.ActiveCount, Is.Zero);
        }

        [Test]
        public void AReturningBladeNeverFliesForever()
        {
            m_Projectiles.Spawn(Blade());
            for (int i = 0; i < 60; i++) // faster than the blade for 6 s
            {
                m_PlayerPosition += new Vector2(0f, 2f);
                Run(0.1f);
            }

            Assert.That(m_Projectiles.ActiveCount, Is.Zero);
        }

        // On its way back it has no limit of hits, and an enemy that stays in its path is hit again.
        [Test]
        public void AReturningBladeCanHitTheSameEnemyAgain()
        {
            Enemy big = Spawn(5f);
            TestAttack.Set(m_Definition, ("m_CollisionRadius", 6f));
            ProjectileSpec spec = Blade(maxHits: 2);
            m_PlayerPosition = new Vector2(-5f, 0f);
            m_Projectiles.Spawn(spec);

            Run(2f);

            // 10 on the way out; on the way back at the turn and 0.4 s later. After 0.8 s the blade has left it.
            Assert.That(big.CurrentHealth, Is.EqualTo(1000f - 10f - 2f * 5f));
        }

        [Test]
        public void ABladeWithoutHitsLeftDoesNotReturn()
        {
            Enemy enemy = Spawn(2f);
            m_Projectiles.Spawn(Blade(maxHits: 1));

            Run(2f);

            Assert.That(enemy.CurrentHealth, Is.EqualTo(990f));
        }

        [Test]
        public void AHitLeavesAPitThatSlows()
        {
            Spawn(2f);
            m_Projectiles.Spawn(Shard());
            Run(0.3f);
            Assert.That(m_Effects.PitCount, Is.EqualTo(1));

            Enemy walksIn = Spawn(2f, 1.2f); // its edge is inside
            Enemy outside = Spawn(2f, 1.8f);
            Run(0.2f);

            Assert.That(walksIn.MoveSpeedMultiplier, Is.EqualTo(0.6f).Within(1e-4f));
            Assert.That(outside.MoveSpeedMultiplier, Is.EqualTo(1f));
            Assert.That(walksIn.CurrentHealth, Is.EqualTo(1000f));
        }

        [Test]
        public void APitEndsAfterItsTime()
        {
            m_Effects.AddPit(Vector2.zero, 1f, 2.5f, 0.4f, m_Time);
            Enemy enemy = Spawn(0.5f);
            Run(2.4f);
            Assert.That(enemy.IsSlowed, Is.True);

            Run(0.6f);

            Assert.That(m_Effects.PitCount, Is.Zero);
            Assert.That(enemy.IsSlowed, Is.False);
        }

        [Test]
        public void AHitInsideAPitRenewsIt()
        {
            m_Effects.AddPit(Vector2.zero, 1f, 2.5f, 0.4f, m_Time);
            Run(2f);
            m_Effects.AddPit(new Vector2(0.9f, 0f), 1f, 2.5f, 0.5f, m_Time);
            Assert.That(m_Effects.PitCount, Is.EqualTo(1));
            Run(2f);
            Assert.That(m_Effects.PitCount, Is.EqualTo(1));

            m_Effects.AddPit(new Vector2(1.1f, 0f), 1f, 2.5f, 0.4f, m_Time);
            Assert.That(m_Effects.PitCount, Is.EqualTo(2));
        }

        [Test]
        public void ARenewedPitIsNoLongerTheOldest()
        {
            for (int i = 0; i < 12; i++)
            {
                m_Effects.AddPit(new Vector2(i * 3f, 0f), 1f, 2.5f, 0.4f, m_Time);
                Run(k_Frame);
            }

            m_Effects.AddPit(Vector2.zero, 1f, 2.5f, 0.4f, m_Time);
            m_Effects.AddPit(new Vector2(36f, 0f), 1f, 2.5f, 0.4f, m_Time);
            Enemy atTheRenewed = Spawn(0f);
            Enemy atTheSecond = Spawn(3f);
            Run(0.2f);

            Assert.That(m_Effects.PitCount, Is.EqualTo(12));
            Assert.That(atTheRenewed.IsSlowed, Is.True);
            Assert.That(atTheSecond.IsSlowed, Is.False);
        }

        [Test]
        public void TheOldestOfThirteenPitsGoes()
        {
            for (int i = 0; i < 13; i++)
            {
                m_Effects.AddPit(new Vector2(i * 3f, 0f), 1f, 2.5f, 0.4f, m_Time);
                Run(k_Frame);
            }

            Enemy atTheFirst = Spawn(0f);
            Enemy atTheSecond = Spawn(3f);
            Run(0.2f);

            Assert.That(m_Effects.PitCount, Is.EqualTo(12));
            Assert.That(atTheFirst.IsSlowed, Is.False);
            Assert.That(atTheSecond.IsSlowed, Is.True);
        }

        [Test]
        public void BossesAreSlowedHalfAsMuch()
        {
            m_Effects.AddPit(Vector2.zero, 1f, 2.5f, 0.4f, m_Time);
            Enemy boss = m_Enemies.Spawn(Definition(EnemyRole.MiniBoss, 0.5f), Vector2.zero);

            Run(0.2f);

            Assert.That(boss.MoveSpeedMultiplier, Is.EqualTo(0.8f).Within(1e-4f));
        }

        [Test]
        public void AnExplosionFlashes()
        {
            Spawn(2f);
            ProjectileSpec ball = Shard();
            ball.PitRadius = 0f;
            ball.ExplosionRadius = 1.3f;
            m_Projectiles.Spawn(ball);

            Run(0.2f);
            Assert.That(m_Effects.ActiveCount, Is.EqualTo(1));
            Assert.That(m_Effects.PitCount, Is.Zero);
            Run(0.5f);
            Assert.That(m_Effects.ActiveCount, Is.Zero);
        }

        [Test]
        public void TickAllocatesNothingOnceWarm()
        {
            for (int i = 0; i < 30; i++)
                Spawn(i * 0.2f);
            for (int i = 0; i < 12; i++)
            {
                m_Effects.AddPit(new Vector2(i * 1.5f, 0f), 1f, 0.5f, 0.4f, m_Time);
                m_Effects.Flash(Vector2.zero, 1f, m_Time);
            }

            Run(1f);
            float time = m_Time;
            Assert.That(() =>
            {
                time += k_Frame;
                m_Effects.AddPit(Vector2.zero, 1f, 2.5f, 0.4f, time);
                m_Effects.Flash(Vector2.zero, 1f, time);
                m_Effects.Tick(m_Enemies, time);
            }, Is.Not.AllocatingGCMemory());
        }
    }
}
