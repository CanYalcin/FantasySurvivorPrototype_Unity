using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// Pure rules over a stage's <see cref="SpawnSettings"/> (TECHNICAL_DESIGN.md, Section 7.5): the target living count
    /// for a run time (breathers included), the strength threshold in force, the swarms that are due, and the weighted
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
        public int TargetAlive(float runTime)
        {
            int[] table = m_Settings.TargetAlivePerMinute;
            if (table.Length == 0)
                return 0;

            int target = table[Mathf.Clamp(Mathf.FloorToInt(runTime / 60f), 0, table.Length - 1)];
            return InBreather(runTime) ? Mathf.CeilToInt(target * m_Settings.BreatherFactor) : target;
        }

        /// <summary>True for <c>BreatherSeconds</c> after each swarm and after each threshold that starts one.</summary>
        public bool InBreather(float runTime)
        {
            float length = m_Settings.BreatherSeconds;
            foreach (SwarmEvent swarm in m_Settings.Swarms)
            {
                if (runTime >= swarm.TimeSeconds && runTime < swarm.TimeSeconds + length)
                    return true;
            }

            foreach (EnemyTier tier in m_Settings.Tiers)
            {
                if (tier.StartsBreather && runTime >= tier.TimeSeconds && runTime < tier.TimeSeconds + length)
                    return true;
            }

            return false;
        }

        /// <summary>The multipliers of the latest threshold reached; 1 and 1 before the first.</summary>
        public void Multipliers(float runTime, out float health, out float damage)
        {
            health = 1f;
            damage = 1f;
            foreach (EnemyTier tier in m_Settings.Tiers)
            {
                if (runTime < tier.TimeSeconds)
                    break;

                health = tier.HealthMultiplier;
                damage = tier.DamageMultiplier;
            }
        }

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

        /// <summary>An enemy from the entries active at <paramref name="runTime"/>, picked by weight; null if none is active.</summary>
        public EnemyDefinition PickEnemy(float runTime, System.Random random)
        {
            float total = 0f;
            foreach (SpawnEntry entry in m_Settings.Entries)
            {
                if (IsActive(entry, runTime))
                    total += entry.Weight;
            }

            if (total <= 0f)
                return null;

            float roll = (float)random.NextDouble() * total;
            SpawnEntry last = default;
            foreach (SpawnEntry entry in m_Settings.Entries)
            {
                if (!IsActive(entry, runTime))
                    continue;

                last = entry;
                roll -= entry.Weight;
                if (roll < 0f)
                    return entry.Enemy;
            }

            return last.Enemy;
        }

        private static bool IsActive(in SpawnEntry entry, float runTime) =>
            entry.Weight > 0f && runTime >= entry.FromSeconds && runTime < entry.ToSeconds;
    }
}
