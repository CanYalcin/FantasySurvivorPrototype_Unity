using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>The stage boss fight: ring, crowd, waves and rewards (TECHNICAL_DESIGN.md, Section 7.5; phase 4c-2 design, Section 7.4).</summary>
    public sealed class StageBossEncounterTests
    {
        private const float k_Step = 0.1f;

        private GameObject m_Root;
        private readonly List<Object> m_Created = new List<Object>();
        private EnemyDefinition m_Chaser, m_Runner, m_Ranged, m_Exploder, m_MiniBoss, m_StageBoss;
        private EnemySystem m_Enemies;
        private EnemyHazardSystem m_Hazards;
        private PlayerMovement m_Movement;
        private StageWorld m_World;
        private SpawnDirector m_Director;
        private StageBossEncounter m_Encounter;
        private RunSession m_Session;

        [SetUp]
        public void SetUp()
        {
            m_Root = new GameObject("Test Root");
            var behaviour = Create<TestStillBehaviour>();
            m_Chaser = Definition(behaviour, EnemyRole.Ordinary);
            m_Runner = Definition(behaviour, EnemyRole.Ordinary);
            m_Ranged = Definition(behaviour, EnemyRole.Ordinary);
            m_Exploder = Definition(behaviour, EnemyRole.Ordinary);
            m_MiniBoss = Definition(behaviour, EnemyRole.MiniBoss);
            m_StageBoss = Definition(behaviour, EnemyRole.StageBoss);

            var marker = new GameObject("Marker");
            marker.transform.SetParent(m_Root.transform, false);
            m_Enemies = new EnemySystem(Prefab<Enemy>(), m_Root.transform, Create<EliteSettings>(), new EliteMarkerPool(marker.transform, m_Root.transform));
            m_Hazards = new EnemyHazardSystem(Prefab<EnemyHazard>(), m_Root.transform);
            m_World = new StageWorld(new Vector2(300f, 300f), new ObstacleData[0]);
            m_Movement = Prefab<PlayerMovement>();

            SpawnSettings spawning = SpawnSettings.Default;
            spawning.Entries[0].Enemy = m_Ranged; // the stage's own refill, which must stop
            spawning.TargetAlivePerMinute = new[] { 100 };
            spawning.Swarms = new[] { new SwarmEvent { TimeSeconds = 910f, Kind = SwarmKind.Ring, Count = 24, Enemy = m_Ranged } };
            spawning.Bosses = new[]
            {
                new BossEvent { TimeSeconds = 900f, Enemy = m_StageBoss, Escorts = new[] { new Escort { Enemy = m_Chaser, Count = 6 } } },
            };
            m_Director = new SpawnDirector(spawning, m_Enemies, m_World, new System.Random(1));

            StageBossSettings settings = StageBossSettings.Default;
            settings.Entries[0].Enemy = m_Chaser;
            settings.Waves[0].Enemy = m_Chaser;
            settings.Waves[1].Enemy = m_Runner;
            settings.BurnAlways = new[] { m_Ranged, m_Exploder };
            m_Encounter = new StageBossEncounter(settings, m_Director, m_Enemies, m_World, new System.Random(1));
            var economy = Create<EconomyConfig>();
            PlayerHealth health = Prefab<PlayerHealth>();
            health.IsInvulnerable = true;
            m_Session = new RunSession(m_Movement, health, m_Enemies, new SkillSystem(),
                new PickupSystem(Prefab<Pickup>(), m_Root.transform, PickupSettings.Default), new RunState(economy), new RunEvents(), m_World,
                spawner: m_Director, hazards: m_Hazards, encounter: m_Encounter);
            m_Session.SkipTime(899.95f);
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

        private T Create<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            m_Created.Add(asset);
            return asset;
        }

        private EnemyDefinition Definition(EnemyBehaviour behaviour, EnemyRole role)
        {
            var definition = Create<EnemyDefinition>();
            TestAttack.Set(definition, ("m_Behaviour", behaviour), ("m_Role", (int)role), ("m_GoldChance", 1f), ("m_GoldAmount", 3), ("m_MaxHealth", 10f));
            return definition;
        }

        private Rect View()
        {
            Vector2 p = m_Movement.Position;
            return new Rect(p.x - 10f, p.y - 5f, 20f, 10f);
        }

        private void Run(float seconds)
        {
            for (int i = Mathf.RoundToInt(seconds / k_Step); i > 0; i--)
                m_Session.Tick(k_Step, View());
        }

        private int Count(EnemyDefinition definition) => m_Enemies.ActiveEnemies.Count(e => e.Definition == definition && !e.IsElite);

        // Places enemies on a circle around the player without letting the stage's refill add to them.
        private List<Enemy> Place(EnemyDefinition definition, int count, float distance)
        {
            var placed = new List<Enemy>();
            for (int i = 0; i < count; i++)
                placed.Add(m_Enemies.Spawn(definition, m_Movement.Position + (Vector2)(Quaternion.Euler(0f, 0f, i * 360f / count) * Vector3.right) * distance));
            return placed;
        }

        [Test]
        public void RingRisesAroundThePlayerWithTheBossInside()
        {
            m_Movement.Position = new Vector2(148f, 0f);
            Run(0.1f);

            Assert.That(m_Encounter.IsActive, Is.True);
            Circle arena = m_World.Arena.Value;
            Assert.That(arena.Radius, Is.EqualTo(20f));
            Assert.That(arena.Centre, Is.EqualTo(new Vector2(130f, 0f)));
            Enemy boss = m_Director.Bosses.Living.Single();
            Assert.That(Vector2.Distance(boss.Position, arena.Centre), Is.LessThanOrEqualTo(20f - boss.CollisionRadius + 1e-3f));
        }

        [Test]
        public void CrowdIsBurntDownToTheNearestTwenty()
        {
            List<Enemy> near = Place(m_Chaser, 20, 8f);
            Place(m_Chaser, 40, 15f);
            Place(m_Ranged, 10, 6f);
            Place(m_Exploder, 3, 5f);

            Run(0.1f);
            Assert.That(Count(m_Chaser), Is.EqualTo(20));
            Assert.That(near.All(e => e.IsActive), Is.True);
            Assert.That(Count(m_Ranged) + Count(m_Exploder), Is.Zero);
            Assert.That(m_Session.Progress.RunGold, Is.Zero);
            Assert.That(m_Session.Pickups.ActiveCount, Is.Zero);
            Assert.That(m_Hazards.ActiveCount, Is.Zero); // a burnt exploder does not explode
        }

        [Test]
        public void EscortsStayAndAreNotBurnt()
        {
            Place(m_Chaser, 40, 8f);
            Run(0.1f);

            Assert.That(m_Enemies.EliteCount, Is.EqualTo(6));
        }

        [Test]
        public void LivingMiniBossIsBroughtInside()
        {
            Enemy miniBoss = m_Director.SpawnBoss(m_MiniBoss, View());
            Assert.That(m_Encounter.IsActive, Is.False); // only the stage boss starts it
            miniBoss.Position = new Vector2(21.5f, 0f);

            Run(0.1f);
            Assert.That(miniBoss.IsActive, Is.True);
            Assert.That(miniBoss.Position.magnitude, Is.LessThanOrEqualTo(20f));
            Assert.That(View().Contains(miniBoss.Position), Is.False);
        }

        [Test]
        public void RefillHoldsTwenty()
        {
            Run(25f);

            Assert.That(Count(m_Chaser), Is.EqualTo(20));
            Assert.That(Count(m_Ranged), Is.Zero); // neither the stage's refill nor its 15:10 swarm
        }

        [Test]
        public void WavesAlternateEveryThirtySeconds()
        {
            Run(29.5f);
            Assert.That(Count(m_Chaser), Is.EqualTo(20));
            Run(1f);
            Assert.That(Count(m_Chaser), Is.EqualTo(44));
            foreach (Enemy enemy in m_Enemies.ActiveEnemies.Where(e => e.Definition == m_Chaser && !e.IsElite).Take(30).ToList())
                m_Enemies.Despawn(enemy);

            Run(30f);
            Assert.That(Count(m_Runner), Is.EqualTo(24));
        }

        [Test]
        public void WaveIsSkippedAboveForty()
        {
            Run(1f);
            Place(m_Chaser, 41, 8f);
            int before = m_Enemies.ActiveCount;

            Run(31f);
            Assert.That(m_Enemies.ActiveCount, Is.EqualTo(before));
        }

        [Test]
        public void OnlyBossesGiveGold()
        {
            Enemy early = Place(m_Chaser, 1, 8f)[0];
            m_Enemies.ApplyDamage(early, 1000f, 0f);
            Run(0.1f); // killed in the frame the boss arrives, before it does
            Assert.That(m_Session.Progress.RunGold, Is.EqualTo(3));

            Enemy miniBoss = m_Director.SpawnBoss(m_MiniBoss, View());
            foreach (Enemy enemy in m_Enemies.ActiveEnemies)
                if (enemy.Definition.Role == EnemyRole.Ordinary)
                    m_Enemies.ApplyDamage(enemy, 100000f, 0f);
            Run(0.1f);
            Assert.That(m_Session.Progress.RunGold, Is.EqualTo(3));

            m_Enemies.ApplyDamage(miniBoss, 100000f, 0f);
            Run(0.1f);
            Assert.That(m_Session.Progress.RunGold, Is.EqualTo(6));
        }

        [Test]
        public void BeginTwiceIsHarmless()
        {
            Run(0.1f);
            Circle arena = m_World.Arena.Value;
            m_Movement.Position = new Vector2(10f, 0f);
            m_Director.SpawnBoss(m_StageBoss, View());

            Assert.That(m_World.Arena.Value.Centre, Is.EqualTo(arena.Centre));
            Assert.That(m_Director.Bosses.Living.Count, Is.EqualTo(2));
        }

        [Test]
        public void EndBringsTheNormalRunBack()
        {
            Run(1f);
            m_Encounter.End();
            m_Enemies.DespawnAll();

            Run(2f);
            Assert.That(m_World.Arena, Is.Null);
            Assert.That(Count(m_Ranged), Is.GreaterThan(5));
        }
    }
}
