using System;

namespace Game.Runtime
{
    /// <summary>
    /// One run's gameplay: created by <see cref="StageRoot"/> for a single run and ticked by it
    /// (TECHNICAL_DESIGN.md, Section 6).
    /// </summary>
    /// <remarks>
    /// Tick order so far: 1–2. player input, movement and regeneration, 3. enemies (including contact damage),
    /// 8. run checks (defeat). Later systems (skills, projectiles, pickups, resolution) are inserted in the agreed
    /// order as they are implemented. Nothing simulates once the run has ended.
    /// </remarks>
    public sealed class RunSession
    {
        private readonly PlayerMovement m_Movement;

        public RunSession(PlayerMovement movement, PlayerHealth health, EnemySystem enemies)
        {
            m_Movement = movement != null ? movement : throw new ArgumentNullException(nameof(movement));
            PlayerHealth = health != null ? health : throw new ArgumentNullException(nameof(health));
            Enemies = enemies ?? throw new ArgumentNullException(nameof(enemies));
        }

        public PlayerHealth PlayerHealth { get; }
        public EnemySystem Enemies { get; }
        public RunController Controller { get; } = new RunController();

        /// <summary>Seconds of gameplay ticked in this run.</summary>
        public float RunTime { get; private set; }

        public void Tick(float deltaTime)
        {
            if (Controller.State != RunState.Playing)
                return;

            // Damage from outside the tick (developer tools) can kill between frames; end before anything simulates.
            if (PlayerHealth.IsDead)
            {
                Controller.EndRun(RunOutcome.Defeat);
                return;
            }

            RunTime += deltaTime;
            m_Movement.Tick(deltaTime);
            PlayerHealth.Tick(deltaTime);
            Enemies.Tick(new EnemyTickContext(m_Movement.Position, Enemies.ActiveEnemies, PlayerHealth, RunTime), deltaTime);

            // Run checks come last, so a run end takes precedence over anything earned in the same frame.
            if (PlayerHealth.IsDead)
                Controller.EndRun(RunOutcome.Defeat);
        }
    }
}
