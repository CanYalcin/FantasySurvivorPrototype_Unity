using System.Collections.Generic;
using Game.Core;

namespace Game.Runtime
{
    /// <summary>
    /// The run's living bosses and how many of each role spawned and were defeated (TECHNICAL_DESIGN.md, Section 7.5).
    /// Owned by <see cref="SpawnDirector"/>; the off-screen arrows read it, and the victory check will.
    /// </summary>
    public sealed class BossTracker
    {
        private const int k_RoleCount = (int)EnemyRole.StageBoss + 1;

        private readonly List<Enemy> m_Living = new List<Enemy>(4);

        // Spawn serials, parallel to m_Living: they tell a reused pooled instance apart from the tracked boss.
        private readonly List<int> m_Serials = new List<int>(4);
        private readonly int[] m_Spawned = new int[k_RoleCount];
        private readonly int[] m_Defeated = new int[k_RoleCount];

        public IReadOnlyList<Enemy> Living => m_Living;

        public int Spawned(EnemyRole role) => m_Spawned[(int)role];
        public int Defeated(EnemyRole role) => m_Defeated[(int)role];

        public void Track(Enemy boss)
        {
            m_Living.Add(boss);
            m_Serials.Add(boss.SpawnSerial);
            m_Spawned[(int)boss.Definition.Role]++;
        }

        /// <summary>Counts a tracked boss as defeated and stops tracking it. Returns false if it was not tracked.</summary>
        public bool OnKilled(Enemy boss)
        {
            int index = m_Living.IndexOf(boss);
            if (index < 0)
                return false;

            m_Defeated[(int)boss.Definition.Role]++;
            RemoveAt(index);
            return true;
        }

        /// <summary>Drops bosses that were despawned without being killed (the developer Clear button).</summary>
        public void Prune()
        {
            for (int i = m_Living.Count - 1; i >= 0; i--)
            {
                if (!m_Living[i].IsActive || m_Living[i].SpawnSerial != m_Serials[i])
                    RemoveAt(i);
            }
        }

        private void RemoveAt(int index)
        {
            m_Living.RemoveAt(index);
            m_Serials.RemoveAt(index);
        }
    }
}
