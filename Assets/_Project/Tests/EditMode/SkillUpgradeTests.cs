using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>The permanent skill upgrades on the shipped skills: every effect of the phase 5d table (TECHNICAL_DESIGN.md, Section 7.6).</summary>
    public sealed class SkillUpgradeTests
    {
        private const float k_Step = 0.02f;

        private readonly List<(float time, Vector2 direction, float reach, float angle)> m_Activations = new List<(float, Vector2, float, float)>();
        private GameObject m_Root;
        private EnemySystem m_Enemies;
        private ProjectileSystem m_Projectiles;
        private TestStillBehaviour m_Behaviour;
        private EnemyDefinition m_Definition;
        private SkillSystem m_Skills;
        private SkillInstance m_Skill;
        private float m_Time;
        private float m_Damage, m_Cooldown, m_Area;

        [SetUp]
        public void SetUp()
        {
            m_Root = new GameObject("Test Root");
            m_Enemies = new EnemySystem(Prefab<Enemy>(), m_Root.transform);
            m_Projectiles = new ProjectileSystem(Prefab<Projectile>(), m_Root.transform, new System.Random(1));
            m_Behaviour = ScriptableObject.CreateInstance<TestStillBehaviour>();
            m_Definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            TestAttack.Set(m_Definition, ("m_MaxHealth", 100000f), ("m_CollisionRadius", 0.4f), ("m_Behaviour", m_Behaviour));
            m_Skills = new SkillSystem();
            m_Activations.Clear();
            m_Time = 0f;
            m_Damage = m_Cooldown = m_Area = 1f;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Root);
            Object.DestroyImmediate(m_Definition);
            Object.DestroyImmediate(m_Behaviour);
        }

        private T Prefab<T>() where T : Component
        {
            var component = new GameObject(typeof(T).Name).AddComponent<T>();
            component.transform.SetParent(m_Root.transform, false);
            return component;
        }

        private static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>($"Assets/_Project/Content/{path}.asset");

        /// <summary>Adds the shipped skill with the first <paramref name="bought"/> levels of its shipped upgrade.</summary>
        private void Use(string skill, int level, int bought = 5)
        {
            var catalog = Load<ContentCatalog>("ContentCatalog");
            m_Skills.UpgradesFor = definition =>
            {
                var totals = new UpgradeTotals();
                totals.Add(catalog.Upgrades.Single(u => u.Skill == definition), bought);
                return totals;
            };
            m_Skill = m_Skills.Add(Load<SkillDefinition>("Skills/" + skill));
            m_Skill.Level = level;
            Listen();
        }

        private void Evolve()
        {
            m_Skill = m_Skills.Replace(m_Skill, m_Skill.Definition.EvolvedForm);
            Listen();
        }

        private void Listen() => m_Skill.Activated += (direction, reach, angle, seconds) => m_Activations.Add((m_Time, direction, reach, angle));

        private Enemy Spawn(float x, float y = 0f) => m_Enemies.Spawn(m_Definition, new Vector2(x, y));

        private void Run(float seconds)
        {
            for (int i = Mathf.RoundToInt(seconds / k_Step); i > 0; i--)
            {
                m_Skills.Tick(new SkillTickContext(Vector2.zero, Vector2.right, m_Enemies, m_Time, m_Damage, m_Projectiles, new System.Random(1), m_Cooldown, m_Area), k_Step);
                m_Time += k_Step;
            }
        }

        private static float Lost(Enemy enemy) => 100000f - enemy.CurrentHealth;

        private ProjectileSpec Shot => m_Projectiles.ActiveProjectiles[0].Spec;

        [Test]
        public void TheGroupsMultiply()
        {
            Use("Fireball", 1);
            Spawn(3f);
            m_Damage = 1.8f; // Might and the permanent Damage upgrade, already multiplied

            Run(k_Step);

            Assert.That(Shot.Damage, Is.EqualTo(12f * 1.2f * 1.8f).Within(1e-3f));
        }

        [Test]
        public void Fireball()
        {
            Use("Fireball", 1);
            Spawn(3f);
            Run(k_Step);

            Assert.That(Shot.BurnChance, Is.EqualTo(0.4f).Within(1e-4f));
            Assert.That(Shot.BurnDps, Is.EqualTo(2f * 1.2f * 1.3f).Within(1e-3f));
            Assert.That(Shot.ExplosionRadius, Is.EqualTo(0.4f).Within(1e-4f));
        }

        [Test]
        public void FireballAtLevelFiveExplodesWider()
        {
            Use("Fireball", 5);
            Spawn(3f);
            m_Area = 1.4f;
            Run(k_Step);

            Assert.That(Shot.ExplosionRadius, Is.EqualTo(1.7f * 1.4f).Within(1e-3f));
        }

        [Test]
        public void IcicleShard()
        {
            Use("IcicleShard", 5);
            Spawn(3f);
            m_Area = 1.2f;
            Run(1.6f * 0.9f + 2f * k_Step);

            Assert.That(m_Projectiles.ActiveCount, Is.EqualTo(14)); // two volleys of 5 + 2
            Assert.That(Shot.Damage, Is.EqualTo(16.5f).Within(1e-3f));
            Assert.That(Shot.SlowFactor, Is.EqualTo(0.5f).Within(1e-4f));
            Assert.That(Shot.SlowDuration, Is.EqualTo(2.5f).Within(1e-4f));
            Assert.That(Shot.MaxHits, Is.EqualTo(1));
            Assert.That(Shot.PitRadius, Is.Zero);
        }

        [TestCase(4, 6)]
        [TestCase(5, 8)]
        public void FrostStormLeavesOnePitPerVolley(int bought, int shards)
        {
            Use("IcicleShard", 5, bought);
            Evolve();
            Spawn(3f);
            m_Area = 1.2f;
            Run(k_Step);

            Assert.That(m_Projectiles.ActiveCount, Is.EqualTo(shards));
            Assert.That(Shot.Damage, Is.EqualTo(16.5f).Within(1e-3f));
            Assert.That(Shot.SlowFactor, Is.EqualTo(0.6f).Within(1e-4f));
            Assert.That(Shot.MaxHits, Is.EqualTo(1));
            Projectile pit = m_Projectiles.ActiveProjectiles.Single(p => p.Spec.PitRadius > 0f);
            Assert.That((pit.Spec.PitRadius, pit.Spec.PitSeconds), Is.EqualTo((1.2f, 2.5f)));
        }

        [Test]
        public void FrostStormNamesItsPitsOnTheCard()
        {
            var lines = new List<StatLine>();
            Load<SkillDefinition>("Skills/FrostStorm").Behaviour.DescribeLevel(1, lines);
            Assert.That(lines, Does.Contain(new StatLine("stat.ice_pit", "1 (2.5 s)")));

            Load<SkillDefinition>("Skills/IcicleShard").Behaviour.DescribeLevel(5, lines);
            Assert.That(lines.Any(line => line.LabelKey == "stat.ice_pit"), Is.False);
        }

        [Test]
        public void GaleBladeAndTempest()
        {
            Use("GaleBlade", 1);
            Run(k_Step);
            Assert.That(Shot.Damage, Is.EqualTo(12f).Within(1e-3f));
            Assert.That(Shot.MaxHits, Is.EqualTo(5));
            Assert.That(Shot.Range, Is.EqualTo(9.6f).Within(1e-3f));
            Assert.That(Shot.Returns, Is.True);

            Evolve();
            Run(k_Step);
            ProjectileSpec tempest = m_Projectiles.ActiveProjectiles[1].Spec;
            Assert.That(tempest.Damage, Is.EqualTo(24f).Within(1e-3f));
            Assert.That(tempest.MaxHits, Is.EqualTo(12));
            Assert.That(tempest.Returns, Is.True);
        }

        [Test]
        public void SwordSwing()
        {
            Use("BasicAttack", 1, bought: 4);
            Enemy ahead = Spawn(1.2f);
            Run(1.2f * 0.94f + 2f * k_Step);

            Assert.That(m_Activations.Count, Is.EqualTo(2));
            Assert.That(m_Activations[0].angle, Is.EqualTo(140f));
            Assert.That(Lost(ahead), Is.EqualTo(2f * 12f * 1.18f).Within(1e-2f));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void EveryFourthSwingIsAFullCircle(bool evolved)
        {
            Use("BasicAttack", 5);
            if (evolved)
                Evolve();
            while (m_Activations.Count < 4)
                Run(k_Step);

            Run(k_Step);
            Assert.That(m_Activations.Select(a => a.angle), Is.EqualTo(new[] { 170f, 170f, 170f, 360f }));
            Enemy behindDuringTheCircle = Spawn(evolved ? 1.2f : -1.2f); // Twin Slash's fourth swing faces backward
            Run(k_Step);
            Assert.That(Lost(behindDuringTheCircle), Is.GreaterThan(0f));
            Run(k_Step * 2f);
            while (m_Activations.Count < 8)
                Run(k_Step);
            Assert.That(m_Activations[7].angle, Is.EqualTo(360f));
        }

        [Test]
        public void TheAftershockHitsWiderWithHalfTheDamageAndNoStun()
        {
            Use("Tremor", 1);
            float radius = 2.1f * 1.18f;
            Enemy near = Spawn(1.5f);
            Enemy far = Spawn(radius + 0.4f + 1f);

            Run(0.35f);
            float damage = 8f * 1.22f;
            Assert.That(Lost(near), Is.EqualTo(damage).Within(1e-2f));
            Assert.That(near.IsStunned, Is.True);
            Assert.That(Lost(far), Is.Zero);

            Run(0.5f);
            Assert.That(Lost(near), Is.EqualTo(1.5f * damage).Within(1e-2f));
            Assert.That(Lost(far), Is.EqualTo(0.5f * damage).Within(1e-2f));
            Assert.That(far.IsStunned, Is.False);
            Assert.That(m_Activations[1].reach, Is.EqualTo(radius + 1.5f).Within(1e-3f));

            Run(1f);
            Assert.That(m_Activations.Count, Is.EqualTo(2)); // once per pulse
        }

        [Test]
        public void OrbitingBladesHitSoonerAndAreLarger()
        {
            Use("OrbitingBlades", 5, bought: 4);
            Enemy enemy = Spawn(1.6f);
            Run(10f);

            var blades = (OrbitingBladesBehaviour)m_Skill.Definition.Behaviour;
            Assert.That(blades.Snapshot(m_Skill).BladeRadius, Is.EqualTo(0.8f * 1.12f).Within(1e-4f));

            Assert.That(m_Projectiles.ActiveCount, Is.Zero); // throwing is the fifth level

            var view = new GameObject("Blades").AddComponent<OrbitingBladesView>();
            view.Initialize(m_Skill);
            float diameter = view.Diameter;
            Object.DestroyImmediate(view.gameObject);
            Assert.That(diameter, Is.EqualTo(0.6f * 1.12f).Within(1e-4f)); // the bought size shows
            // One hit per 0.425 s while a blade is always in reach: 23 or 24 in 10 s (20 without the upgrade).
            Assert.That(Lost(enemy) / (9f * 1.22f), Is.InRange(21.5f, 24.5f));
        }

        // Blade Halo throws from its outer ring, the base skill from its only one; the blades themselves stay.
        [TestCase(false, 1.6f, 9f)]
        [TestCase(true, 2.8f, 11f)]
        public void TheOutermostBladesThrowCopiesOutward(bool evolved, float orbit, float damage)
        {
            Use("OrbitingBlades", 5);
            if (evolved)
                Evolve();
            Run(k_Step);

            Assert.That(m_Projectiles.ActiveCount, Is.EqualTo(4));
            foreach (Projectile thrown in m_Projectiles.ActiveProjectiles)
            {
                ProjectileSpec spec = thrown.Spec;
                Assert.That(spec.Position.magnitude, Is.EqualTo(orbit).Within(1e-3f));
                Assert.That(Vector2.Angle(spec.Velocity, spec.Position), Is.LessThan(0.1f));
                Assert.That((spec.Range, spec.MaxHits), Is.EqualTo((6f, 3)));
                Assert.That(spec.Damage, Is.EqualTo(damage * 1.22f).Within(1e-3f));
                Assert.That(spec.Source, Is.SameAs(m_Skill.Record));
                Assert.That(spec.Size.x * spec.Sprite.bounds.size.x, Is.EqualTo(0.6f * 1.12f).Within(1e-3f)); // looks like the blade it left
                Assert.That(spec.Color, Is.EqualTo(Color.white));
            }

            Run(2.9f);
            Assert.That(m_Projectiles.ActiveCount, Is.EqualTo(4));
            Run(0.2f);
            Assert.That(m_Projectiles.ActiveCount, Is.EqualTo(8));
            OrbitingBladesBehaviour.BladeSnapshot blades = ((OrbitingBladesBehaviour)m_Skill.Definition.Behaviour).Snapshot(m_Skill);
            Assert.That((blades.Active, blades.Count, blades.Radius), Is.EqualTo((true, 4, 1.6f)));
        }

        [Test]
        public void ThrowingWaitsForTheBladesAndFollowsHaste()
        {
            Use("OrbitingBlades", 1); // 3 s on, 2 s off
            Run(4.9f);
            Assert.That(m_Projectiles.ActiveCount, Is.EqualTo(2));
            Run(0.2f);
            Assert.That(m_Projectiles.ActiveCount, Is.EqualTo(4));

            m_Cooldown = 0.5f;
            Run(3f); // the throw that was due after 3 s came before Haste; the next ones follow after 1.5 s
            m_Skill.Level = 5;
            Run(0.1f);
            int before = m_Projectiles.ActiveCount;
            Run(1.5f);
            Assert.That(m_Projectiles.ActiveCount, Is.EqualTo(before + 4));
        }

        [Test]
        public void AnEvolvedSkillKeepsItsUpgrades()
        {
            Use("BasicAttack", 5);
            UpgradeTotals before = m_Skill.Upgrades;

            Evolve();

            Assert.That(m_Skill.Upgrades, Is.SameAs(before));
            Assert.That(before[UpgradeEffect.SkillDamagePercent], Is.EqualTo(0.18f).Within(1e-5f));
        }

        [Test]
        public void ASkillWithoutUpgradesIsUnchanged()
        {
            Use("GaleBlade", 1, bought: 0);
            Run(k_Step);

            Assert.That((Shot.Damage, Shot.MaxHits, Shot.Range, Shot.Returns), Is.EqualTo((10f, 3, 8f, false)));
        }
    }
}
