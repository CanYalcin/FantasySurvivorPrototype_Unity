using Game.Core;

namespace Game.Runtime
{
    /// <summary>
    /// A skill behaviour that <see cref="SkillSystem"/> ticks (TECHNICAL_DESIGN.md, Section 7.6).
    /// </summary>
    /// <remarks>
    /// Stateless: the tick receives everything it modifies as parameters and never writes to the behaviour's own
    /// fields. Concrete behaviours derive from this class so that <see cref="SkillDefinition"/> (Core) can reference
    /// them through the <see cref="SkillBehaviour"/> base.
    /// </remarks>
    public abstract class SkillTickBehaviour : SkillBehaviour
    {
        public abstract void Tick(SkillInstance skill, SkillBehaviourState state, in SkillTickContext context, float deltaTime);
    }
}
