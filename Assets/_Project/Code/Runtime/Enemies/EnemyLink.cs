namespace Game.Runtime
{
    /// <summary>
    /// A reference to one life of a pooled enemy (TECHNICAL_DESIGN.md, Section 7.4): the spawn serial tells the enemy apart
    /// from a later one that reuses its instance.
    /// </summary>
    internal readonly struct EnemyLink
    {
        private readonly Enemy m_Enemy;
        private readonly int m_Serial;

        public EnemyLink(Enemy enemy)
        {
            m_Enemy = enemy;
            m_Serial = enemy != null ? enemy.SpawnSerial : 0;
        }

        /// <summary>True when there was an enemy and it died, despawned or was reused.</summary>
        public bool IsGone => m_Enemy is not null && (!m_Enemy.IsActive || m_Enemy.IsDead || m_Enemy.SpawnSerial != m_Serial);
    }
}
