using System;
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>One skill owned during a run: its definition, level and behaviour state (TECHNICAL_DESIGN.md, Section 7.6).</summary>
    public sealed class SkillInstance
    {
        internal SkillInstance(SkillDefinition definition, SkillTickBehaviour behaviour)
        {
            Definition = definition;
            Behaviour = behaviour;
            State = behaviour.CreateState();
        }

        public SkillDefinition Definition { get; }
        public int Level { get; } = 1;
        public SkillBehaviourState State { get; }
        internal SkillTickBehaviour Behaviour { get; }

        /// <summary>Raised when the skill fires: direction, reach and arc angle in degrees. Views listen to it.</summary>
        public event Action<Vector2, float, float> Activated;

        internal void RaiseActivated(Vector2 direction, float reach, float angleDegrees)
        {
            Activated?.Invoke(direction, reach, angleDegrees);
        }
    }
}
