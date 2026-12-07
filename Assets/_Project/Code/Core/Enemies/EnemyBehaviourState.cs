using System;

namespace Game.Core
{
    /// <summary>
    /// Base class for the per-enemy runtime state of an enemy behaviour (TECHNICAL_DESIGN.md, Section 7.4).
    /// </summary>
    /// <remarks>
    /// Each enemy instance holds its own state object, created by <see cref="EnemyBehaviour.CreateState"/> and
    /// recreated whenever the enemy is reused from the pool. Behaviour assets never hold per-enemy state.
    /// </remarks>
    [Serializable]
    public abstract class EnemyBehaviourState
    {
    }
}
