using System;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// Runs a stage's spawn schedule (TECHNICAL_DESIGN.md, Section 7.5): culls distant off-screen enemies without
    /// rewards, fires due swarms in full, and refills the living count toward the minute target at a capped rate, with
    /// the strength threshold's multipliers. Owned by <see cref="RunSession"/> and ticked after the kills are resolved.
    /// </summary>
    /// <remarks>
    /// A swarm always spawns in full, even at the cap (user decision); refill then waits until the living total is back
    /// below both the target and the cap. Every enemy is ordinary in this slice; bosses (4c) are never culled.
    /// </remarks>
    public sealed class SpawnDirector
    {
        private const float k_SpawnMargin = 1f;

        private readonly SpawnSchedule m_Schedule;
        private readonly EnemySystem m_Enemies;
        private readonly StageWorld m_World;
        private readonly System.Random m_Random;
        private int m_NextSwarm;
        private float m_Refill;

        public SpawnDirector(SpawnSettings settings, EnemySystem enemies, StageWorld world, System.Random random)
        {
            m_Schedule = new SpawnSchedule(settings);
            m_Enemies = enemies ?? throw new ArgumentNullException(nameof(enemies));
            m_World = world ?? throw new ArgumentNullException(nameof(world));
            m_Random = random ?? throw new ArgumentNullException(nameof(random));
        }

        /// <summary>Off only through developer tools: then nothing refills, no swarm fires and nothing is culled.</summary>
        public bool Enabled { get; set; } = true;

        /// <summary>The living-count target at the last tick, breathers included.</summary>
        public int Target { get; private set; }

        public float HealthMultiplier { get; private set; } = 1f;
        public float DamageMultiplier { get; private set; } = 1f;

        /// <summary>The time of the next swarm, or positive infinity when none is left.</summary>
        public float NextSwarmTime
        {
            get
            {
                SwarmEvent[] swarms = m_Schedule.Settings.Swarms;
                return m_NextSwarm < swarms.Length ? swarms[m_NextSwarm].TimeSeconds : float.PositiveInfinity;
            }
        }

        public int MaxAlive => m_Schedule.Settings.MaxAlive;

        public void Tick(float runTime, float deltaTime, Vector2 player, Rect view)
        {
            Target = m_Schedule.TargetAlive(runTime);
            m_Schedule.Multipliers(runTime, out float health, out float damage);
            HealthMultiplier = health;
            DamageMultiplier = damage;
            if (!Enabled)
                return;

            Cull(player, view);

            if (m_Schedule.TryTakeDueSwarm(ref m_NextSwarm, runTime, out SwarmEvent swarm))
                SpawnSwarm(swarm, player, view);

            Refill(runTime, deltaTime, view);
        }

        private void Cull(Vector2 player, Rect view)
        {
            float distance = m_Schedule.Settings.DespawnDistance;
            float distanceSqr = distance * distance;
            IReadOnlyList<Enemy> active = m_Enemies.ActiveEnemies;
            // Backwards: Despawn swap-removes outside the enemy tick, moving only enemies already checked.
            for (int i = active.Count - 1; i >= 0; i--)
            {
                Enemy enemy = active[i];
                if (!view.Contains(enemy.Position) && (enemy.Position - player).sqrMagnitude > distanceSqr)
                    m_Enemies.Despawn(enemy);
            }
        }

        private void Refill(float runTime, float deltaTime, Rect view)
        {
            SpawnSettings settings = m_Schedule.Settings;
            // At most one second's worth banked, so an idle stretch never turns into a flood.
            m_Refill = Mathf.Min(m_Refill + settings.RefillPerSecond * deltaTime, settings.RefillPerSecond);
            while (m_Refill >= 1f && m_Enemies.ActiveCount < Target && m_Enemies.ActiveCount < settings.MaxAlive)
            {
                EnemyDefinition enemy = m_Schedule.PickEnemy(runTime, m_Random);
                if (enemy == null)
                    break;

                m_Enemies.Spawn(enemy, m_World.FindSpawnPoint(view, k_SpawnMargin, enemy.CollisionRadius, m_Random),
                    HealthMultiplier, DamageMultiplier);
                m_Refill -= 1f;
            }
        }

        private void SpawnSwarm(in SwarmEvent swarm, Vector2 player, Rect view)
        {
            if (swarm.Enemy == null)
                return;

            float radius = swarm.Enemy.CollisionRadius;
            if (swarm.Kind == SwarmKind.Ring)
            {
                float distance = view.size.magnitude * 0.5f + k_SpawnMargin;
                float start = (float)m_Random.NextDouble() * 2f * Mathf.PI;
                for (int i = 0; i < swarm.Count; i++)
                {
                    float angle = start + i * 2f * Mathf.PI / swarm.Count;
                    TrySpawnAt(swarm.Enemy, player + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance, radius, view);
                }

                return;
            }

            // Stampede: a band just outside one random edge, within ±40% of that edge's length.
            int side = m_Random.Next(4);
            for (int i = 0; i < swarm.Count; i++)
            {
                float along = ((float)m_Random.NextDouble() * 0.8f - 0.4f);
                float outward = 1f + (float)m_Random.NextDouble() * 2f;
                Vector2 point;
                switch (side)
                {
                    case 0: point = new Vector2(view.xMin - outward, view.center.y + along * view.height); break;
                    case 1: point = new Vector2(view.xMax + outward, view.center.y + along * view.height); break;
                    case 2: point = new Vector2(view.center.x + along * view.width, view.yMin - outward); break;
                    default: point = new Vector2(view.center.x + along * view.width, view.yMax + outward); break;
                }

                TrySpawnAt(swarm.Enemy, point, radius, view);
            }
        }

        // Like FindSpawnPoint at the area edge: only the axis that leaves the area is mirrored across the view centre,
        // so a stampede keeps its side and a ring keeps its spread. A point blocked by an obstacle is pushed out instead,
        // and anything still unusable is dropped.
        private void TrySpawnAt(EnemyDefinition enemy, Vector2 point, float radius, Rect view)
        {
            Vector2 half = m_World.AreaSize * 0.5f - new Vector2(radius, radius);
            if (Mathf.Abs(point.x) > half.x)
                point.x = 2f * view.center.x - point.x;
            if (Mathf.Abs(point.y) > half.y)
                point.y = 2f * view.center.y - point.y;

            if (!IsUsable(point, radius, view))
            {
                point = m_World.Resolve(point, radius);
                if (!IsUsable(point, radius, view))
                    return;
            }

            m_Enemies.Spawn(enemy, point, HealthMultiplier, DamageMultiplier);
        }

        private bool IsUsable(Vector2 point, float radius, Rect view) => !view.Contains(point) && m_World.IsValidSpawn(point, radius);
    }
}
