using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// The run tick's order, skills, death resolution with XP drops, collection, run events and defeat handling
    /// (TECHNICAL_DESIGN.md, Sections 6 and 7.8).
    /// </summary>
    public sealed class RunSessionTests
    {
        private static readonly Rect s_View = new Rect(-5f, -3f, 10f, 6f);

        private GameObject m_Root;
        private PickupSystem m_Pickups;
        private EconomyConfig m_Economy;
        private RunEvents m_Events;
        private readonly System.Collections.Generic.List<int> m_LevelsGained = new System.Collections.Generic.List<int>();
        private int m_KilledCount;
        private PlayerHealth m_Health;
        private RunSession m_Session;
        private EnemySystem m_Enemies;
        private MeleeArcBehaviour m_Arc;
        private SkillDefinition m_Skill;
        private TestStillBehaviour m_EnemyBehaviour;
        private EnemyDefinition m_EnemyDefinition;

        [SetUp]
        public void SetUp()
        {
            m_Root = new GameObject("Test Root");
            var player = new GameObject("Player");
            player.transform.SetParent(m_Root.transform, false);
            var movement = player.AddComponent<PlayerMovement>(); // no input action in EditMode: Tick does not move
            m_Health = player.AddComponent<PlayerHealth>();
            var prefab = new GameObject("Enemy Prefab").AddComponent<Enemy>();
            prefab.transform.SetParent(m_Root.transform, false);
            m_Enemies = new EnemySystem(prefab, m_Root.transform);

            m_Arc = MeleeArcBehaviourTests.CreateLevelOneArc();
            m_Skill = MeleeArcBehaviourTests.CreateSkill(m_Arc);
            var skills = new SkillSystem();
            skills.Add(m_Skill);

            var pickupPrefab = new GameObject("Pickup Prefab").AddComponent<Pickup>();
            pickupPrefab.transform.SetParent(m_Root.transform, false);
            m_Pickups = new PickupSystem(pickupPrefab, m_Root.transform, PickupSettings.Default);
            m_Economy = ScriptableObject.CreateInstance<EconomyConfig>(); // base 5, growth 3
            m_Events = new RunEvents();
            m_LevelsGained.Clear();
            m_KilledCount = 0;
            m_Events.LevelGained += level => m_LevelsGained.Add(level);
            m_Events.EnemyKilled += (definition, position) => m_KilledCount++;
            m_Session = new RunSession(movement, m_Health, m_Enemies, skills, m_Pickups, new RunState(m_Economy), m_Events);

            m_EnemyBehaviour = ScriptableObject.CreateInstance<TestStillBehaviour>();
            m_EnemyDefinition = ScriptableObject.CreateInstance<EnemyDefinition>();
            var enemy = new SerializedObject(m_EnemyDefinition);
            enemy.FindProperty("m_MaxHealth").floatValue = 10f;
            enemy.FindProperty("m_Behaviour").objectReferenceValue = m_EnemyBehaviour;
            enemy.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Root);
            Object.DestroyImmediate(m_Skill);
            Object.DestroyImmediate(m_Arc);
            Object.DestroyImmediate(m_EnemyDefinition);
            Object.DestroyImmediate(m_EnemyBehaviour);
            Object.DestroyImmediate(m_Economy);
        }

        private EnemyDefinition CreateEnemy(int xpReward, float contactDamage = 0f)
        {
            var definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            var serialized = new SerializedObject(definition);
            serialized.FindProperty("m_MaxHealth").floatValue = 10f;
            serialized.FindProperty("m_Behaviour").objectReferenceValue = m_EnemyBehaviour;
            serialized.FindProperty("m_XpReward").intValue = xpReward;
            serialized.FindProperty("m_ContactDamage").floatValue = contactDamage;
            serialized.FindProperty("m_ContactRange").floatValue = 1.1f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return definition;
        }

        private RunSession CreateSessionWithWorld(StageWorld world)
        {
            var movement = m_Health.GetComponent<PlayerMovement>();
            var skills = new SkillSystem();
            return new RunSession(movement, m_Health, m_Enemies, skills, m_Pickups, new RunState(m_Economy), m_Events, world);
        }

        // Pits and returning blades get the enemies, the time and the player's position from the run's tick.
        [Test]
        public void TheTickDrivesPitsAndReturningBlades()
        {
            var shotPrefab = new GameObject("Projectile Prefab").AddComponent<Projectile>();
            shotPrefab.transform.SetParent(m_Root.transform, false);
            var pitPrefab = new GameObject("Effect Prefab").AddComponent<SkillEffect>();
            pitPrefab.transform.SetParent(m_Root.transform, false);
            var effects = new SkillEffectSystem(pitPrefab, m_Root.transform);
            var projectiles = new ProjectileSystem(shotPrefab, m_Root.transform, new System.Random(1), effects);
            var session = new RunSession(m_Health.GetComponent<PlayerMovement>(), m_Health, m_Enemies, new SkillSystem(), m_Pickups, new RunState(m_Economy), m_Events,
                projectiles: projectiles) { Effects = effects };
            m_Health.transform.position = new Vector3(0f, 8f, 0f);
            Enemy onTheWayBack = m_Enemies.Spawn(m_EnemyDefinition, new Vector2(2.5f, 4f)); // halfway from the turn to the player
            Enemy inThePit = m_Enemies.Spawn(m_EnemyDefinition, new Vector2(-8f, 0f));
            projectiles.Spawn(new ProjectileSpec { Velocity = new Vector2(10f, 0f), Radius = 0.5f, Damage = 1f, MaxHits = 5, Range = 5f, Returns = true, Size = Vector2.one });
            effects.AddPit(new Vector2(-8f, 0f), 1f, 0.5f, 0.4f, 0f);

            for (int i = 0; i < 10; i++)
                session.Tick(0.016f, s_View);
            Assert.That(inThePit.IsSlowed, Is.True);

            for (int i = 0; i < 90; i++)
                session.Tick(0.016f, s_View);
            Assert.That(onTheWayBack.CurrentHealth, Is.EqualTo(9.5f)); // half of 1
            Assert.That(projectiles.ActiveCount, Is.Zero);
            Assert.That(effects.PitCount, Is.Zero);
        }

        // A mini-boss: exactly one level, and the XP of the current level stays.
        [Test]
        public void AnEnemyThatGivesALevelGivesExactlyOne()
        {
            var boss = CreateEnemy(0);
            TestAttack.Set(boss, ("m_GivesLevel", true));
            m_Session.AddXp(7); // level 2 with 2 XP
            m_LevelsGained.Clear();

            m_Enemies.ApplyDamage(m_Enemies.Spawn(boss, new Vector2(50f, 0f)), 100f, 0f);
            m_Session.Tick(0.016f, s_View);

            Assert.That(m_LevelsGained, Is.EqualTo(new[] { 3 }));
            Assert.That(m_Session.Progress.Xp, Is.EqualTo(2));
            Object.DestroyImmediate(boss);
        }

        [Test]
        public void PlayerCannotLeaveTheArea()
        {
            RunSession session = CreateSessionWithWorld(new StageWorld(new Vector2(10f, 10f), new ObstacleData[0]));
            m_Health.transform.position = new Vector3(4.9f, 0f, 0f); // past the edge for a 0.5 radius

            session.Tick(0.016f, s_View);

            Assert.That((Vector2)m_Health.transform.position, Is.EqualTo(new Vector2(4.5f, 0f)));
        }

        [Test]
        public void PlayerIsPushedOutOfAnObstacle()
        {
            var obstacle = new ObstacleData { Position = new Vector2(2f, 0f), Radius = 1f };
            RunSession session = CreateSessionWithWorld(new StageWorld(new Vector2(300f, 300f), new[] { obstacle }));
            m_Health.transform.position = new Vector3(1.2f, 0f, 0f);

            session.Tick(0.016f, s_View);

            Assert.That(m_Health.transform.position.x, Is.EqualTo(0.5f).Within(1e-4f));
        }

        [Test]
        public void KillsCountOnlyDefeatedEnemies()
        {
            m_Enemies.Spawn(m_EnemyDefinition, new Vector2(1f, 0f));
            m_Enemies.Spawn(m_EnemyDefinition, new Vector2(1f, 0.3f));
            m_Enemies.Spawn(m_EnemyDefinition, new Vector2(50f, 0f));

            m_Session.Tick(0.016f, s_View);
            m_Enemies.DespawnAll();
            m_Session.Tick(0.016f, s_View);

            Assert.That(m_Session.Kills, Is.EqualTo(2));
            Assert.That(m_Session.Summarize(900f, 100).Kills, Is.EqualTo(2));
        }

        [Test]
        public void AbandonIsADefeatWithoutTheReward()
        {
            m_Session.Progress.AddRunGold(7);

            m_Session.Abandon();

            Assert.That(m_Session.Controller.Phase, Is.EqualTo(RunPhase.Ended));
            Assert.That(m_Session.Controller.Outcome, Is.EqualTo(RunOutcome.Defeat));
            Assert.That(m_Session.Summarize(900f, 100).Gold, Is.EqualTo(7));
        }

        [Test]
        public void KillsDropPickupsAndRaiseEnemyKilled()
        {
            m_Enemies.Spawn(m_EnemyDefinition, new Vector2(1f, 0f)); // default XP reward 1
            m_Enemies.Spawn(m_EnemyDefinition, new Vector2(1f, 0.3f));

            m_Session.Tick(0.016f, s_View);

            Assert.That(m_Pickups.ActiveCount, Is.EqualTo(2));
            Assert.That(m_Pickups.ActivePickups[0].Value, Is.EqualTo(1));
            Assert.That(m_Pickups.TotalXpDropped, Is.EqualTo(2));
            Assert.That(m_KilledCount, Is.EqualTo(2));
        }

        [Test]
        public void ZeroRewardDropsNoPickup()
        {
            EnemyDefinition worthless = CreateEnemy(xpReward: 0);
            try
            {
                m_Enemies.Spawn(worthless, new Vector2(1f, 0f));

                m_Session.Tick(0.016f, s_View);

                Assert.That(m_KilledCount, Is.EqualTo(1));
                Assert.That(m_Pickups.ActiveCount, Is.EqualTo(0));
            }
            finally
            {
                Object.DestroyImmediate(worthless);
            }
        }

        [Test]
        public void DeathFrameGrantsNothing()
        {
            EnemyDefinition biter = CreateEnemy(xpReward: 1, contactDamage: 5f);
            try
            {
                m_Health.TakeDamage(99.5f);
                Enemy enemy = m_Enemies.Spawn(biter, new Vector2(0.5f, 0f)); // in contact range and inside the arc
                m_Pickups.Spawn(5, Vector2.zero); // would level up if collected

                m_Session.Tick(0.016f, s_View);

                Assert.That(m_Session.Controller.Phase, Is.EqualTo(RunPhase.Ended));
                Assert.That(enemy.CurrentHealth, Is.EqualTo(10f), "the skill must not swing in the death frame");
                Assert.That(m_Pickups.TotalXpDropped, Is.EqualTo(5), "no pickup may drop in the death frame");
                Assert.That(m_Session.Progress.Level, Is.EqualTo(1), "no XP may be collected");
                Assert.That(m_Session.Progress.Xp, Is.EqualTo(0));
                Assert.That(m_Pickups.ActiveCount, Is.EqualTo(1));
                Assert.That(m_KilledCount, Is.EqualTo(0));
            }
            finally
            {
                Object.DestroyImmediate(biter);
            }
        }

        [Test]
        public void CollectingRaisesLevelGained()
        {
            m_Pickups.Spawn(5, Vector2.zero);

            m_Session.Tick(0.016f, s_View);

            Assert.That(m_Session.Progress.Level, Is.EqualTo(2));
            Assert.That(m_LevelsGained, Is.EqualTo(new[] { 2 }));
        }

        [Test]
        public void AddXpRaisesLevelGainedPerLevel()
        {
            Assert.That(m_Session.AddXp(13), Is.EqualTo(2));

            Assert.That(m_LevelsGained, Is.EqualTo(new[] { 2, 3 }));
        }

        [Test]
        public void SwingKillsAndRemovesEnemiesInTheSameTick()
        {
            m_Enemies.Spawn(m_EnemyDefinition, new Vector2(1f, 0f));
            m_Enemies.Spawn(m_EnemyDefinition, new Vector2(1f, 0.3f));
            Enemy behind = m_Enemies.Spawn(m_EnemyDefinition, new Vector2(-1f, 0f));

            m_Session.Tick(0.016f, s_View); // the player has not moved: facing is the default, right

            Assert.That(m_Enemies.ActiveCount, Is.EqualTo(1));
            Assert.That(m_Enemies.ActiveEnemies[0], Is.SameAs(behind));
        }

        [Test]
        public void TickAdvancesRunTimeWhilePlaying()
        {
            m_Session.Tick(0.25f, s_View);

            Assert.That(m_Session.RunTime, Is.EqualTo(0.25f).Within(1e-6f));
            Assert.That(m_Session.Controller.Phase, Is.EqualTo(RunPhase.Playing));
        }

        [Test]
        public void DeathOutsideTheTickEndsTheRunBeforeAnythingSimulates()
        {
            m_Health.TakeDamage(1000f); // for example, from a developer tool

            m_Session.Tick(0.25f, s_View);

            Assert.That(m_Session.Controller.Phase, Is.EqualTo(RunPhase.Ended));
            Assert.That(m_Session.Controller.Outcome, Is.EqualTo(RunOutcome.Defeat));
            Assert.That(m_Session.RunTime, Is.EqualTo(0f));
        }

        [Test]
        public void NothingSimulatesAfterTheRunEnds()
        {
            m_Session.Controller.EndRun(RunOutcome.Defeat);

            m_Session.Tick(0.25f, s_View);

            Assert.That(m_Session.RunTime, Is.EqualTo(0f));
        }
    
        private void SetRewards(float goldChance, int goldAmount, float healthDropChance)
        {
            var enemy = new SerializedObject(m_EnemyDefinition);
            enemy.FindProperty("m_GoldChance").floatValue = goldChance;
            enemy.FindProperty("m_GoldAmount").intValue = goldAmount;
            enemy.FindProperty("m_HealthDropChance").floatValue = healthDropChance;
            enemy.ApplyModifiedPropertiesWithoutUndo();
        }

        private void KillOneFarAway()
        {
            Enemy enemy = m_Enemies.Spawn(m_EnemyDefinition, new Vector2(4f, 2f));
            m_Enemies.ApplyDamage(enemy, 100f, 0f);
            m_Session.Tick(0.016f, s_View);
        }

        [Test]
        public void GoldChanceOneAddsTheAmount()
        {
            SetRewards(1f, 3, 0f);
            KillOneFarAway();

            Assert.That(m_Session.Progress.RunGold, Is.EqualTo(3));
        }

        [Test]
        public void GoldChanceZeroAddsNothing()
        {
            SetRewards(0f, 3, 0f);
            KillOneFarAway();

            Assert.That(m_Session.Progress.RunGold, Is.Zero);
        }

        private static UpgradeTotals Totals(UpgradeEffect effect, float amount)
        {
            UpgradeDefinition upgrade = UpgradeTests.Create("one", UpgradeGroup.General, (effect, amount));
            var totals = new UpgradeTotals();
            totals.Add(upgrade, 1);
            Object.DestroyImmediate(upgrade);
            return totals;
        }

        [Test]
        public void HealthPickupsRestoreMoreWithTheUpgrade()
        {
            m_Session.Upgrades = Totals(UpgradeEffect.HealthPickupPercent, 0.05f);
            m_Health.TakeDamage(50f);
            m_Pickups.SpawnHealth(Vector2.zero);

            m_Session.Tick(0.016f, s_View);

            Assert.That(m_Health.Current, Is.EqualTo(70f).Within(0.02f));
        }

        [Test]
        public void TheXpBonusCountsForSmallPickups()
        {
            m_Session.Upgrades = Totals(UpgradeEffect.XpPercent, 0.05f);
            int total = 0;
            m_Session.Progress.XpChanged += () => total = TotalXp(m_Session.Progress);

            for (int i = 0; i < 20; i++)
            {
                m_Pickups.Spawn(1, Vector2.zero);
                m_Session.Tick(0.016f, s_View);
            }

            Assert.That(total, Is.EqualTo(21));
        }

        private int TotalXp(RunState progress)
        {
            int total = progress.Xp;
            for (int level = 1; level < progress.Level; level++)
                total += m_Economy.XpToNextLevel(level);
            return total;
        }

        [Test]
        public void OrdinaryEnemiesDropAtMostOneHealthPickupPerInterval()
        {
            SetRewards(0f, 0, 1f);
            for (int i = 0; i < 3; i++)
                KillOneFarAway();
            Assert.That(HealthPickups(), Is.EqualTo(1));

            m_Session.SkipTime(29f);
            KillOneFarAway();
            Assert.That(HealthPickups(), Is.EqualTo(1));

            m_Session.SkipTime(1f);
            KillOneFarAway();
            Assert.That(HealthPickups(), Is.EqualTo(2));
        }

        private int HealthPickups()
        {
            int health = 0;
            foreach (Pickup pickup in m_Pickups.ActivePickups)
                if (pickup.Kind == PickupKind.Health)
                    health++;
            return health;
        }

        [Test]
        public void BossesDropTheirHealthPickupInsideTheInterval()
        {
            SetRewards(0f, 0, 1f);
            KillOneFarAway();
            TestAttack.Set(m_EnemyDefinition, ("m_Role", (int)EnemyRole.MiniBoss));
            KillOneFarAway();

            Assert.That(HealthPickups(), Is.EqualTo(2));
        }

        [Test]
        public void HealthDropChanceOneDropsAHealthPickup()
        {
            SetRewards(0f, 0, 1f);
            KillOneFarAway();

            int health = 0;
            foreach (Pickup pickup in m_Pickups.ActivePickups)
                if (pickup.Kind == PickupKind.Health)
                    health++;
            Assert.That(health, Is.EqualTo(1));
        }

        [Test]
        public void HealthPickupHealsFifteenPercent()
        {
            m_Health.TakeDamage(50f);
            m_Pickups.SpawnHealth(Vector2.zero);

            m_Session.Tick(0.016f, s_View);
            Assert.That(m_Health.Current, Is.EqualTo(65f).Within(0.1f));
        }

        [Test]
        public void HealthPickupAtFullHealthIsCollected()
        {
            m_Pickups.SpawnHealth(Vector2.zero);

            m_Session.Tick(0.016f, s_View);
            Assert.That(m_Pickups.ActiveCount, Is.Zero);
            Assert.That(m_Health.Current, Is.EqualTo(100f));
        }
    
        [Test]
        public void CulledEnemyGivesNoReward()
        {
            SetRewards(1f, 3, 1f);
            SpawnSettings settings = SpawnSettings.Default;
            settings.TargetAlivePerMinute = new[] { 0 };
            settings.Swarms = new SwarmEvent[0];
            var world = new StageWorld(new Vector2(300f, 300f), new System.Collections.Generic.List<ObstacleData>());
            var session = new RunSession(m_Root.GetComponentInChildren<PlayerMovement>(), m_Health, m_Enemies, new SkillSystem(), m_Pickups,
                new RunState(m_Economy), m_Events, world, null, new SpawnDirector(settings, m_Enemies, world, new System.Random(1)));
            m_Enemies.Spawn(m_EnemyDefinition, new Vector2(40f, 0f));

            session.Tick(0.016f, s_View);
            Assert.That(m_Enemies.ActiveCount, Is.Zero);
            Assert.That(m_Pickups.ActiveCount, Is.Zero);
            Assert.That(session.Progress.RunGold, Is.Zero);
            Assert.That(m_KilledCount, Is.Zero);
        }

        [Test]
        public void BossKillStartsABreather()
        {
            SpawnSettings settings = SpawnSettings.Default;
            settings.Entries = new SpawnEntry[0];
            settings.TargetAlivePerMinute = new[] { 10 };
            settings.Swarms = new SwarmEvent[0];
            var world = new StageWorld(new Vector2(300f, 300f), new System.Collections.Generic.List<ObstacleData>());
            var session = new RunSession(m_Root.GetComponentInChildren<PlayerMovement>(), m_Health, m_Enemies, new SkillSystem(), m_Pickups,
                new RunState(m_Economy), m_Events, world, null, new SpawnDirector(settings, m_Enemies, world, new System.Random(1)));
            var serialized = new SerializedObject(m_EnemyDefinition);
            serialized.FindProperty("m_Role").enumValueIndex = (int)EnemyRole.MiniBoss;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            session.Tick(0.016f, s_View);
            Enemy boss = session.Spawner.SpawnBoss(m_EnemyDefinition, s_View);
            session.Tick(0.016f, s_View);
            Assert.That(session.Spawner.Target, Is.EqualTo(10));

            m_Enemies.ApplyDamage(boss, 10000f, session.RunTime);
            session.Tick(0.016f, s_View);
            Assert.That(session.Spawner.Target, Is.EqualTo(5));
            Assert.That(session.Spawner.Bosses.Defeated(EnemyRole.MiniBoss), Is.EqualTo(1));
            session.SkipTime(12f);
            session.Tick(0.016f, s_View);
            Assert.That(session.Spawner.Target, Is.EqualTo(10));
        }

        [Test]
        public void SkipTimeAdvancesRunTime()
        {
            m_Session.Tick(0.016f, s_View);
            m_Session.SkipTime(60f);

            Assert.That(m_Session.RunTime, Is.EqualTo(60.016f).Within(1e-4f));
        }
    
        [Test]
        public void ShotDeathStopsTheFrame()
        {
            var shotPrefab = new GameObject("Shot Prefab").AddComponent<EnemyShot>();
            shotPrefab.transform.SetParent(m_Root.transform, false);
            var shots = new EnemyProjectileSystem(shotPrefab, m_Root.transform);
            var session = new RunSession(m_Root.GetComponentInChildren<PlayerMovement>(), m_Health, m_Enemies, new SkillSystem(), m_Pickups,
                new RunState(m_Economy), m_Events, null, null, null, shots);
            m_Health.TakeDamage(99f);
            shots.Fire(Vector2.zero, Vector2.zero, 5f, 12f);
            Enemy dying = m_Enemies.Spawn(m_EnemyDefinition, new Vector2(4f, 2f));
            m_Enemies.ApplyDamage(dying, 100f, 0f);

            session.Tick(0.016f, s_View);
            Assert.That(session.Controller.Phase, Is.EqualTo(RunPhase.Ended));
            Assert.That(m_Pickups.ActiveCount, Is.Zero); // the kill was not resolved in the death frame
        }

        [Test]
        public void HazardDeathStopsTheFrame()
        {
            var hazardPrefab = new GameObject("Hazard Prefab").AddComponent<EnemyHazard>();
            hazardPrefab.transform.SetParent(m_Root.transform, false);
            var hazards = new EnemyHazardSystem(hazardPrefab, m_Root.transform);
            var session = new RunSession(m_Root.GetComponentInChildren<PlayerMovement>(), m_Health, m_Enemies, new SkillSystem(), m_Pickups,
                new RunState(m_Economy), m_Events, hazards: hazards);
            m_Health.TakeDamage(99f);
            hazards.Strike(Vector2.zero, 3f, 0.01f, 15f);
            Enemy dying = m_Enemies.Spawn(m_EnemyDefinition, new Vector2(4f, 2f));
            m_Enemies.ApplyDamage(dying, 100f, 0f);

            session.Tick(0.016f, s_View);
            Assert.That(session.Controller.Phase, Is.EqualTo(RunPhase.Ended));
            Assert.That(m_Pickups.ActiveCount, Is.Zero); // the kill was not resolved in the death frame
        }
    }
}
