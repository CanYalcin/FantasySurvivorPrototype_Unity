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
        private StageBossSettings m_Settings;
        private RunSession m_Session;
        private PlayerHealth m_Health;
        private EnemyProjectileSystem m_Shots;
        private EconomyConfig m_Economy;
        private int m_Kills;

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
            settings.CalmSeconds = 0f; // the calm has its own tests below
            m_Settings = settings;
            settings.Entries[0].Enemy = m_Chaser;
            settings.Waves[0].Enemy = m_Chaser;
            settings.Waves[1].Enemy = m_Runner;
            settings.BurnAlways = new[] { m_Ranged, m_Exploder };
            m_Encounter = new StageBossEncounter(settings, m_Director, m_Enemies, m_World, new System.Random(1));
            m_Economy = Create<EconomyConfig>();
            m_Health = Prefab<PlayerHealth>();
            m_Health.IsInvulnerable = true;
            m_Shots = new EnemyProjectileSystem(Prefab<EnemyShot>(), m_Root.transform);
            var events = new RunEvents();
            m_Kills = 0;
            events.EnemyKilled += (_, _) => m_Kills++;
            m_Session = new RunSession(m_Movement, m_Health, m_Enemies, new SkillSystem(),
                new PickupSystem(Prefab<Pickup>(), m_Root.transform, PickupSettings.Default), new RunState(m_Economy), events, m_World,
                spawner: m_Director, shots: m_Shots, hazards: m_Hazards, encounter: m_Encounter);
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
        public void RingShrinksOverFourSecondsAtHalfHealth()
        {
            Run(1f);
            Enemy boss = m_Director.Bosses.Living.Single();
            m_Enemies.ApplyDamage(boss, boss.MaxHealth * 0.4f, 0f);
            Run(1f);
            Assert.That(m_World.Arena.Value.Radius, Is.EqualTo(20f));

            m_Enemies.ApplyDamage(boss, boss.MaxHealth * 0.1f, 0f);
            Run(2f);
            Assert.That(m_World.Arena.Value.Radius, Is.EqualTo(17f).Within(0.2f));
            m_Movement.Position = new Vector2(16f, 0f);
            Run(5f);
            Assert.That(m_World.Arena.Value.Radius, Is.EqualTo(14f));
            Assert.That(m_Movement.Position.magnitude, Is.LessThan(14f));
        }

        // Otherwise the ring would move its landing spot away from the mark.
        [Test]
        public void RingWaitsWhileTheBossIsGone()
        {
            Run(1f);
            Enemy boss = m_Director.Bosses.Living.Single();
            m_Enemies.ApplyDamage(boss, boss.MaxHealth * 0.5f, 0f);
            var teleport = Create<TeleportAttack>();
            var state = new BossAttackState(new System.Random(1));
            teleport.Begin(boss, state, new EnemyTickContext(Vector2.zero, m_Enemies.ActiveEnemies, null, 0f));
            Run(1f);
            Assert.That(m_World.Arena.Value.Radius, Is.EqualTo(20f));

            teleport.Tick(boss, state, new EnemyTickContext(Vector2.zero, m_Enemies.ActiveEnemies, null, 2f), k_Step);
            Run(5f);
            Assert.That(m_World.Arena.Value.Radius, Is.EqualTo(14f));
        }

        [Test]
        public void CrowdIsBurntDownToTheNearest()
        {
            List<Enemy> near = Place(m_Chaser, 25, 4f);
            Place(m_Chaser, 40, 6.5f);
            Place(m_Ranged, 10, 6f);
            Place(m_Exploder, 3, 5f);

            Run(0.1f);
            Assert.That(Count(m_Chaser), Is.EqualTo(25));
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
        public void RefillHoldsTheCrowd()
        {
            Run(15f);

            Assert.That(Count(m_Chaser), Is.EqualTo(25));
            Assert.That(Count(m_Ranged), Is.Zero); // neither the stage's refill nor its 15:10 swarm
        }

        [Test]
        public void WavesAlternateEveryTwentySeconds()
        {
            Run(19.5f);
            Assert.That(Count(m_Chaser), Is.EqualTo(25));
            Run(1f);
            Assert.That(Count(m_Chaser), Is.EqualTo(49));
            foreach (Enemy enemy in m_Enemies.ActiveEnemies.Where(e => e.Definition == m_Chaser && !e.IsElite).Take(30).ToList())
                m_Enemies.Despawn(enemy);

            Run(20f);
            Assert.That(Count(m_Runner), Is.EqualTo(24));
        }

        [Test]
        public void WaveIsSkippedAboveForty()
        {
            Run(1f);
            Place(m_Chaser, 41, 8f);
            int before = m_Enemies.ActiveCount;

            Run(21f);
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

        // 15:00: the XP flies in, the level-ups are chosen, a moment passes, then the boss comes.
        [Test]
        public void TheBossWaitsForTheXpTheLevelUpsAndTheCalm()
        {
            m_Settings.CalmSeconds = 1.5f;
            m_Session.Pickups.Spawn(5, new Vector2(60f, 0f)); // exactly one level
            m_Session.Pickups.SpawnHealth(new Vector2(0f, 30f));
            Enemy living = Place(m_Chaser, 1, 6f)[0];

            Run(1f);
            Assert.That(m_Director.Bosses.Living, Is.Empty);
            Assert.That(m_Enemies.ActiveCount, Is.EqualTo(1)); // no refill, and the living one stays
            Assert.That(living.IsActive, Is.True);

            Run(1.2f);
            Assert.That(m_Session.Progress.PendingLevelUps, Is.EqualTo(1));
            Run(3f);
            Assert.That(m_Director.Bosses.Living, Is.Empty); // the level-up is still open

            m_Session.Progress.ConsumeLevelUp();
            Run(1.3f);
            Assert.That(m_Director.Bosses.Living, Is.Empty);
            Run(0.4f);
            Assert.That(m_Director.Bosses.Living.Count, Is.EqualTo(1));
            Assert.That(m_Encounter.IsActive, Is.True);
            Assert.That(m_Session.Pickups.ActiveCount, Is.EqualTo(1)); // the health pickup
        }

        [Test]
        public void XpDroppedDuringTheCalmStays()
        {
            m_Settings.CalmSeconds = 1.5f;
            Run(0.5f);
            m_Session.Pickups.Spawn(5, new Vector2(60f, 0f));

            Run(1.5f);

            Assert.That(m_Director.Bosses.Living.Count, Is.EqualTo(1));
            Assert.That(m_Session.Pickups.ActivePickups[0].Position, Is.EqualTo(new Vector2(60f, 0f)));
        }

        [Test]
        public void AMiniBossComesWithoutACalm()
        {
            m_Settings.CalmSeconds = 1.5f;
            SpawnSettings spawning = SpawnSettings.Default;
            spawning.Entries[0].Enemy = m_Chaser;
            spawning.Swarms = new SwarmEvent[0];
            spawning.Bosses = new[] { new BossEvent { TimeSeconds = 0f, Enemy = m_MiniBoss } };
            var director = new SpawnDirector(spawning, m_Enemies, m_World, new System.Random(1));
            _ = new StageBossEncounter(m_Settings, director, m_Enemies, m_World, new System.Random(1));

            director.Tick(0f, k_Step, Vector2.zero, View());

            Assert.That(director.Bosses.Living.Count, Is.EqualTo(1));
        }

        // The ring keeps its own crowd; running must not empty it.
        [Test]
        public void EnemiesStayDuringTheFightWhenTheyLeaveTheScreen()
        {
            ArriveAndGetBoss();
            Enemy enemy = Place(m_Chaser, 1, 4f)[0];
            enemy.Position = m_Movement.Position + new Vector2(0f, 4f);
            Run(0.1f);
            enemy.Position = m_Movement.Position + new Vector2(0f, 9f); // 4 above the view

            Run(0.1f);

            Assert.That(enemy.IsActive, Is.True);
        }

        [Test]
        public void ALevelUpDuringTheCalmStartsItAgain()
        {
            m_Settings.CalmSeconds = 1.5f;
            Run(1.3f);
            m_Session.Progress.AddXp(m_Economy.XpToNextLevel(1));
            Run(0.5f);
            m_Session.Progress.ConsumeLevelUp();

            Run(1.3f);
            Assert.That(m_Director.Bosses.Living, Is.Empty);
            Run(0.4f);
            Assert.That(m_Director.Bosses.Living.Count, Is.EqualTo(1));
        }

        [Test]
        public void SpawningSwitchedOffHoldsTheBossInTheCalm()
        {
            m_Settings.CalmSeconds = 1.5f;
            Run(0.5f);
            m_Director.Enabled = false;
            Run(3f);
            Assert.That(m_Director.Bosses.Living, Is.Empty);

            m_Director.Enabled = true;
            Run(2f);
            Assert.That(m_Director.Bosses.Living.Count, Is.EqualTo(1));
        }

        private Enemy ArriveAndGetBoss()
        {
            Run(0.1f);
            return m_Director.Bosses.Living.Single(b => b.Definition == m_StageBoss);
        }

        private void Kill(Enemy enemy) => m_Enemies.ApplyDamage(enemy, 1e6f, m_Session.RunTime);

        [Test]
        public void LastBossDeathWinsAfterTheDelay()
        {
            Enemy boss = ArriveAndGetBoss();
            int ends = 0;
            m_Session.Controller.Ended += _ => ends++;
            Assert.That(m_Session.IsVictoryPending, Is.False);
            Kill(boss);

            Run(0.1f);
            Assert.That(m_Session.IsVictoryPending, Is.True);
            Run(1.3f);
            Assert.That(m_Session.Controller.Phase, Is.EqualTo(RunPhase.Playing));
            Run(0.3f);
            Assert.That(m_Session.Controller.Phase, Is.EqualTo(RunPhase.Ended));
            Assert.That(m_Session.Controller.Outcome, Is.EqualTo(RunOutcome.Victory));
            Assert.That(ends, Is.EqualTo(1));
        }

        [Test]
        public void AbandoningAWonRunIsStillAVictory()
        {
            Kill(ArriveAndGetBoss());
            Run(0.1f);
            Assert.That(m_Session.IsVictoryPending, Is.True);

            m_Session.Abandon();

            Assert.That(m_Session.Controller.Outcome, Is.EqualTo(RunOutcome.Victory));
            Assert.That(m_Session.Summarize(900f, 300).Gold, Is.EqualTo(m_Session.Progress.RunGold + 300));
        }

        [Test]
        public void VictoryClearsTheFieldWithoutRewards()
        {
            Enemy boss = ArriveAndGetBoss();
            Run(8f);
            m_Shots.Fire(new Vector2(3f, 3f), Vector2.zero, 1f, 5f);
            m_Hazards.Pool(new Vector2(5f, 5f), 3f, 0f, 25f, 0.5f, 4f);
            Kill(boss);

            Run(1f);
            Assert.That(m_Enemies.ActiveCount + m_Shots.ActiveCount + m_Hazards.ActiveCount, Is.Zero);
            Assert.That(m_World.Arena, Is.Null);
            Assert.That(m_Encounter.IsActive, Is.False);
            Assert.That(m_Kills, Is.EqualTo(1)); // only the boss
            Assert.That(m_Session.Kills, Is.EqualTo(1));
            Assert.That(m_Session.Progress.RunGold, Is.EqualTo(3));
        }

        [Test]
        public void LivingMiniBossHoldsVictoryBack()
        {
            Enemy boss = ArriveAndGetBoss();
            Enemy miniBoss = m_Director.SpawnBoss(m_MiniBoss, View());
            Kill(boss);
            Run(3f);
            Assert.That(m_Session.IsVictoryPending, Is.False);
            Assert.That(m_World.Arena, Is.Not.Null); // the fight goes on in the ring

            Kill(miniBoss);
            Run(0.1f);
            Assert.That(m_Session.IsVictoryPending, Is.True);
        }

        [Test]
        public void MiniBossDeathsAloneDoNotWin()
        {
            Enemy miniBoss = m_Director.SpawnBoss(m_MiniBoss, View());
            Kill(miniBoss);

            m_Session.Tick(0.01f, View());
            Assert.That(m_Session.IsVictoryPending, Is.False);
        }

        [Test]
        public void ClearEndsTheFightWithoutWinning()
        {
            ArriveAndGetBoss();
            m_Session.ClearEnemies();
            Assert.That(m_World.Arena, Is.Null);
            Assert.That(m_Enemies.ActiveCount, Is.Zero);

            Run(3f);
            Assert.That(m_Session.IsVictoryPending, Is.False);
            Assert.That(m_Session.Controller.Phase, Is.EqualTo(RunPhase.Playing));
            Assert.That(Count(m_Ranged), Is.GreaterThan(5)); // the stage's own refill is back
        }

        [Test]
        public void PlayerCannotBeHurtWhilePending()
        {
            m_Health.IsInvulnerable = false;
            Enemy boss = ArriveAndGetBoss();
            Kill(boss);
            Run(0.1f);

            m_Health.TakeDamage(1000f);
            Run(1.6f);
            Assert.That(m_Session.Controller.Outcome, Is.EqualTo(RunOutcome.Victory));
            Assert.That(m_Health.IsDead, Is.False);
        }

        [Test]
        public void DeathInTheSameFrameBeatsVictory()
        {
            m_Health.IsInvulnerable = false;
            Enemy boss = ArriveAndGetBoss();
            Kill(boss); // resolved at the end of the next frame
            m_Hazards.Strike(m_Movement.Position, 3f, 0.01f, 1000f);

            Run(0.1f);
            Assert.That(m_Session.Controller.Phase, Is.EqualTo(RunPhase.Ended));
            Assert.That(m_Session.Controller.Outcome, Is.EqualTo(RunOutcome.Defeat));
        }

        [Test]
        public void NoLevelUpScreenDuringVictory()
        {
            var pause = new PauseController();
            var flow = new LevelUpFlow(m_Session, pause, new Loadout(), new PlayerStats(100f, 5f, 1.5f), new List<SkillDefinition>(),
                new List<PassiveDefinition>(), m_Economy, 1);
            Enemy boss = ArriveAndGetBoss();
            Kill(boss);
            Run(0.1f);
            m_Session.AddXp(5); // the boss's XP, say

            flow.Tick();
            Assert.That(flow.IsOpen, Is.False);
            Assert.That(pause.IsPaused, Is.False);
        }

        [Test]
        public void ClearAfterTheStageBossFellDoesNotWin()
        {
            Enemy boss = ArriveAndGetBoss();
            m_Director.SpawnBoss(m_MiniBoss, View());
            Kill(boss);
            Run(0.1f);
            m_Session.ClearEnemies(); // the mini-boss was holding the victory back

            Run(1f);
            Assert.That(m_Session.IsVictoryPending, Is.False);
        }

        [Test]
        public void SpawningOffStopsTheCrowdToo()
        {
            m_Director.Enabled = false;
            m_Director.SpawnBoss(m_StageBoss, View());

            Run(35f);
            Assert.That(m_Enemies.ActiveCount, Is.EqualTo(1)); // the boss can be tested alone
        }

        [Test]
        public void FightCanStartRightAfterAClear()
        {
            Enemy miniBoss = m_Director.SpawnBoss(m_MiniBoss, View());
            miniBoss.Position = new Vector2(25f, 0f);
            m_Director.SpawnBoss(m_MiniBoss, View()).Position = new Vector2(25f, 0f); // one instance is reused, one stays pooled
            m_Session.ClearEnemies(); // while paused: no tick in between

            Assert.That(() => m_Director.SpawnBoss(m_StageBoss, View()), Throws.Nothing);
            Assert.That(m_World.Arena, Is.Not.Null);
        }

        [Test]
        public void ArrivalInAMapCornerKeepsThePlayerAndTheBossApart()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                m_Session.ClearEnemies();
                m_Movement.Position = new Vector2(149.5f, 149.5f);
                Enemy boss = m_Director.SpawnBoss(m_StageBoss, View());

                Assert.That(Vector2.Distance(boss.Position, m_Movement.Position), Is.GreaterThan(4f));
                Assert.That(m_World.Resolve(m_Movement.Position, 0.5f, confined: true), Is.EqualTo(m_Movement.Position));
            }
        }
    }
}
