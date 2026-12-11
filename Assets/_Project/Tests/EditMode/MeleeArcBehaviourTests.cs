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
    /// <summary>The warrior's melee arc basic attack and the skill tick (TECHNICAL_DESIGN.md, Sections 7.6 and 9.1).</summary>
    public sealed class MeleeArcBehaviourTests
    {
        private const float k_Frame = 1f / 60f;

        private GameObject m_Root;
        private EnemySystem m_Enemies;
        private TestStillBehaviour m_EnemyBehaviour;
        private EnemyDefinition m_EnemyDefinition;
        private MeleeArcBehaviour m_Arc;
        private SkillDefinition m_Skill;
        private SkillSystem m_Skills;
        private SkillInstance m_Instance;
        private readonly List<(Vector2 direction, float reach, float angle, float duration)> m_Swings =
            new List<(Vector2, float, float, float)>();

        [SetUp]
        public void SetUp()
        {
            m_Swings.Clear();
            m_Root = new GameObject("Test Root");
            var prefab = new GameObject("Enemy Prefab").AddComponent<Enemy>();
            prefab.transform.SetParent(m_Root.transform, false);
            m_Enemies = new EnemySystem(prefab, m_Root.transform);

            m_EnemyBehaviour = ScriptableObject.CreateInstance<TestStillBehaviour>();
            m_EnemyDefinition = ScriptableObject.CreateInstance<EnemyDefinition>();
            var enemy = new SerializedObject(m_EnemyDefinition);
            enemy.FindProperty("m_MaxHealth").floatValue = 10f;
            enemy.FindProperty("m_Behaviour").objectReferenceValue = m_EnemyBehaviour;
            enemy.ApplyModifiedPropertiesWithoutUndo();

            m_Arc = CreateLevelOneArc();
            m_Skill = CreateSkill(m_Arc);
            m_Skills = new SkillSystem();
            m_Instance = m_Skills.Add(m_Skill);
            m_Instance.Activated += (direction, reach, angle, duration) => m_Swings.Add((direction, reach, angle, duration));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Root);
            Object.DestroyImmediate(m_EnemyDefinition);
            Object.DestroyImmediate(m_EnemyBehaviour);
            Object.DestroyImmediate(m_Skill);
            Object.DestroyImmediate(m_Arc);
        }

        /// <summary>A melee arc whose Level 1 is the prototype's 10 damage, 1.2 s, reach 2, 120°, active 0.25 s.</summary>
        internal static MeleeArcBehaviour CreateLevelOneArc()
        {
            var arc = ScriptableObject.CreateInstance<MeleeArcBehaviour>();
            var serialized = new SerializedObject(arc);
            serialized.FindProperty("m_ActiveSeconds").floatValue = 0.25f;
            SerializedProperty levels = serialized.FindProperty("m_Levels");
            levels.arraySize = 5;
            for (int i = 0; i < 5; i++)
            {
                SerializedProperty level = levels.GetArrayElementAtIndex(i);
                level.FindPropertyRelative("Damage").floatValue = 10f + i;
                level.FindPropertyRelative("Cooldown").floatValue = 1.2f;
                level.FindPropertyRelative("Reach").floatValue = 2f;
                level.FindPropertyRelative("AngleDegrees").floatValue = 120f;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return arc;
        }

        internal static SkillDefinition CreateSkill(SkillBehaviour behaviour)
        {
            var skill = ScriptableObject.CreateInstance<SkillDefinition>();
            var serialized = new SerializedObject(skill);
            serialized.FindProperty("m_Id").stringValue = "basic_attack";
            serialized.FindProperty("m_Behaviour").objectReferenceValue = behaviour;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return skill;
        }

        private Enemy Spawn(float x, float y) => m_Enemies.Spawn(m_EnemyDefinition, new Vector2(x, y));

        private void Tick(float runTime, Vector2 facing, float deltaTime = k_Frame, Vector2 playerPosition = default)
        {
            m_Skills.Tick(new SkillTickContext(playerPosition, facing, m_Enemies, runTime), deltaTime);
        }

        [Test]
        public void HitsEnemiesInsideTheArcOnly()
        {
            Enemy front = Spawn(1f, 0f);
            Enemy frontSide = Spawn(1.5f, 0.5f);
            Enemy behind = Spawn(-1f, 0f);
            Enemy above = Spawn(0f, 1.5f);
            Enemy beyond = Spawn(2.5f, 0f);

            Tick(0f, Vector2.right);

            Assert.That(front.IsDead, Is.True);
            Assert.That(frontSide.IsDead, Is.True);
            Assert.That(behind.CurrentHealth, Is.EqualTo(10f));
            Assert.That(above.CurrentHealth, Is.EqualTo(10f));
            Assert.That(beyond.CurrentHealth, Is.EqualTo(10f));
        }

        [Test]
        public void SwingsTowardTheFacingDirection()
        {
            Enemy up = Spawn(0f, 1f);
            Enemy right = Spawn(1f, 0f);

            Tick(0f, Vector2.up);

            Assert.That(up.IsDead, Is.True);
            Assert.That(right.CurrentHealth, Is.EqualTo(10f));
        }

        [Test]
        public void FirstSwingHappensAtRunStart()
        {
            Tick(0f, Vector2.right);

            Assert.That(m_Swings.Count, Is.EqualTo(1));
            Assert.That(m_Swings[0].direction, Is.EqualTo(Vector2.right));
            Assert.That(m_Swings[0].reach, Is.EqualTo(2f));
            Assert.That(m_Swings[0].angle, Is.EqualTo(120f));
            Assert.That(m_Swings[0].duration, Is.EqualTo(0.25f));
        }

        [Test]
        public void EnemyEnteringDuringTheActiveWindowIsHit()
        {
            Tick(0f, Vector2.right);
            Enemy late = Spawn(1f, 0f);

            Tick(0.2f, Vector2.right);

            Assert.That(late.IsDead, Is.True);
        }

        [Test]
        public void EnemyEnteringAfterTheActiveWindowIsNotHit()
        {
            Tick(0f, Vector2.right);
            Enemy late = Spawn(1f, 0f);

            Tick(0.26f, Vector2.right);

            Assert.That(late.CurrentHealth, Is.EqualTo(10f));
        }

        [Test]
        public void EachEnemyIsHitOncePerSwing()
        {
            var serialized = new SerializedObject(m_EnemyDefinition);
            serialized.FindProperty("m_MaxHealth").floatValue = 30f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Enemy tough = Spawn(1f, 0f);

            Tick(0f, Vector2.right);
            Tick(0.05f, Vector2.right);
            Tick(0.2f, Vector2.right);
            Assert.That(tough.CurrentHealth, Is.EqualTo(20f));

            Tick(1.2f, Vector2.right);
            Assert.That(tough.CurrentHealth, Is.EqualTo(10f));
        }

        [Test]
        public void DirectionIsLockedAtSwingStart()
        {
            Tick(0f, Vector2.right);
            Enemy up = Spawn(0f, 1f);
            Enemy right = Spawn(1f, 0f);

            Tick(0.1f, Vector2.up); // the player turned during the swing

            Assert.That(up.CurrentHealth, Is.EqualTo(10f));
            Assert.That(right.IsDead, Is.True);
        }

        [Test]
        public void ArcFollowsThePlayerPosition()
        {
            Tick(0f, Vector2.right);
            Enemy ahead = Spawn(6f, 0f);
            Enemy leftBehind = Spawn(1f, 0f);

            Tick(0.1f, Vector2.right, playerPosition: new Vector2(5f, 0f));

            Assert.That(ahead.IsDead, Is.True);
            Assert.That(leftBehind.CurrentHealth, Is.EqualTo(10f));
        }

        [Test]
        public void RespectsItsCooldown()
        {
            Tick(0f, Vector2.right);
            Tick(1.19f, Vector2.right);
            Assert.That(m_Swings.Count, Is.EqualTo(1));

            Tick(1.2f, Vector2.right);
            Assert.That(m_Swings.Count, Is.EqualTo(2));
        }

        [Test]
        public void AtMostOneSwingPerTick()
        {
            Tick(0f, Vector2.right);
            Tick(5f, Vector2.right, deltaTime: 5f);
            Assert.That(m_Swings.Count, Is.EqualTo(2));

            Tick(6.19f, Vector2.right);
            Assert.That(m_Swings.Count, Is.EqualTo(2));

            Tick(6.2f, Vector2.right);
            Assert.That(m_Swings.Count, Is.EqualTo(3));
        }

        [Test]
        public void SwingsWithNoEnemyInside()
        {
            Tick(0f, Vector2.right);

            Assert.That(m_Swings.Count, Is.EqualTo(1));
        }

        [Test]
        public void ComparingLevelsDoesNotAllocate()
        {
            // The developer panel compares the shown level every frame.
            MeleeArcBehaviour.Level first = m_Arc.GetLevel(1);
            MeleeArcBehaviour.Level second = m_Arc.GetLevel(1);

            TestDelegate compare = () => first.Equals(second);
            compare(); // first call JIT-compiles; measure the steady state
            Assert.That(compare, Is.Not.AllocatingGCMemory());
            Assert.That(first.Equals(second), Is.True);
            Assert.That(first.Equals(m_Arc.GetLevel(2)), Is.False);
        }

        [Test]
        public void AppliesTheDamageMultiplier()
        {
            var serialized = new SerializedObject(m_EnemyDefinition);
            serialized.FindProperty("m_MaxHealth").floatValue = 30f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Enemy target = Spawn(1f, 0f);

            m_Skills.Tick(new SkillTickContext(Vector2.zero, Vector2.right, m_Enemies, 0f, 1.5f), k_Frame);

            Assert.That(target.CurrentHealth, Is.EqualTo(15f).Within(1e-4f)); // level 1 damage 10 × 1.5
        }

        [Test]
        public void UsesTheSkillLevel()
        {
            m_Instance.Level = 3; // the test table gives level 3 damage 12
            var serialized = new SerializedObject(m_EnemyDefinition);
            serialized.FindProperty("m_MaxHealth").floatValue = 30f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Enemy target = Spawn(1f, 0f);

            Tick(0f, Vector2.right);

            Assert.That(target.CurrentHealth, Is.EqualTo(18f).Within(1e-4f));
        }

        [Test]
        public void GetLevelClampsToTheTable()
        {
            Assert.That(m_Arc.GetLevel(0).Damage, Is.EqualTo(10f));
            Assert.That(m_Arc.GetLevel(9).Damage, Is.EqualTo(14f));
        }
    
        [Test]
        public void MeleeArcFollowsCooldownAndArea()
        {
            Enemy far = Spawn(2.8f, 0f); // beyond reach 2, inside reach 2 × 1.5

            m_Skills.Tick(new SkillTickContext(Vector2.zero, Vector2.right, m_Enemies, 0f, cooldownMultiplier: 0.5f, areaMultiplier: 1.5f), k_Frame);
            Assert.That(far.CurrentHealth, Is.LessThan(10f));
            Assert.That(m_Swings[0].reach, Is.EqualTo(3f).Within(1e-5f));

            m_Skills.Tick(new SkillTickContext(Vector2.zero, Vector2.right, m_Enemies, 0.59f, cooldownMultiplier: 0.5f, areaMultiplier: 1.5f), k_Frame);
            Assert.That(m_Swings.Count, Is.EqualTo(1));
            m_Skills.Tick(new SkillTickContext(Vector2.zero, Vector2.right, m_Enemies, 0.6f, cooldownMultiplier: 0.5f, areaMultiplier: 1.5f), k_Frame);
            Assert.That(m_Swings.Count, Is.EqualTo(2)); // cooldown 1.2 × 0.5
        }

        [Test]
        public void DescribeLevelIgnoresTheMultipliers()
        {
            var lines = new List<StatLine>();
            m_Skills.Tick(new SkillTickContext(Vector2.zero, Vector2.right, m_Enemies, 0f, cooldownMultiplier: 0.5f, areaMultiplier: 1.5f), k_Frame);
            m_Arc.DescribeLevel(1, lines);

            Assert.That(lines[1], Is.EqualTo(new StatLine("stat.cooldown", "1.2 s")));
            Assert.That(lines[2], Is.EqualTo(new StatLine("stat.reach", "2")));
        }
    
        private static MeleeArcBehaviour CreateWaveArc()
        {
            MeleeArcBehaviour arc = CreateLevelOneArc();
            var serialized = new SerializedObject(arc);
            serialized.FindProperty("m_WaveDamage").floatValue = 12f;
            serialized.FindProperty("m_WaveSpeed").floatValue = 12f;
            serialized.FindProperty("m_WaveRadius").floatValue = 0.6f;
            serialized.FindProperty("m_WaveRange").floatValue = 8f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return arc;
        }

        private ProjectileSystem CreateProjectiles()
        {
            var prefab = new GameObject("Projectile Prefab").AddComponent<Projectile>();
            prefab.transform.SetParent(m_Root.transform, false);
            return new ProjectileSystem(prefab, m_Root.transform, new System.Random(1));
        }

        private SkillSystem WaveSkill(out MeleeArcBehaviour arc, out SkillDefinition skill)
        {
            arc = CreateWaveArc();
            skill = CreateSkill(arc);
            var skills = new SkillSystem();
            skills.Add(skill);
            return skills;
        }

        [Test]
        public void SwingLaunchesAWave()
        {
            ProjectileSystem projectiles = CreateProjectiles();
            SkillSystem skills = WaveSkill(out MeleeArcBehaviour arc, out SkillDefinition skill);
            try
            {
                skills.Tick(new SkillTickContext(Vector2.zero, Vector2.right, m_Enemies, 0f, 1.5f, projectiles, null, 1f, 1.5f), k_Frame);

                Assert.That(projectiles.ActiveCount, Is.EqualTo(1));
                ProjectileSpec wave = projectiles.ActiveProjectiles[0].Spec;
                Assert.That(wave.Damage, Is.EqualTo(18f).Within(1e-4f));
                Assert.That(wave.Radius, Is.EqualTo(0.9f).Within(1e-5f));
                Assert.That(wave.Range, Is.EqualTo(8f));
                Assert.That(wave.MaxHits, Is.EqualTo(int.MaxValue));
                Assert.That(wave.Velocity, Is.EqualTo(new Vector2(12f, 0f)));
            }
            finally
            {
                Object.DestroyImmediate(skill);
                Object.DestroyImmediate(arc);
            }
        }

        [Test]
        public void WaveHitsEveryEnemyOnItsPathOnce()
        {
            var serialized = new SerializedObject(m_EnemyDefinition);
            serialized.FindProperty("m_MaxHealth").floatValue = 30f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var line = new List<Enemy>();
            for (int x = 3; x <= 7; x++)
                line.Add(Spawn(x, 0f));
            Enemy far = Spawn(9.5f, 0f);

            ProjectileSystem projectiles = CreateProjectiles();
            SkillSystem skills = WaveSkill(out MeleeArcBehaviour arc, out SkillDefinition skill);
            try
            {
                skills.Tick(new SkillTickContext(Vector2.zero, Vector2.right, m_Enemies, 0f, 1f, projectiles), k_Frame);
                for (int i = 1; i <= 120; i++)
                    projectiles.Tick(m_Enemies, i * k_Frame, k_Frame);

                foreach (Enemy enemy in line)
                    Assert.That(enemy.CurrentHealth, Is.EqualTo(18f).Within(1e-4f));
                Assert.That(far.CurrentHealth, Is.EqualTo(30f));
            }
            finally
            {
                Object.DestroyImmediate(skill);
                Object.DestroyImmediate(arc);
            }
        }

        [Test]
        public void NoWaveWithoutWaveDamage()
        {
            ProjectileSystem projectiles = CreateProjectiles();
            m_Skills.Tick(new SkillTickContext(Vector2.zero, Vector2.right, m_Enemies, 0f, 1f, projectiles), k_Frame);

            Assert.That(projectiles.ActiveCount, Is.Zero);
        }

        [Test]
        public void BladeWaveDescribesItsWave()
        {
            MeleeArcBehaviour arc = CreateWaveArc();
            try
            {
                var lines = new List<StatLine>();
                arc.DescribeLevel(1, lines);
                Assert.That(lines, Does.Contain(new StatLine("stat.wave", "12")));
            }
            finally
            {
                Object.DestroyImmediate(arc);
            }
        }
    }
}
