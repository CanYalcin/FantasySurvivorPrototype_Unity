using System.Collections.Generic;
using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>Fireball, Icicle Shard and Gale Blade (TECHNICAL_DESIGN.md, Section 7.6; phase 3b-1 design, Section 7.3).</summary>
    public sealed class ProjectileSkillTests
    {
        private GameObject m_Root;
        private EnemySystem m_Enemies;
        private ProjectileSystem m_Projectiles;
        private TestStillBehaviour m_EnemyBehaviour;
        private EnemyDefinition m_EnemyDefinition;
        private readonly List<Object> m_Created = new List<Object>();
        private SkillSystem m_Skills;
        private Vector2 m_Facing;
        private float m_Multiplier;
        private float m_CooldownMultiplier;
        private float m_AreaMultiplier;

        [SetUp]
        public void SetUp()
        {
            m_Root = new GameObject("Test Root");
            var enemyPrefab = new GameObject("Enemy Prefab").AddComponent<Enemy>();
            enemyPrefab.transform.SetParent(m_Root.transform, false);
            m_Enemies = new EnemySystem(enemyPrefab, m_Root.transform);
            var projectilePrefab = new GameObject("Projectile Prefab").AddComponent<Projectile>();
            projectilePrefab.transform.SetParent(m_Root.transform, false);
            m_Projectiles = new ProjectileSystem(projectilePrefab, m_Root.transform, new System.Random(1));

            m_EnemyBehaviour = ScriptableObject.CreateInstance<TestStillBehaviour>();
            m_EnemyDefinition = ScriptableObject.CreateInstance<EnemyDefinition>();
            var serialized = new SerializedObject(m_EnemyDefinition);
            serialized.FindProperty("m_MaxHealth").floatValue = 100f;
            serialized.FindProperty("m_Behaviour").objectReferenceValue = m_EnemyBehaviour;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            m_Skills = new SkillSystem();
            m_Facing = Vector2.right;
            m_Multiplier = 1f;
            m_CooldownMultiplier = 1f;
            m_AreaMultiplier = 1f;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Root);
            Object.DestroyImmediate(m_EnemyDefinition);
            Object.DestroyImmediate(m_EnemyBehaviour);
            foreach (Object created in m_Created)
                Object.DestroyImmediate(created);
            m_Created.Clear();
        }

        private SkillInstance Add<T>(int level = 1) where T : SkillTickBehaviour
        {
            var behaviour = ScriptableObject.CreateInstance<T>();
            SkillDefinition skill = MeleeArcBehaviourTests.CreateSkill(behaviour);
            m_Created.Add(behaviour);
            m_Created.Add(skill);
            SkillInstance instance = m_Skills.Add(skill);
            instance.Level = level;
            return instance;
        }

        private Enemy Spawn(float x, float y = 0f) => m_Enemies.Spawn(m_EnemyDefinition, new Vector2(x, y));

        private void Tick(float runTime)
        {
            m_Skills.Tick(new SkillTickContext(Vector2.zero, m_Facing, m_Enemies, runTime, m_Multiplier, m_Projectiles, new System.Random(1),
                m_CooldownMultiplier, m_AreaMultiplier), 0.1f);
        }

        private ProjectileSpec Shot(int index) => m_Projectiles.ActiveProjectiles[index].Spec;

        private static Vector2 Direction(ProjectileSpec spec) => spec.Velocity.normalized;

        [Test]
        public void FireballTargetsTheNearestEnemyInRange()
        {
            Add<FireballBehaviour>();
            Spawn(0f, 6f);
            Spawn(3f, 0f);

            Tick(0f);
            Assert.That(m_Projectiles.ActiveCount, Is.EqualTo(1));
            Assert.That(Direction(Shot(0)).x, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(Shot(0).Velocity.magnitude, Is.EqualTo(9f).Within(1e-4f));
            Assert.That(Shot(0).Range, Is.EqualTo(10f));
            Assert.That(Shot(0).MaxHits, Is.EqualTo(1));
        }

        [Test]
        public void FireballHoldsFireWithoutATarget()
        {
            Add<FireballBehaviour>();
            Tick(0f);
            Spawn(9.5f);
            Tick(0.1f);

            Assert.That(m_Projectiles.ActiveCount, Is.Zero);
        }

        [Test]
        public void FiresAsSoonAsATargetAppears()
        {
            Add<FireballBehaviour>();
            Tick(0f);
            Spawn(3f);
            Tick(0.1f);

            Assert.That(m_Projectiles.ActiveCount, Is.EqualTo(1));
        }

        [Test]
        public void RespectsCooldown()
        {
            Add<FireballBehaviour>();
            Spawn(3f);
            Tick(0f);
            Tick(1.3f);
            Assert.That(m_Projectiles.ActiveCount, Is.EqualTo(1));

            Tick(1.4f);
            Assert.That(m_Projectiles.ActiveCount, Is.EqualTo(2));
        }

        [Test]
        public void FireballLevelThreeFiresAtTwoTargets()
        {
            Add<FireballBehaviour>(3);
            Spawn(3f);
            Spawn(0f, 4f);
            Spawn(6f);

            Tick(0f);
            Assert.That(m_Projectiles.ActiveCount, Is.EqualTo(2));
            Assert.That(Direction(Shot(0)).x, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(Direction(Shot(1)).y, Is.EqualTo(1f).Within(1e-4f));
        }

        [Test]
        public void FireballLevelThreeFiresTwiceAtTheSameTargetWhenAlone()
        {
            Add<FireballBehaviour>(3);
            Spawn(0f, 3f);

            Tick(0f);
            Assert.That(m_Projectiles.ActiveCount, Is.EqualTo(2));
            Assert.That(Direction(Shot(0)).y, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(Direction(Shot(1)).y, Is.EqualTo(1f).Within(1e-4f));
        }

        [TestCase(3, new[] { 0f, 90f, 180f })] // each its own, nearest first
        [TestCase(2, new[] { 0f, 90f, 0f })] // too few: the nearest again
        public void ThreeFireballsSpreadOverTheNearestEnemies(int enemies, float[] expectedDegrees)
        {
            SkillInstance fireball = Add<FireballBehaviour>(5);
            var serialized = new SerializedObject(fireball.Definition.Behaviour);
            serialized.FindProperty("m_Levels").GetArrayElementAtIndex(4).FindPropertyRelative("Count").intValue = 3;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Spawn(3f);
            Spawn(0f, 4f);
            if (enemies > 2)
                Spawn(-5f);

            Tick(0f);
            Assert.That(m_Projectiles.ActiveCount, Is.EqualTo(3));
            for (int i = 0; i < 3; i++)
                Assert.That(Vector2.Angle(Vector2.right, Direction(Shot(i))), Is.EqualTo(expectedDegrees[i]).Within(0.1f));
        }

        [Test]
        public void FireballSpecCarriesItsBurn()
        {
            Add<FireballBehaviour>();
            m_Multiplier = 1.5f;
            Spawn(3f);

            Tick(0f);
            Assert.That(Shot(0).BurnChance, Is.EqualTo(0.3f).Within(1e-5f));
            Assert.That(Shot(0).BurnDps, Is.EqualTo(3f).Within(1e-5f));
            Assert.That(Shot(0).BurnDuration, Is.EqualTo(3f));
            Assert.That(Shot(0).ExplosionRadius, Is.Zero);
        }

        [Test]
        public void FireballLevelFiveCarriesTheExplosion()
        {
            Add<FireballBehaviour>(5);
            Spawn(3f);

            Tick(0f);
            Assert.That(Shot(0).ExplosionRadius, Is.EqualTo(0.8f).Within(1e-5f));
            Assert.That(Shot(0).BurnChance, Is.EqualTo(0.45f).Within(1e-5f));
        }

        [Test]
        public void SkillDamageScalesWithMight()
        {
            Add<FireballBehaviour>();
            m_Multiplier = 1.5f;
            Spawn(3f);

            Tick(0f);
            Assert.That(Shot(0).Damage, Is.EqualTo(18f).Within(1e-4f));
        }

        [Test]
        public void IcicleShardPicksDistinctTargets()
        {
            Add<IcicleShardBehaviour>();
            for (int i = 0; i < 5; i++)
            {
                float angle = i * 72f * Mathf.Deg2Rad;
                Spawn(Mathf.Cos(angle) * 3f, Mathf.Sin(angle) * 3f);
            }

            Tick(0f);
            Assert.That(m_Projectiles.ActiveCount, Is.EqualTo(2));
            Assert.That(Vector2.Distance(Direction(Shot(0)), Direction(Shot(1))), Is.GreaterThan(0.1f));
            Assert.That(Shot(0).SlowFactor, Is.EqualTo(0.3f).Within(1e-5f));
            Assert.That(Shot(0).SlowDuration, Is.EqualTo(1.5f).Within(1e-5f));
            Assert.That(Shot(0).Damage, Is.EqualTo(6f));
        }

        [Test]
        public void IcicleShardRepeatsOnlyWhenTooFewTargets()
        {
            Add<IcicleShardBehaviour>(5);
            Spawn(0f, -4f);

            Tick(0f);
            Assert.That(m_Projectiles.ActiveCount, Is.EqualTo(4));
            for (int i = 0; i < 4; i++)
                Assert.That(Direction(Shot(i)).y, Is.EqualTo(-1f).Within(1e-4f));
        }

        [TestCase(1)]
        [TestCase(5)]
        public void IcicleShardHitsOneEnemy(int level)
        {
            Add<IcicleShardBehaviour>(level);
            Spawn(3f);

            Tick(0f);
            Assert.That(Shot(0).MaxHits, Is.EqualTo(1));
        }

        [Test]
        public void IcicleShardHoldsFireWithoutATarget()
        {
            Add<IcicleShardBehaviour>();
            Tick(0f);

            Assert.That(m_Projectiles.ActiveCount, Is.Zero);
        }

        [Test]
        public void GaleBladeAlwaysFiresForwardAndPierces()
        {
            Add<GaleBladeBehaviour>();
            m_Facing = Vector2.up;

            Tick(0f);
            Assert.That(m_Projectiles.ActiveCount, Is.EqualTo(1));
            Assert.That(Direction(Shot(0)).y, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(Shot(0).MaxHits, Is.EqualTo(3));
            Assert.That(Shot(0).Range, Is.EqualTo(8f));
            Assert.That(Shot(0).Growth, Is.EqualTo(0.5f));
            Assert.That(Shot(0).Damage, Is.EqualTo(10f));
        }

        [Test]
        public void GaleBladeLevelFourAddsABackwardBlade()
        {
            Add<GaleBladeBehaviour>(4);

            Tick(0f);
            Assert.That(m_Projectiles.ActiveCount, Is.EqualTo(2));
            Assert.That(Direction(Shot(0)).x, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(Direction(Shot(1)).x, Is.EqualTo(-1f).Within(1e-4f));
        }

        [Test]
        public void DescribesLevels()
        {
            var fireball = ScriptableObject.CreateInstance<FireballBehaviour>();
            var gale = ScriptableObject.CreateInstance<GaleBladeBehaviour>();
            var icicle = ScriptableObject.CreateInstance<IcicleShardBehaviour>();
            m_Created.Add(fireball);
            m_Created.Add(gale);
            m_Created.Add(icicle);
            var lines = new List<StatLine>();

            fireball.DescribeLevel(1, lines);
            Assert.That(lines, Is.EqualTo(new[]
            {
                new StatLine("stat.damage", "12"), new StatLine("stat.cooldown", "1.4 s"), new StatLine("stat.projectiles", "1"),
                new StatLine("stat.burn", "30% (2/s, 3 s)"),
            }));

            fireball.DescribeLevel(5, lines);
            Assert.That(lines.Count, Is.EqualTo(5));
            Assert.That(lines[3], Is.EqualTo(new StatLine("stat.burn", "45% (3/s, 3 s)")));
            Assert.That(lines[4], Is.EqualTo(new StatLine("stat.explosion", "0.8")));

            icicle.DescribeLevel(3, lines);
            Assert.That(lines[3], Is.EqualTo(new StatLine("stat.slow", "40% (2 s)")));

            gale.DescribeLevel(4, lines);
            Assert.That(lines, Is.EqualTo(new[]
            {
                new StatLine("stat.damage", "14"), new StatLine("stat.cooldown", "1.5 s"), new StatLine("stat.pierce", "5"),
                new StatLine("stat.projectiles", "2"), new StatLine("stat.range", "8"),
            }));
        }
    
        [Test]
        public void ProjectileSizeFollowsAreaButRangeDoesNot()
        {
            Add<FireballBehaviour>(5);
            m_AreaMultiplier = 1.5f;
            Spawn(3f);

            Tick(0f);
            Assert.That(Shot(0).Radius, Is.EqualTo(0.45f).Within(1e-5f));
            Assert.That(Shot(0).ExplosionRadius, Is.EqualTo(1.2f).Within(1e-5f));
            Assert.That(Shot(0).Size.x, Is.EqualTo(0.9f).Within(1e-5f));
            Assert.That(Shot(0).Range, Is.EqualTo(10f));
        }

        [Test]
        public void ProjectileCooldownFollowsHaste()
        {
            Add<FireballBehaviour>();
            m_CooldownMultiplier = 0.5f;
            Spawn(3f);

            Tick(0f);
            Tick(0.69f);
            Assert.That(m_Projectiles.ActiveCount, Is.EqualTo(1));
            Tick(0.7f);
            Assert.That(m_Projectiles.ActiveCount, Is.EqualTo(2));
        }
    
        [Test]
        public void TempestFiresFourWays()
        {
            SkillInstance tempest = Add<GaleBladeBehaviour>();
            var serialized = new SerializedObject(tempest.Definition.Behaviour);
            SerializedProperty levels = serialized.FindProperty("m_Levels");
            levels.arraySize = 1;
            SerializedProperty level = levels.GetArrayElementAtIndex(0);
            level.FindPropertyRelative("Damage").floatValue = 22f;
            level.FindPropertyRelative("Cooldown").floatValue = 1.5f;
            level.FindPropertyRelative("Pierce").intValue = 10;
            level.FindPropertyRelative("Directions").intValue = 4;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            tempest.Level = 6;
            m_Facing = Vector2.up;

            Tick(0f);
            Assert.That(m_Projectiles.ActiveCount, Is.EqualTo(4));
            var directions = new List<Vector2>();
            for (int i = 0; i < 4; i++)
            {
                directions.Add(new Vector2(Mathf.Round(Direction(Shot(i)).x), Mathf.Round(Direction(Shot(i)).y)));
                Assert.That(Shot(i).MaxHits, Is.EqualTo(10));
                Assert.That(Shot(i).Damage, Is.EqualTo(22f));
            }

            Assert.That(directions, Is.EquivalentTo(new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right }));
        }
    }
}
