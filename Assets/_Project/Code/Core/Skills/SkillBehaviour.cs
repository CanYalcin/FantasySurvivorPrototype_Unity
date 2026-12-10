using System.Collections.Generic;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// A stateless skill behaviour strategy (TECHNICAL_DESIGN.md, Section 7.6), following the enemy behaviour pattern.
    /// </summary>
    /// <remarks>
    /// Behaviour assets contain only private serialized configuration; everything that changes per skill lives in the
    /// state object returned by <see cref="CreateState"/>, and an EditMode test enforces this rule. The per-frame
    /// <c>Tick</c> is declared by the Runtime subclass, because it operates on Runtime systems.
    /// </remarks>
    public abstract class SkillBehaviour : ScriptableObject
    {
        /// <summary>Returns a new state object for one skill instance. Never returns a shared instance.</summary>
        public abstract SkillBehaviourState CreateState();

        /// <summary>The stat lines of a level, for level-up cards (up to five). Damage is shown without passives.</summary>
        public virtual void DescribeLevel(int level, List<StatLine> lines)
        {
            lines.Clear();
        }
    }
}
