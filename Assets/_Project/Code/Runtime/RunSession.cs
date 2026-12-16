using System;
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// One run's gameplay: created by <see cref="StageRoot"/> for a single run and ticked by it
    /// (TECHNICAL_DESIGN.md, Section 6).
    /// </summary>
    /// <remarks>
    /// Tick order: 1–2. player input, movement and regeneration, 3. enemies (including contact damage and statuses)
    /// and then the enemies' shots and ground hazards (a death here ends the run and stops the frame, so the death frame grants nothing), 4. skills, 5. projectiles,
    /// 6. pickups (magnet, collection, merging), 7. resolution (kills raise <see cref="RunEvents.EnemyKilled"/>, drop XP
    /// pickups and are removed; then the spawn director culls distant enemies, relocates far bosses, fires bosses and swarms and refills, and the calm before the stage boss and its fight advance), 8. run checks (victory, defeat). Nothing simulates once the run has ended.
    /// </remarks>
    public sealed class RunSession
    {
        private readonly PlayerMovement m_Movement;
        private readonly Action<Enemy> m_OnEnemyKilled;
        private Rect m_View;
        private float m_VictorySecondsLeft;
        private bool m_BossFell;
        private float m_XpFraction;
        private float m_NextHealthDrop;

        /// <summary>From the last boss's death to the end of the run: the field is empty and nothing can hurt the player.</summary>
        public const float k_VictorySeconds = 1.5f;

        // Skills draw their random choices (such as Icicle Shard's targets) from it.
        private readonly System.Random m_Random = new System.Random();

        /// <param name="world">The play area and obstacles the player and enemies resolve against; null means unbounded.</param>
        /// <param name="projectiles">The run's projectiles; null when no skill fires any (tests).</param>
        /// <param name="spawner">Runs the stage's spawn schedule; null when enemies are spawned by hand (tests).</param>
        /// <param name="shots">The enemies' shots; null when no enemy fires (tests).</param>
        /// <param name="hazards">The enemies' ground hazards; null when no enemy starts any (tests).</param>
        /// <param name="encounter">The stage boss fight; null when no stage boss comes (tests).</param>
        public RunSession(PlayerMovement movement, PlayerHealth health, EnemySystem enemies, SkillSystem skills,
            PickupSystem pickups, RunState progress, RunEvents events, StageWorld world = null, ProjectileSystem projectiles = null,
            SpawnDirector spawner = null, EnemyProjectileSystem shots = null,
            EnemyHazardSystem hazards = null, StageBossEncounter encounter = null)
        {
            Hazards = hazards;
            Encounter = encounter;
            if (spawner != null && encounter != null)
                spawner.BossSpawned += OnBossSpawned;
            Shots = shots;
            Spawner = spawner;
            World = world;
            Projectiles = projectiles;
            m_Movement = movement != null ? movement : throw new ArgumentNullException(nameof(movement));
            PlayerHealth = health != null ? health : throw new ArgumentNullException(nameof(health));
            Enemies = enemies ?? throw new ArgumentNullException(nameof(enemies));
            Skills = skills ?? throw new ArgumentNullException(nameof(skills));
            Pickups = pickups ?? throw new ArgumentNullException(nameof(pickups));
            Progress = progress ?? throw new ArgumentNullException(nameof(progress));
            Events = events ?? throw new ArgumentNullException(nameof(events));
            m_OnEnemyKilled = OnEnemyKilled; // cached, so step 7 allocates nothing
        }

        public PlayerHealth PlayerHealth { get; }
        public EnemySystem Enemies { get; }
        public SkillSystem Skills { get; }
        public PickupSystem Pickups { get; }

        /// <summary>The enemies' shots; null when no enemy fires (tests).</summary>
        public EnemyProjectileSystem Shots { get; }

        /// <summary>The enemies' ground hazards; null when no enemy starts any.</summary>
        public EnemyHazardSystem Hazards { get; }

        /// <summary>The stage's spawn schedule; null when enemies are spawned by hand (tests).</summary>
        public SpawnDirector Spawner { get; }

        /// <summary>The stage boss fight, idle until a stage boss arrives; null when none comes.</summary>
        public StageBossEncounter Encounter { get; }

        /// <summary>The run's projectiles; null when the run has none (tests).</summary>
        public ProjectileSystem Projectiles { get; }

        /// <summary>The skills' ice pits and explosion flashes; null when the run has none (tests).</summary>
        public SkillEffectSystem Effects { get; set; }

        /// <summary>Level, XP and pending level-ups.</summary>
        public RunState Progress { get; }

        public RunEvents Events { get; }

        /// <summary>The play area and obstacles; null when the run is unbounded (tests).</summary>
        public StageWorld World { get; }
        public RunController Controller { get; } = new RunController();

        /// <summary>The player's damage multiplier from passives and permanent upgrades, passed to skills each tick.</summary>
        public float DamageMultiplier { get; set; } = 1f;

        /// <summary>The player's cooldown multiplier (Haste, Attack Speed), passed to skills each tick.</summary>
        public float CooldownMultiplier { get; set; } = 1f;

        /// <summary>The player's hit-area multiplier (Expanse, Area), passed to skills each tick.</summary>
        public float AreaMultiplier { get; set; } = 1f;

        /// <summary>The permanent upgrades, for the effects that are not player stats (health pickups, XP).</summary>
        public UpgradeTotals Upgrades { get; set; } = UpgradeTotals.None;

        /// <summary>Seconds of gameplay ticked in this run.</summary>
        public float RunTime { get; private set; }

        /// <summary>Enemies the player defeated; despawned and cleared enemies do not count.</summary>
        public int Kills { get; private set; }

        /// <summary>The run's numbers for the Results screen; final once the run has ended.</summary>
        public RunSummary Summarize(float bossTime, int victoryReward)
        {
            return new RunSummary(Controller.Outcome == RunOutcome.Victory, RunTime, bossTime, Kills, Progress.RunGold, victoryReward);
        }

        /// <summary>Ends the run as a defeat, except in the victory moment: that run is already won.</summary>
        public void Abandon() => Controller.EndRun(IsVictoryPending ? RunOutcome.Victory : RunOutcome.Defeat);

        /// <param name="visibleWorldArea">The camera's visible area in world units, for pickups, ranged enemies and spawning.</param>
        public void Tick(float deltaTime, Rect visibleWorldArea)
        {
            if (Controller.Phase != RunPhase.Playing)
                return;

            // Damage from outside the tick (developer tools) can kill between frames; end before anything simulates.
            if (PlayerHealth.IsDead)
            {
                Controller.EndRun(RunOutcome.Defeat);
                return;
            }

            RunTime += deltaTime;
            m_View = visibleWorldArea;
            Vector2 playerPrevious = m_Movement.Position;
            m_Movement.Tick(deltaTime);
            if (World != null)
                m_Movement.Position = World.Resolve(m_Movement.Position, m_Movement.CollisionRadius, confined: true);
            PlayerHealth.Tick(deltaTime);
            Vector2 playerPosition = m_Movement.Position;
            Enemies.Tick(new EnemyTickContext(playerPosition, Enemies.ActiveEnemies, PlayerHealth, RunTime, World, visibleWorldArea, Shots, Hazards, World?.Arena, Enemies),
                deltaTime);
            // Right after the enemies, so a shot or hazard that kills ends the frame like contact damage does.
            Shots?.Tick(playerPrevious, playerPosition, m_Movement.CollisionRadius, PlayerHealth, deltaTime);
            Hazards?.Tick(playerPosition, m_Movement.CollisionRadius, PlayerHealth, deltaTime);

            // A run end takes precedence over anything the rest of the frame would grant.
            if (PlayerHealth.IsDead)
            {
                Controller.EndRun(RunOutcome.Defeat);
                return;
            }

            Skills.Tick(new SkillTickContext(playerPosition, m_Movement.FacingDirection, Enemies, RunTime, DamageMultiplier,
                Projectiles, m_Random, CooldownMultiplier, AreaMultiplier), deltaTime);
            Projectiles?.Tick(Enemies, RunTime, deltaTime, playerPosition);
            Effects?.Tick(Enemies, RunTime);
            AddXp(WithXpBonus(Pickups.Tick(new PickupTickContext(playerPosition, visibleWorldArea), deltaTime, out int healthCollected)));
            // Collected even at full health; the excess is wasted.
            if (healthCollected > 0)
            {
                Events.RaiseHealthCollected();
                PlayerHealth.Heal(PlayerHealth.Maximum * (Progress.Economy.HealthPickupFraction + Upgrades[UpgradeEffect.HealthPickupPercent]) * healthCollected);
            }

            Enemies.RemoveDead(m_OnEnemyKilled);
            if (m_BossFell && HasWon())
                BeginVictory();
            m_BossFell = false;

            if (IsVictoryPending)
            {
                m_VictorySecondsLeft -= deltaTime;
                if (m_VictorySecondsLeft <= 0f)
                    Controller.EndRun(RunOutcome.Victory);
                return;
            }

            // After the kills, so the refill sees this frame's deaths; the cull is the step 8 distance check.
            Spawner?.Tick(RunTime, deltaTime, playerPosition, visibleWorldArea);
            Encounter?.TickCalm(RunTime, deltaTime, playerPosition, visibleWorldArea, Pickups, Progress);
            Encounter?.Tick(deltaTime, playerPosition, visibleWorldArea);

            if (PlayerHealth.IsDead)
                Controller.EndRun(RunOutcome.Defeat);
        }

        /// <summary>Jumps the run time forward (developer tools' "+1 min"); due swarms then fire one per tick.</summary>
        public void SkipTime(float seconds)
        {
            if (seconds > 0f)
                RunTime += seconds;
        }

        /// <summary>
        /// The single path for gaining XP, used by pickup collection and developer tools. Raises
        /// <see cref="RunEvents.LevelGained"/> once per level gained. Returns the number of levels gained.
        /// </summary>
        public int AddXp(int amount)
        {
            int gained = Progress.AddXp(amount);
            for (int level = Progress.Level - gained + 1; level <= Progress.Level; level++)
                Events.RaiseLevelGained(level);

            return gained;
        }

        // Carries the fraction over, so a small bonus on pickups of 1 XP is not lost to rounding.
        private int WithXpBonus(int amount)
        {
            m_XpFraction += amount * Upgrades[UpgradeEffect.XpPercent];
            int extra = Mathf.FloorToInt(m_XpFraction + 1e-4f);
            m_XpFraction -= extra;
            return amount + extra;
        }

        public bool IsVictoryPending { get; private set; }

        /// <summary>Removes every enemy, shot and hazard without rewards and ends a stage boss fight (developer Clear).</summary>
        public void ClearEnemies()
        {
            Enemies.DespawnAll();
            Spawner?.Bosses.Prune();
            Shots?.DespawnAll();
            Hazards?.DespawnAll();
            Encounter?.End();
        }

        // Asked only when a boss was killed: a cleared boss is not defeated, so clearing never wins.
        private bool HasWon() => !IsVictoryPending && Spawner != null && Spawner.Bosses.Defeated(EnemyRole.StageBoss) > 0 && Spawner.Bosses.Living.Count == 0;

        private void BeginVictory()
        {
            IsVictoryPending = true;
            m_VictorySecondsLeft = k_VictorySeconds;
            PlayerHealth.IsInvulnerable = true;
            ClearEnemies();
        }

        private void OnBossSpawned(Enemy boss)
        {
            if (boss.Definition.Role == EnemyRole.StageBoss)
                Encounter.Begin(boss, m_Movement.Position, m_View);
        }

        private void OnEnemyKilled(Enemy enemy)
        {
            Kills++;
            EnemyDefinition definition = enemy.Definition;
            Events.RaiseEnemyKilled(definition, enemy.Position);
            if (definition.Role != EnemyRole.Ordinary)
            {
                m_BossFell = true;
                Spawner?.OnBossKilled(enemy, RunTime);
            }

            enemy.NotifyKilled(Hazards);
            Pickups.Spawn(enemy.XpReward, enemy.Position);
            if (definition.GivesLevel)
                AddXp(Progress.XpToNextLevel); // what the level already has stays
            // Once the stage boss is here only bosses give Gold, so its fight cannot be farmed.
            bool givesGold = definition.Role != EnemyRole.Ordinary || Encounter == null || !Encounter.IsActive;
            if (givesGold && enemy.GoldAmount > 0 && m_Random.NextDouble() < enemy.GoldChance)
                Progress.AddRunGold(enemy.GoldAmount);
            // Kills per minute grow during a run; without the interval the late minutes would overflow with health.
            bool isOrdinary = definition.Role == EnemyRole.Ordinary && !enemy.IsElite;
            if ((!isOrdinary || RunTime >= m_NextHealthDrop) && m_Random.NextDouble() < enemy.HealthDropChance)
            {
                Pickups.SpawnHealth(enemy.Position);
                if (isOrdinary)
                    m_NextHealthDrop = RunTime + Progress.Economy.HealthPickupInterval;
            }
        }
    }
}
