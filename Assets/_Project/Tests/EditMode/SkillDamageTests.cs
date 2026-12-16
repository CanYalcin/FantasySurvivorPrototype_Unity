using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>Every hit of the shipped skills is written to its skill (TECHNICAL_DESIGN.md, Section 7.6).</summary>
    public sealed class SkillDamageTests
    {
        private const float k_Step = 0.02f;

        private readonly List<Object> m_Created = new List<Object>();
        private GameObject m_Root;
        private PlayerHealth m_Player;
        private EnemySystem m_Enemies;
        private ProjectileSystem m_Projectiles;
        private SkillSystem m_Skills;
        private float m_Time;

        [SetUp]
        public void SetUp()
        {
            m_Root = new GameObject("Test Root");
            m_Player = Prefab<PlayerHealth>();
            m_Enemies = new EnemySystem(Prefab<Enemy>(), m_Root.transform);
            m_Projectiles = new ProjectileSystem(Prefab<Projectile>(), m_Root.transform, new System.Random(1));
            m_Skills = new SkillSystem();
            m_Time = 0f;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Root);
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

        private SkillInstance Add(string skill, int level = 5)
        {
            SkillInstance instance = m_Skills.Add(AssetDatabase.LoadAssetAtPath<SkillDefinition>($"Assets/_Project/Content/Skills/{skill}.asset"));
            instance.Level = level;
            return instance;
        }

        private Enemy Spawn(float x, float y = 0f, float health = 100000f)
        {
            var behaviour = ScriptableObject.CreateInstance<TestStillBehaviour>();
            var definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            m_Created.Add(behaviour);
            m_Created.Add(definition);
            TestAttack.Set(definition, ("m_MaxHealth", health), ("m_CollisionRadius", 0.4f), ("m_Behaviour", behaviour), ("m_ContactRange", 0f));
            return m_Enemies.Spawn(definition, new Vector2(x, y));
        }

        private void Run(float seconds)
        {
            for (int i = Mathf.RoundToInt(seconds / k_Step); i > 0; i--)
            {
                m_Time += k_Step;
                m_Enemies.Tick(new EnemyTickContext(new Vector2(0f, -50f), m_Enemies.ActiveEnemies, m_Player, m_Time), k_Step);
                m_Skills.Tick(new SkillTickContext(Vector2.zero, Vector2.right, m_Enemies, m_Time, 1f, m_Projectiles, new System.Random(1)), k_Step);
                m_Projectiles.Tick(m_Enemies, m_Time, k_Step, Vector2.zero);
            }
        }

        // Fireball at level 5 also explodes and burns.
        [TestCase("BasicAttack")]
        [TestCase("Fireball")]
        [TestCase("IcicleShard")]
        [TestCase("GaleBlade")]
        [TestCase("Tremor")]
        [TestCase("OrbitingBlades")]
        public void ASkillsDamageIsTheHealthItTook(string skill)
        {
            SkillInstance instance = Add(skill);
            Enemy[] enemies = { Spawn(1.2f), Spawn(1.9f, 0.4f), Spawn(2.4f, -0.3f) };

            Run(8f);

            float lost = enemies.Sum(e => 100000f - e.CurrentHealth);
            Assert.That(lost, Is.GreaterThan(0f));
            Assert.That(instance.Record.Damage, Is.EqualTo(lost).Within(lost * 1e-3f));
        }

        [Test]
        public void OverkillDoesNotCount()
        {
            SkillInstance sword = Add("BasicAttack");
            Spawn(1.2f, 0f, 3f);

            Run(0.5f);

            Assert.That(sword.Record.Damage, Is.EqualTo(3f).Within(1e-3f));
        }

        [Test]
        public void AnEvolvedSkillGoesOnWithItsRecord()
        {
            SkillInstance sword = Add("BasicAttack");
            Spawn(1.2f);
            Run(3f);
            double before = sword.Record.Damage;

            SkillInstance evolved = m_Skills.Replace(sword, sword.Definition.EvolvedForm);
            Run(3f);

            Assert.That(evolved.Record, Is.SameAs(sword.Record));
            Assert.That(evolved.Record.Damage, Is.GreaterThan(before));
        }

        [Test]
        public void TheTableHasSharesAndDamagePerSecondSinceTheSkillWasTaken()
        {
            SkillInstance sword = Add("BasicAttack");
            Run(10f);
            m_Time += 60f; // the developer tools' "+1 min" does not count
            SkillInstance tremor = Add("Tremor");
            Run(10f);
            Enemy farAway = Spawn(50f);
            m_Enemies.ApplyDamage(farAway, 300f, m_Time, sword.Record);
            m_Enemies.ApplyDamage(farAway, 700f, m_Time, tremor.Record);

            List<SkillDamage> table = m_Skills.DamageTable();

            Assert.That(table.Select(row => row.Skill.Id), Is.EqualTo(new[] { "tremor", "basic_attack" }));
            Assert.That(table.Select(row => row.Share), Is.EqualTo(new[] { 0.7f, 0.3f }).Within(1e-4f));
            Assert.That(table.Select(row => row.PerSecond), Is.EqualTo(new[] { 70f, 15f }).Within(0.2f));
        }

        [Test]
        public void ARunWithoutDamageHasNoShares()
        {
            Add("BasicAttack");

            SkillDamage row = m_Skills.DamageTable().Single();

            Assert.That((row.Share, row.PerSecond), Is.EqualTo((0f, 0f)));
        }
    }
}
