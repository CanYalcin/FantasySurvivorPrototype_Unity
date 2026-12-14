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
    /// <summary>Orbiting Blades: hits, the on/off cycle and scaling (TECHNICAL_DESIGN.md, Section 7.6; phase 3b-2 design, Section 7.3).</summary>
    public sealed class OrbitingBladesTests
    {
        private const float k_Step = 0.05f;

        private GameObject m_Root;
        private EnemySystem m_Enemies;
        private TestStillBehaviour m_EnemyBehaviour;
        private EnemyDefinition m_EnemyDefinition;
        private OrbitingBladesBehaviour m_Blades;
        private SkillDefinition m_Skill;
        private SkillInstance m_Instance;
        private SkillSystem m_Skills;
        private float m_Might, m_Cooldown, m_Area;

        [SetUp]
        public void SetUp()
        {
            m_Root = new GameObject("Test Root");
            var enemyPrefab = new GameObject("Enemy Prefab").AddComponent<Enemy>();
            enemyPrefab.transform.SetParent(m_Root.transform, false);
            m_Enemies = new EnemySystem(enemyPrefab, m_Root.transform);

            m_EnemyBehaviour = ScriptableObject.CreateInstance<TestStillBehaviour>();
            m_EnemyDefinition = ScriptableObject.CreateInstance<EnemyDefinition>();
            var serialized = new SerializedObject(m_EnemyDefinition);
            serialized.FindProperty("m_MaxHealth").floatValue = 100f;
            serialized.FindProperty("m_CollisionRadius").floatValue = 0.4f;
            serialized.FindProperty("m_Behaviour").objectReferenceValue = m_EnemyBehaviour;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            m_Blades = ScriptableObject.CreateInstance<OrbitingBladesBehaviour>();
            m_Skill = MeleeArcBehaviourTests.CreateSkill(m_Blades);
            m_Skills = new SkillSystem();
            m_Instance = m_Skills.Add(m_Skill);
            m_Might = m_Cooldown = m_Area = 1f;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Root);
            Object.DestroyImmediate(m_EnemyDefinition);
            Object.DestroyImmediate(m_EnemyBehaviour);
            Object.DestroyImmediate(m_Skill);
            Object.DestroyImmediate(m_Blades);
        }

        private Enemy Spawn(float x, float y = 0f) => m_Enemies.Spawn(m_EnemyDefinition, new Vector2(x, y));

        private void Tick(float runTime, float deltaTime = k_Step)
        {
            m_Skills.Tick(new SkillTickContext(Vector2.zero, Vector2.right, m_Enemies, runTime, m_Might,
                cooldownMultiplier: m_Cooldown, areaMultiplier: m_Area), deltaTime);
        }

        // Ticks every step from (from, to], optionally keeping an enemy on blade 0 before each tick.
        private void TickRange(float from, float to, Enemy rider = null)
        {
            for (int i = Mathf.RoundToInt(from / k_Step) + 1; i <= Mathf.RoundToInt(to / k_Step); i++)
            {
                if (rider != null)
                    rider.Position = Blade(0);
                Tick(i * k_Step);
            }
        }

        private OrbitingBladesBehaviour.BladeSnapshot Snapshot => m_Blades.Snapshot(m_Instance);

        private Vector2 Blade(int index)
        {
            OrbitingBladesBehaviour.BladeSnapshot s = Snapshot;
            float angle = s.AngleRadians + index * 2f * Mathf.PI / s.Count;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * s.Radius;
        }

        [Test]
        public void BladeHitsAnEnemyOncePerHalfSecond()
        {
            Enemy rider = Spawn(10f);
            Tick(0f);

            TickRange(0f, 0.6f, rider);
            Assert.That(rider.CurrentHealth, Is.EqualTo(88f).Within(1e-4f)); // two hits of 6
        }

        [Test]
        public void NoHitsWhileInactive()
        {
            Enemy rider = Spawn(10f);
            Tick(0f);
            TickRange(0f, 3f);

            TickRange(3f, 4.9f, rider);
            Assert.That(Snapshot.Active, Is.False);
            Assert.That(rider.CurrentHealth, Is.EqualTo(100f));
        }

        private bool ActiveAt(float time)
        {
            TickRange(m_LastTime, time);
            m_LastTime = time;
            return Snapshot.Active;
        }

        private float m_LastTime;

        [Test]
        public void PhasesFollowTheTable()
        {
            Tick(0f);
            Assert.That(ActiveAt(2.9f), Is.True);
            Assert.That(ActiveAt(3.1f), Is.False);
            Assert.That(ActiveAt(4.9f), Is.False);
            Assert.That(ActiveAt(5.1f), Is.True);
        }

        [Test]
        public void LevelThreePhasesFollowTheTable()
        {
            m_Instance.Level = 3;
            Tick(0f);
            Assert.That(ActiveAt(3.9f), Is.True);
            Assert.That(ActiveAt(4.1f), Is.False);
            Assert.That(ActiveAt(4.9f), Is.False);
            Assert.That(ActiveAt(5.1f), Is.True);
        }

        [Test]
        public void HasteShortensTheInactiveTime()
        {
            m_Cooldown = 0.5f;
            Tick(0f);
            Assert.That(ActiveAt(3.9f), Is.False);
            Assert.That(ActiveAt(4.1f), Is.True);
        }

        [Test]
        public void LevelFiveIsAlwaysActive()
        {
            m_Instance.Level = 5;
            Tick(0f);
            Assert.That(ActiveAt(3.5f), Is.True);
            Assert.That(ActiveAt(10f), Is.True);
            Assert.That(ActiveAt(30f), Is.True);
        }

        [Test]
        public void LevelChangeKeepsTheCurrentPhase()
        {
            Tick(0f);
            TickRange(0f, 1f);
            m_LastTime = 1f;
            m_Instance.Level = 3;
            Tick(1.01f);
            Assert.That(Snapshot.Count, Is.EqualTo(3));

            Assert.That(ActiveAt(2.9f), Is.True);
            Assert.That(ActiveAt(3.1f), Is.False);
            Assert.That(ActiveAt(3.9f), Is.False);
            Assert.That(ActiveAt(4.1f), Is.True);
            Assert.That(ActiveAt(7.9f), Is.True);
            Assert.That(ActiveAt(8.1f), Is.False);
        }

        [Test]
        public void BladeCountAndRadiusFollowLevelAndExpanse()
        {
            m_Instance.Level = 4;
            m_Area = 1.5f;
            Tick(0f);

            Assert.That(Snapshot.Count, Is.EqualTo(4));
            Assert.That(Snapshot.Radius, Is.EqualTo(1.8f).Within(1e-5f));
            Assert.That(Snapshot.BladeRadius, Is.EqualTo(0.75f).Within(1e-5f));
        }

        [Test]
        public void BladesReachEnemiesStoppedAgainstThePlayer()
        {
            // Chasers stop 1 unit from the player's centre; the blades must reach them, with Expanse at level 5 too.
            Enemy hugging = Spawn(1f);
            m_Instance.Level = 5;
            m_Area = 1.4f;
            Tick(0f);
            TickRange(0f, 1f);

            Assert.That(hugging.CurrentHealth, Is.LessThan(100f));
        }

        // Expanse at level 5 times the permanent Area upgrade at its maximum (phase 5b): 1.4 × 1.15.
        [TestCase(1, 0.35f)]
        [TestCase(1, 0.4f)]
        [TestCase(5, 0.35f)]
        [TestCase(5, 0.4f)]
        public void BladesReachRunnersAndChasersAtTheLargestArea(int level, float collisionRadius)
        {
            TestAttack.Set(m_EnemyDefinition, ("m_CollisionRadius", collisionRadius));
            Enemy hugging = Spawn(1f);
            m_Instance.Level = level;
            m_Area = 1.61f;
            Tick(0f);
            TickRange(0f, 2f);

            Assert.That(hugging.CurrentHealth, Is.LessThan(100f));
        }

        [Test]
        public void LevelFiveGrowsOrbitAndBladesTogether()
        {
            m_Instance.Level = 5;
            Tick(0f);
            Assert.That(Snapshot.Radius, Is.EqualTo(1.6f).Within(1e-5f));
            Assert.That(Snapshot.BladeRadius, Is.EqualTo(0.8f).Within(1e-5f));

            // The outer edge now reaches 1.6 + 0.8 + 0.4; level 4 stops at 1.2 + 0.5 + 0.4.
            Enemy far = Spawn(2.6f);
            TickRange(0f, 1f);
            Assert.That(far.CurrentHealth, Is.LessThan(100f));
        }

        [Test]
        public void LevelFourDoesNotReachThatFar()
        {
            m_Instance.Level = 4;
            Enemy far = Spawn(2.6f);
            Tick(0f);
            TickRange(0f, 1f);

            Assert.That(far.CurrentHealth, Is.EqualTo(100f));
        }

        [Test]
        public void BladesIgnoreDeadEnemies()
        {
            Enemy dead = Spawn(10f);
            m_Enemies.ApplyDamage(dead, 100f, 0f);
            Enemy rider = Spawn(10f, 5f);
            Tick(0f);

            dead.Position = Blade(0);
            rider.Position = Blade(0);
            Tick(k_Step);
            Assert.That(rider.CurrentHealth, Is.EqualTo(94f).Within(1e-4f));
        }

        [Test]
        public void BladesScaleDamageWithMight()
        {
            m_Might = 1.5f;
            Enemy rider = Spawn(10f);
            Tick(0f);

            TickRange(0f, k_Step, rider);
            Assert.That(rider.CurrentHealth, Is.EqualTo(91f).Within(1e-4f));
        }

        [Test]
        public void BladesDescribeLevels()
        {
            var lines = new List<StatLine>();
            m_Blades.DescribeLevel(1, lines);
            Assert.That(lines, Is.EqualTo(new[]
            {
                new StatLine("stat.damage", "6"), new StatLine("stat.blades", "2"), new StatLine("stat.radius", "1.2"),
                new StatLine("stat.active", "3 s / 2 s"),
            }));

            m_Blades.DescribeLevel(5, lines);
            Assert.That(lines[3], Is.EqualTo(new StatLine("stat.always_active", string.Empty)));
            Assert.That(lines[2], Is.EqualTo(new StatLine("stat.radius", "1.6")));
        }

        [Test]
        public void BladeTickAllocatesNothingOnceWarm()
        {
            m_Instance.Level = 5;
            for (int i = 0; i < 20; i++)
                Spawn(Mathf.Cos(i) * 1.8f, Mathf.Sin(i) * 1.8f);
            Tick(0f);
            TickRange(0f, 1f);

            float time = 1f;
            Assert.That(() =>
            {
                time += k_Step;
                Tick(time);
            }, Is.Not.AllocatingGCMemory());
        }
    
        // Turns m_Blades into a one-level Blade Halo; the outer ring's orbit and speed are test parameters.
        private void MakeHalo(float outerRadius = 3f, float outerSpeed = -200f)
        {
            var serialized = new SerializedObject(m_Blades);
            SerializedProperty levels = serialized.FindProperty("m_Levels");
            levels.arraySize = 1;
            SerializedProperty level = levels.GetArrayElementAtIndex(0);
            level.FindPropertyRelative("Damage").floatValue = 10f;
            level.FindPropertyRelative("Blades").intValue = 4;
            level.FindPropertyRelative("ActiveSeconds").floatValue = 4f;
            level.FindPropertyRelative("InactiveSeconds").floatValue = 0f;
            level.FindPropertyRelative("Radius").floatValue = 1.8f;
            level.FindPropertyRelative("BladeRadius").floatValue = 0.85f;
            level.FindPropertyRelative("DegreesPerSecond").floatValue = 240f;
            serialized.FindProperty("m_OuterBlades").intValue = 4;
            serialized.FindProperty("m_OuterDamage").floatValue = 12f;
            serialized.FindProperty("m_OuterRadius").floatValue = outerRadius;
            serialized.FindProperty("m_OuterBladeRadius").floatValue = 0.6f;
            serialized.FindProperty("m_OuterDegreesPerSecond").floatValue = outerSpeed;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            m_Instance.Level = 6;
        }

        private Vector2 OuterBlade(int index)
        {
            OrbitingBladesBehaviour.BladeSnapshot s = Snapshot;
            float angle = s.OuterAngleRadians + index * 2f * Mathf.PI / s.OuterCount;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * s.OuterRadius;
        }

        [Test]
        public void OuterRingSitsAtItsOrbitAndTurnsTheOtherWay()
        {
            MakeHalo();
            Tick(0f);
            float inner = Snapshot.AngleRadians * Mathf.Rad2Deg, outer = Snapshot.OuterAngleRadians * Mathf.Rad2Deg;
            Tick(k_Step);

            Assert.That(Snapshot.OuterCount, Is.EqualTo(4));
            Assert.That(Snapshot.OuterRadius, Is.EqualTo(3f).Within(1e-5f));
            Assert.That(Snapshot.OuterBladeRadius, Is.EqualTo(0.6f).Within(1e-5f));
            Assert.That(Mathf.DeltaAngle(inner, Snapshot.AngleRadians * Mathf.Rad2Deg), Is.EqualTo(12f).Within(1e-3f));
            Assert.That(Mathf.DeltaAngle(outer, Snapshot.OuterAngleRadians * Mathf.Rad2Deg), Is.EqualTo(-10f).Within(1e-3f));
        }

        [Test]
        public void OuterRingHitsForItsDamage()
        {
            MakeHalo(outerRadius: 5f); // far outside the inner ring's reach, so only the outer ring can touch
            Enemy rider = Spawn(20f);
            Tick(0f);

            rider.Position = OuterBlade(0);
            Tick(k_Step);
            Assert.That(rider.CurrentHealth, Is.EqualTo(88f).Within(1e-4f));
        }

        [Test]
        public void EnemyOnBothRingsIsHitOncePerInterval()
        {
            MakeHalo(outerRadius: 1.8f, outerSpeed: 240f); // the rings coincide, so every blade overlaps one of the other ring
            Enemy rider = Spawn(20f);
            Tick(0f);

            TickRange(0f, 0.4f, rider);
            Assert.That(rider.CurrentHealth, Is.EqualTo(90f).Within(1e-4f)); // one hit, for the inner ring's 10
        }

        [Test]
        public void BaseOrbitingBladesHaveNoOuterRing()
        {
            Tick(0f);

            Assert.That(Snapshot.OuterCount, Is.Zero);
        }
    }
}
