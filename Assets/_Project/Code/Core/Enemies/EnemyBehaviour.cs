using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// A stateless enemy behaviour strategy (TECHNICAL_DESIGN.md, Section 7.4).
    /// </summary>
    /// <remarks>
    /// Behaviour assets contain only private serialized configuration with read-only accessors. Everything that
    /// changes per enemy lives in the state object returned by <see cref="CreateState"/>; an EditMode test enforces
    /// this rule. The per-frame <c>Tick</c> is declared by the Runtime subclass, because it operates on the Enemy
    /// component, which lives in the Runtime assembly.
    /// </remarks>
    public abstract class EnemyBehaviour : ScriptableObject
    {
        /// <summary>Returns a new state object for one enemy instance. Never returns a shared instance.</summary>
        public abstract EnemyBehaviourState CreateState();
    }
}
