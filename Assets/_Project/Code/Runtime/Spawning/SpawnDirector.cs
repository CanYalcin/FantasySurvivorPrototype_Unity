using System;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// Runs a stage's spawn schedule (TECHNICAL_DESIGN.md, Section 7.5): culls distant off-screen enemies without
    /// rewards, brings far bosses back, fires due bosses and swarms, and refills the living count toward the minute target
    /// at a capped rate, with the minute's strength multipliers. Owned by <see cref="RunSession"/> and ticked after the kills are resolved.
    /// </summary>
    /// <remarks>
    /// A swarm always spawns in full, even at the cap (user decision); refill then waits until the living total is back
    /// below both the target and the cap. Bosses and elites ignore the cap, are never culled and are not part of the living count;
    /// killing one starts a breather, so the rest comes after the peak (user decision).
    /// </remarks>
    public sealed class SpawnDirector
    {
        private const float k_SpawnMargin = 1f;

        // The refill around a running player: most enemies ahead, the rest beside, spread along the edge (user decision).
        // Along the view's short axis an enemy ahead comes into view only about half a second before it touches the player,
        // so fewer come from there, and none from the middle of that edge.
        private const float k_RunningSpeed = 1f;
        private const float k_AheadShare = 0.7f;
        private const float k_AheadShareShortAxis = 0.4f;
        private const float k_ShortAxisClearMiddle = 0.2f;
        private const float k_RefillGap = 1.5f;
        private const int k_RefillAttempts = 8;

        private readonly SpawnSchedule m_Schedule;
        private readonly EnemySystem m_Enemies;
        private readonly StageWorld m_World;
        private readonly System.Random m_Random;
        private readonly Func<EnemyDefinition, int> m_CountLiving;
        private readonly Vector2[] m_RecentRefills = new Vector2[k_RefillAttempts];
        private Vector2? m_LastPlayer;
        private int m_RefillCount;
        private int m_NextSwarm;
        private int m_NextBoss;
        private float m_BossBreatherStart = float.NegativeInfinity;
        private float m_Refill;
        private float m_CrowdDamage = 1f;

        public SpawnDirector(SpawnSettings settings, EnemySystem enemies, StageWorld world, System.Random random)
        {
            m_Schedule = new SpawnSchedule(settings);
            m_Enemies = enemies ?? throw new ArgumentNullException(nameof(enemies));
            m_World = world ?? throw new ArgumentNullException(nameof(world));
            m_Random = random ?? throw new ArgumentNullException(nameof(random));
            m_CountLiving = CountLiving; // cached, so a refill allocates nothing
        }

        public BossTracker Bosses { get; } = new BossTracker();

        /// <summary>Raised for every boss that arrives, scheduled or from the developer tools, before its escorts.</summary>
        public event Action<Enemy> BossSpawned;

        /// <summary>Off only through developer tools: then nothing refills, no swarm or boss arrives and nothing is culled or moved.</summary>
        public bool Enabled { get; set; } = true;

        /// <summary>While true the stage's refill and swarms wait; <see cref="StageBossEncounter"/> runs the crowd.</summary>
        internal bool IsEncounterActive { get; set; }

        /// <summary>While true a due stage boss waits, and nothing refills; <see cref="StageBossEncounter"/> lets it come.</summary>
        internal bool HoldsStageBoss { get; set; }

        /// <summary>The stage boss is due but held.</summary>
        public bool IsStageBossWaiting { get; private set; }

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
            Bosses.Prune();
            Target = m_Schedule.TargetAlive(runTime, m_BossBreatherStart);
            m_Schedule.Multipliers(runTime, out float health, out float damage);
            HealthMultiplier = health;
            DamageMultiplier = damage;
            m_CrowdDamage = IsEncounterActive ? 1f : m_Schedule.CrowdDamage(runTime);
            Vector2 playerMove = player - (m_LastPlayer ?? player);
            m_LastPlayer = player;
            if (!Enabled)
                return;

            Cull(player, playerMove, view);
            IsStageBossWaiting = HoldsStageBoss && m_Schedule.IsBossDue(m_NextBoss, runTime, EnemyRole.StageBoss);
            if (IsStageBossWaiting)
                return;

            SpawnDueBoss(runTime, view);

            if (IsEncounterActive)
                return;

            if (m_Schedule.TryTakeDueSwarm(ref m_NextSwarm, runTime, out SwarmEvent swarm))
                SpawnSwarm(swarm, player, view);

            bool running = playerMove.sqrMagnitude > k_RunningSpeed * k_RunningSpeed * deltaTime * deltaTime;
            Refill(runTime, deltaTime, view, running ? playerMove : Vector2.zero);
        }

        /// <summary>Lets the held stage boss come now.</summary>
        internal void ReleaseStageBoss(float runTime, Rect view)
        {
            HoldsStageBoss = false;
            IsStageBossWaiting = false;
            SpawnDueBoss(runTime, view);
        }

        private void SpawnDueBoss(float runTime, Rect view)
        {
            if (!m_Schedule.TryTakeDueBoss(ref m_NextBoss, runTime, out BossEvent boss) || boss.Enemy == null)
                return;

            Enemy arrived = SpawnBoss(boss.Enemy, view);
            SpawnEscorts(boss.Escorts, view, arrived != null ? arrived.Position - view.center : Vector2.zero);
        }

        /// <summary>Spawns and tracks a boss just off-screen, at the current minute's strength. The schedule and the developer tools use it.</summary>
        public Enemy SpawnBoss(EnemyDefinition definition, Rect view)
        {
            Enemy boss = m_Enemies.Spawn(definition,
                m_World.FindSpawnPoint(view, k_SpawnMargin, definition.CollisionRadius, m_Random, confined: true),
                HealthMultiplier, DamageMultiplier);
            if (boss != null)
            {
                Bosses.Track(boss);
                BossSpawned?.Invoke(boss);
            }

            return boss;
        }

        /// <summary>Spawns a boss now with the escorts of its first arrival on the schedule (developer tools).</summary>
        public Enemy SpawnScheduledBoss(EnemyDefinition definition, Rect view)
        {
            Enemy boss = SpawnBoss(definition, view);
            int index = Array.FindIndex(m_Schedule.Settings.Bosses, b => b.Enemy == definition);
            if (boss != null && index >= 0)
                SpawnEscorts(m_Schedule.Settings.Bosses[index].Escorts, view, boss.Position - view.center);
            return boss;
        }

        /// <summary>Spawns elites just off-screen, on the side of <paramref name="towards"/> (their boss), at the minute's strength.</summary>
        public void SpawnEscorts(Escort[] escorts, Rect view, Vector2 towards)
        {
            if (escorts == null)
                return;

            foreach (Escort escort in escorts)
            {
                for (int i = 0; i < escort.Count && escort.Enemy != null; i++)
                    m_Enemies.Spawn(escort.Enemy, m_World.FindSpawnPoint(view, k_SpawnMargin, escort.Enemy.CollisionRadius, m_Random, towards),
                        HealthMultiplier, DamageMultiplier, elite: true);
            }
        }

        /// <summary>Called by <see cref="RunSession"/> when a non-ordinary enemy is killed: the breather starts.</summary>
        public void OnBossKilled(Enemy boss, float runTime)
        {
            if (Bosses.OnKilled(boss))
                m_BossBreatherStart = runTime;
        }

        private void Cull(Vector2 player, Vector2 playerMove, Rect view)
        {
            float margin = m_Schedule.Settings.DespawnMargin;
            var kept = new Rect(view.xMin - margin, view.yMin - margin, view.width + 2f * margin, view.height + 2f * margin);
            float distance = m_Schedule.Settings.DespawnDistance;
            float distanceSqr = distance * distance;
            float relocation = m_Schedule.Settings.RelocationDistance;
            float relocationSqr = relocation * relocation;
            IReadOnlyList<Enemy> active = m_Enemies.ActiveEnemies;
            // Backwards: Despawn swap-removes outside the enemy tick, moving only enemies already checked.
            for (int i = active.Count - 1; i >= 0; i--)
            {
                Enemy enemy = active[i];
                if (view.Contains(enemy.Position))
                {
                    enemy.AwaitsView = false;
                    continue;
                }

                float sqrDistance = (enemy.Position - player).sqrMagnitude;
                if (enemy.Definition.Role != EnemyRole.Ordinary || enemy.IsElite)
                {
                    // Keeps its health and behaviour state. Only a teleport starts from off screen, and it lands where it was marked.
                    // Ahead of a running player: behind them it would be outrun again without ever coming into view.
                    if (sqrDistance > relocationSqr)
                        enemy.Position = m_World.FindSpawnPoint(view, k_SpawnMargin, enemy.CollisionRadius, m_Random, playerMove, confined: true);
                }
                else if (enemy.AwaitsView || IsEncounterActive ? sqrDistance > distanceSqr : !kept.Contains(enemy.Position))
                {
                    m_Enemies.Despawn(enemy);
                }
            }
        }

        private int CountLiving(EnemyDefinition definition)
        {
            IReadOnlyList<Enemy> active = m_Enemies.ActiveEnemies;
            int count = 0;
            for (int i = 0; i < active.Count; i++)
            {
                if (ReferenceEquals(active[i].Definition, definition))
                    count++;
            }

            return count;
        }

        /// <summary>Living enemies without bosses and elites.</summary>
        internal int OrdinaryCount => m_Enemies.ActiveCount - Bosses.Living.Count - m_Enemies.EliteCount;

        private void Refill(float runTime, float deltaTime, Rect view, Vector2 running)
        {
            SpawnSettings settings = m_Schedule.Settings;
            // At most one second's worth banked, so an idle stretch never turns into a flood.
            m_Refill = Mathf.Min(m_Refill + settings.RefillPerSecond * deltaTime, settings.RefillPerSecond);
            while (m_Refill >= 1f && OrdinaryCount < Target && OrdinaryCount < settings.MaxAlive)
            {
                EnemyDefinition enemy = m_Schedule.PickEnemy(runTime, m_Random, Target, m_CountLiving, Bosses.Living.Count > 0);
                if (enemy == null)
                    break;

                Vector2 point = running == Vector2.zero
                    ? m_World.FindSpawnPoint(view, k_SpawnMargin, enemy.CollisionRadius, m_Random)
                    : RefillPoint(running, enemy.CollisionRadius, view);
                m_Enemies.Spawn(enemy, point, HealthMultiplier, DamageMultiplier * m_CrowdDamage);
                m_Refill -= 1f;
            }
        }

        // Just outside the edge the player runs toward (along the stronger axis) or one of the two beside it, anywhere along
        // it and apart from the last ones. Never behind: those would be outrun at once.
        private Vector2 RefillPoint(Vector2 running, float radius, Rect view)
        {
            bool horizontal = Mathf.Abs(running.x) >= Mathf.Abs(running.y);
            Vector2 ahead = horizontal ? new Vector2(Mathf.Sign(running.x), 0f) : new Vector2(0f, Mathf.Sign(running.y));
            Vector2 half = view.size * 0.5f + Vector2.one * (k_SpawnMargin + radius);
            Vector2 best = default;
            float bestGap = -1f;
            bool shortAxis = horizontal ? view.width < view.height : view.height < view.width;
            float aheadShare = shortAxis ? k_AheadShareShortAxis : k_AheadShare;
            Vector2 side = RefillSide(ahead, aheadShare);
            for (int i = 0; i < k_RefillAttempts && bestGap < k_RefillGap; i++)
            {
                // Along the edge within the view, so that a point beside is not also behind or ahead.
                float along = (float)m_Random.NextDouble() - 0.5f;
                if (shortAxis)
                    along = side == ahead
                        ? Mathf.Sign(along) * Mathf.Lerp(k_ShortAxisClearMiddle * 0.5f, 0.5f, Mathf.Abs(along) * 2f)
                        : Mathf.Abs(along) * (ahead.x + ahead.y); // the front half
                Vector2 point = view.center + Vector2.Scale(side, half)
                    + (side.x != 0f ? new Vector2(0f, along * view.height) : new Vector2(along * view.width, 0f));
                if (!m_World.IsValidSpawn(point, radius))
                {
                    side = RefillSide(ahead, aheadShare); // an obstacle, or the map ends on that side
                    continue;
                }

                float gap = GapToRecentRefills(point);
                if (gap > bestGap)
                {
                    bestGap = gap;
                    best = point;
                }
            }

            if (bestGap < 0f) // the map ends there
                best = m_World.FindSpawnPoint(view, k_SpawnMargin, radius, m_Random);
            m_RecentRefills[m_RefillCount++ % m_RecentRefills.Length] = best;
            return best;
        }

        private Vector2 RefillSide(Vector2 ahead, float aheadShare)
        {
            double roll = m_Random.NextDouble();
            return roll < aheadShare ? ahead : (roll < (1f + aheadShare) * 0.5f ? 1f : -1f) * new Vector2(ahead.y, ahead.x);
        }

        private float GapToRecentRefills(Vector2 point)
        {
            float sqr = float.MaxValue;
            for (int i = 0; i < Mathf.Min(m_RefillCount, m_RecentRefills.Length); i++)
                sqr = Mathf.Min(sqr, (m_RecentRefills[i] - point).sqrMagnitude);
            return Mathf.Sqrt(sqr);
        }

        /// <summary>Spawns one enemy just off-screen at the minute's strength.</summary>
        internal void SpawnOrdinary(EnemyDefinition enemy, Rect view)
        {
            m_Enemies.Spawn(enemy, m_World.FindSpawnPoint(view, k_SpawnMargin, enemy.CollisionRadius, m_Random), HealthMultiplier, DamageMultiplier);
        }

        internal void SpawnSwarm(in SwarmEvent swarm, Vector2 player, Rect view)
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

            Enemy spawned = m_Enemies.Spawn(enemy, point, HealthMultiplier, DamageMultiplier * m_CrowdDamage);
            if (spawned != null)
                spawned.AwaitsView = true;
        }

        private bool IsUsable(Vector2 point, float radius, Rect view) => !view.Contains(point) && m_World.IsValidSpawn(point, radius);
    }
}
