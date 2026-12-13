using Game.Core;

namespace Game.Runtime
{
    /// <summary>
    /// An enemy behaviour that <see cref="EnemySystem"/> ticks against an <see cref="Enemy"/> component
    /// (TECHNICAL_DESIGN.md, Section 7.4).
    /// </summary>
    /// <remarks>
    /// Stateless: the tick receives everything it modifies as parameters and never writes to the behaviour's own
    /// fields. Concrete behaviours derive from this class so that <see cref="EnemyDefinition"/> (Core) can reference
    /// them through the <see cref="EnemyBehaviour"/> base.
    /// </remarks>
    public abstract class EnemyTickBehaviour : EnemyBehaviour
    {
        public abstract void Tick(Enemy enemy, EnemyBehaviourState state, in EnemyTickContext context, float deltaTime);

        /// <summary>Called when the player killed the enemy, just before it is removed; not when it is culled or cleared.</summary>
        public virtual void OnKilled(Enemy enemy, EnemyHazardSystem hazards)
        {
        }
    }
}
