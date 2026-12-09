using System;

namespace Game.Core
{
    /// <summary>
    /// Base class for the per-skill runtime state of a skill behaviour (TECHNICAL_DESIGN.md, Section 7.6).
    /// </summary>
    /// <remarks>Each skill instance holds its own state object, created by <see cref="SkillBehaviour.CreateState"/>.</remarks>
    [Serializable]
    public abstract class SkillBehaviourState
    {
    }
}
