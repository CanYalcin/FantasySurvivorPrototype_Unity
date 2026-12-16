using System;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// The stage boss fight (TECHNICAL_DESIGN.md, Section 7.5). Before it, all XP on the ground is collected, the level-ups
    /// are chosen and a calm passes. Then it raises the ring of fire, which burns most of the crowd, and
    /// then keeps its own small crowd and waves instead of the stage's spawning, until the fight ends. At half the boss's
    /// health the ring shrinks.
    /// </summary>
    /// <remarks>
    /// Owned by <see cref="RunSession"/>, which begins it when a stage boss arrives and ticks it after the spawn director.
    /// Burnt enemies are removed like culled ones: no rewards, no events, no explosions.
    /// </remarks>
    public sealed class StageBossEncounter
    {
        private const float k_SpawnMargin = 1f;

        private readonly StageBossSettings m_Settings;
        private readonly SpawnDirector m_Director;
        private readonly EnemySystem m_Enemies;
        private readonly StageWorld m_World;
        private readonly System.Random m_Random;
        private readonly SpawnSchedule m_Crowd;
        private readonly List<Enemy> m_Survivors = new List<Enemy>(128);
        private Enemy m_Boss;
        private float m_Refill;
        private float m_NextWave;
        private int m_WaveCount;
        private bool m_PulledXp;
        private float m_CalmLeft;

        public StageBossEncounter(StageBossSettings settings, SpawnDirector director, EnemySystem enemies, StageWorld world, System.Random random)
        {
            m_Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            m_Director = director ?? throw new ArgumentNullException(nameof(director));
            m_Enemies = enemies ?? throw new ArgumentNullException(nameof(enemies));
            m_World = world ?? throw new ArgumentNullException(nameof(world));
            m_Random = random ?? throw new ArgumentNullException(nameof(random));
            m_Crowd = new SpawnSchedule(new SpawnSettings { Entries = settings.Entries });
            m_Director.HoldsStageBoss = true;
        }

        public bool IsActive { get; private set; }

        /// <summary>Runs the calm while the stage boss is due, and then lets it come. Level-ups pause the run, so they take no time.</summary>
        public void TickCalm(float runTime, float deltaTime, Vector2 player, Rect view, PickupSystem pickups, RunState progress)
        {
            if (!m_Director.IsStageBossWaiting || !m_Director.Enabled)
                return;

            if (!m_PulledXp)
            {
                m_PulledXp = true;
                m_CalmLeft = m_Settings.CalmSeconds;
                pickups.PullAllXp(player);
            }

            if (pickups.IsPullingAll || progress.PendingLevelUps > 0)
            {
                m_CalmLeft = m_Settings.CalmSeconds; // also for a level-up in the middle of the calm
                return;
            }

            m_CalmLeft -= deltaTime;
            if (m_CalmLeft <= 0f)
                m_Director.ReleaseStageBoss(runTime, view);
        }

        public void Begin(Enemy boss, Vector2 player, Rect view)
        {
            if (IsActive)
                return;

            IsActive = true;
            m_Director.IsEncounterActive = true;
            m_Boss = boss;
            m_Refill = 0f;
            m_NextWave = m_Settings.WaveIntervalSeconds;
            m_WaveCount = 0;

            Circle arena = m_World.RaiseArena(player, m_Settings.RingRadius);
            boss.JumpTo(m_World.Resolve(boss.Position, boss.CollisionRadius, confined: true));
            BurnCrowd(arena, player);
            foreach (Enemy other in m_Director.Bosses.Living)
            {
                if (!ReferenceEquals(other, boss) && (other.Position - arena.Centre).sqrMagnitude > arena.Radius * arena.Radius)
                    other.JumpTo(m_World.FindSpawnPoint(view, k_SpawnMargin, other.CollisionRadius, m_Random, confined: true));
            }
        }

        public void Tick(float deltaTime, Vector2 player, Rect view)
        {
            if (!IsActive)
                return;

            ShrinkRing(deltaTime);
            if (!m_Director.Enabled)
                return;

            m_Refill = Mathf.Min(m_Refill + m_Settings.RefillPerSecond * deltaTime, m_Settings.RefillPerSecond);
            while (m_Refill >= 1f && m_Director.OrdinaryCount < m_Settings.TargetAlive)
            {
                EnemyDefinition enemy = m_Crowd.PickEnemy(0f, m_Random);
                if (enemy == null)
                    break;

                m_Director.SpawnOrdinary(enemy, view);
                m_Refill -= 1f;
            }

            m_NextWave -= deltaTime;
            if (m_NextWave > 0f || m_Settings.Waves.Length == 0)
                return;

            m_NextWave += m_Settings.WaveIntervalSeconds;
            if (m_Director.OrdinaryCount <= m_Settings.SkipWaveAbove)
                m_Director.SpawnSwarm(m_Settings.Waves[m_WaveCount++ % m_Settings.Waves.Length], player, view);
        }

        /// <summary>The ring falls and the stage's own spawning goes on.</summary>
        public void End()
        {
            if (!IsActive)
                return;

            IsActive = false;
            m_Director.IsEncounterActive = false;
            m_World.LowerArena();
        }

        private void ShrinkRing(float deltaTime)
        {
            // While the boss is gone the ring waits, or it would move the landing spot away from its mark.
            if (m_World.Arena == null || m_Boss.IsHidden || m_Boss.CurrentHealth > m_Boss.MaxHealth * m_Settings.ShrinkAtHealth)
                return;

            float speed = (m_Settings.RingRadius - m_Settings.ShrunkRingRadius) / m_Settings.ShrinkSeconds;
            m_World.ShrinkArena(Mathf.Max(m_Settings.ShrunkRingRadius, m_World.Arena.Value.Radius - speed * deltaTime));
        }

        private void BurnCrowd(in Circle arena, Vector2 player)
        {
            m_Survivors.Clear();
            IReadOnlyList<Enemy> active = m_Enemies.ActiveEnemies;
            // Backwards: Despawn swap-removes, moving only enemies already checked.
            for (int i = active.Count - 1; i >= 0; i--)
            {
                Enemy enemy = active[i];
                if (enemy.Definition.Role != EnemyRole.Ordinary || enemy.IsElite)
                    continue;

                bool burns = Array.IndexOf(m_Settings.BurnAlways, enemy.Definition) >= 0
                    || (enemy.Position - arena.Centre).sqrMagnitude > arena.Radius * arena.Radius;
                if (burns)
                    m_Enemies.Despawn(enemy);
                else
                    m_Survivors.Add(enemy);
            }

            m_Survivors.Sort((a, b) => (a.Position - player).sqrMagnitude.CompareTo((b.Position - player).sqrMagnitude));
            for (int i = m_Settings.KeepNearest; i < m_Survivors.Count; i++)
                m_Enemies.Despawn(m_Survivors[i]);
            m_Survivors.Clear();
        }
    }
}
