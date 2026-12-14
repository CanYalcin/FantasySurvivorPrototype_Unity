using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// Pure rules over a stage's <see cref="SpawnSettings"/> (TECHNICAL_DESIGN.md, Section 7.5): the target living count
    /// for a run time (breathers included), the strength multipliers for that minute, the swarms that are due, and the weighted
    /// enemy pick.
    /// </summary>
    public sealed class SpawnSchedule
    {
        private readonly SpawnSettings m_Settings;

        public SpawnSchedule(SpawnSettings settings)
        {
            m_Settings = settings ?? throw new System.ArgumentNullException(nameof(settings));
        }

        public SpawnSettings Settings => m_Settings;

        /// <summary>The minute table's value, halved (rounded up) during a breather.</summary>
        /// <param name="extraBreatherStart">When the last unscheduled breather (a boss kill) started.</param>
        public int TargetAlive(float runTime, float extraBreatherStart = float.NegativeInfinity)
        {
            int[] table = m_Settings.TargetAlivePerMinute;
            if (table.Length == 0)
                return 0;

            int target = table[Mathf.Clamp(Mathf.FloorToInt(runTime / 60f), 0, table.Length - 1)];
            return InBreather(runTime, extraBreatherStart) ? Mathf.CeilToInt(target * m_Settings.BreatherFactor) : target;
        }

        /// <summary>True for <c>BreatherSeconds</c> after each swarm, each breather time and the extra start.</summary>
        public bool InBreather(float runTime, float extraBreatherStart = float.NegativeInfinity)
        {
            float length = m_Settings.BreatherSeconds;
            if (runTime >= extraBreatherStart && runTime < extraBreatherStart + length)
                return true;

            foreach (SwarmEvent swarm in m_Settings.Swarms)
            {
                if (runTime >= swarm.TimeSeconds && runTime < swarm.TimeSeconds + length)
                    return true;
            }

            foreach (float start in m_Settings.Breathers)
            {
                if (runTime >= start && runTime < start + length)
                    return true;
            }

            return false;
        }

        /// <summary>The health and contact-damage multipliers for new enemies in this minute; 1 when a table is empty.</summary>
        public void Multipliers(float runTime, out float health, out float damage)
        {
            health = ForMinute(m_Settings.HealthPerMinute, runTime);
            damage = ForMinute(m_Settings.DamagePerMinute, runTime);
        }

        /// <summary>The extra damage multiplier of refilled and swarm enemies in this minute.</summary>
        public float CrowdDamage(float runTime) => ForMinute(m_Settings.CrowdDamagePerMinute, runTime);

        private static float ForMinute(float[] table, float runTime) =>
            table.Length == 0 ? 1f : table[Mathf.Clamp(Mathf.FloorToInt(runTime / 60f), 0, table.Length - 1)];

        /// <summary>
        /// Gives the next swarm whose time has come, at most one per call, and advances <paramref name="nextIndex"/> so
        /// each fires exactly once, also after a time skip.
        /// </summary>
        public bool TryTakeDueSwarm(ref int nextIndex, float runTime, out SwarmEvent swarm)
        {
            SwarmEvent[] swarms = m_Settings.Swarms;
            if (nextIndex < swarms.Length && swarms[nextIndex].TimeSeconds <= runTime)
            {
                swarm = swarms[nextIndex++];
                return true;
            }

            swarm = default;
            return false;
        }

        /// <summary>Gives the next boss whose time has come, with the same contract as <see cref="TryTakeDueSwarm"/>.</summary>
        public bool TryTakeDueBoss(ref int nextIndex, float runTime, out BossEvent boss)
        {
            BossEvent[] bosses = m_Settings.Bosses;
            if (nextIndex < bosses.Length && bosses[nextIndex].TimeSeconds <= runTime)
            {
                boss = bosses[nextIndex++];
                return true;
            }

            boss = default;
            return false;
        }

        /// <summary>Whether the next boss has the role and its time has come.</summary>
        public bool IsBossDue(int nextIndex, float runTime, EnemyRole role)
        {
            BossEvent[] bosses = m_Settings.Bosses;
            return nextIndex < bosses.Length && bosses[nextIndex].TimeSeconds <= runTime && bosses[nextIndex].Enemy != null && bosses[nextIndex].Enemy.Role == role;
        }

        /// <summary>
        /// An enemy from the entries active at <paramref name="runTime"/>, picked by weight; null if none is active. Entries
        /// that already reached their share of <paramref name="target"/>, counted by <paramref name="countLiving"/>, are left out,
        /// and so are those that pause during bosses while one lives.
        /// </summary>
        public EnemyDefinition PickEnemy(float runTime, System.Random random, int target = 0, System.Func<EnemyDefinition, int> countLiving = null,
            bool bossLives = false)
        {
            float total = 0f;
            foreach (SpawnEntry entry in m_Settings.Entries)
            {
                if (IsActive(entry, runTime, bossLives) && HasRoom(entry, target, countLiving))
                    total += entry.Weight;
            }

            if (total <= 0f)
                return null;

            float roll = (float)random.NextDouble() * total;
            SpawnEntry last = default;
            foreach (SpawnEntry entry in m_Settings.Entries)
            {
                if (!IsActive(entry, runTime, bossLives) || !HasRoom(entry, target, countLiving))
                    continue;

                last = entry;
                roll -= entry.Weight;
                if (roll < 0f)
                    return entry.Enemy;
            }

            return last.Enemy;
        }

        private static bool HasRoom(in SpawnEntry entry, int target, System.Func<EnemyDefinition, int> countLiving) =>
            entry.MaxShare <= 0f || countLiving == null || countLiving(entry.Enemy) < Mathf.CeilToInt(entry.MaxShare * target);

        private static bool IsActive(in SpawnEntry entry, float runTime, bool bossLives) =>
            entry.Weight > 0f && !(bossLives && entry.NotDuringBosses) && runTime >= entry.FromSeconds && runTime < entry.ToSeconds;
    }
}
