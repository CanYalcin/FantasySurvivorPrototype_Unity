using System;

namespace Game.Runtime
{
    /// <summary>
    /// One run's gameplay: created by <see cref="StageRoot"/> for a single run and ticked by it
    /// (TECHNICAL_DESIGN.md, Section 6).
    /// </summary>
    /// <remarks>
    /// Tick order so far: 1–2. player input and movement, 3. enemies. Later systems (skills, projectiles,
    /// pickups, resolution, run checks) are inserted in the agreed order as they are implemented.
    /// </remarks>
    public sealed class RunSession
    {
        private readonly PlayerMovement m_Player;

        public RunSession(PlayerMovement player, EnemySystem enemies)
        {
            m_Player = player != null ? player : throw new ArgumentNullException(nameof(player));
            Enemies = enemies ?? throw new ArgumentNullException(nameof(enemies));
        }

        public EnemySystem Enemies { get; }

        public void Tick(float deltaTime)
        {
            m_Player.Tick(deltaTime);
            Enemies.Tick(new EnemyTickContext(m_Player.Position, Enemies.ActiveEnemies), deltaTime);
        }
    }
}
