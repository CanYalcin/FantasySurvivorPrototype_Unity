using System;
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>One skill owned during a run: its definition, level and behaviour state (TECHNICAL_DESIGN.md, Section 7.6).</summary>
    public sealed class SkillInstance
    {
        internal SkillInstance(SkillDefinition definition, SkillTickBehaviour behaviour, UpgradeTotals upgrades, SkillRecord record = null)
        {
            Record = record ?? new SkillRecord();
            Upgrades = upgrades ?? UpgradeTotals.None;
            Definition = definition;
            Behaviour = behaviour;
            State = behaviour.CreateState();
        }

        public SkillDefinition Definition { get; }

        /// <summary>The skill's own permanent upgrades; an evolution takes them over.</summary>
        public UpgradeTotals Upgrades { get; }

        /// <summary>Damage and time; an evolution goes on with it.</summary>
        public SkillRecord Record { get; }

        private int m_Level = 1;

        /// <summary>The skill's level, 1 to 5, or 6 for an evolved form; set by the level-up flow.</summary>
        public int Level
        {
            get => m_Level;
            set => m_Level = Mathf.Clamp(value, 1, Loadout.EvolvedLevel);
        }
        public SkillBehaviourState State { get; }
        internal SkillTickBehaviour Behaviour { get; }

        /// <summary>
        /// Raised when the skill fires: direction, reach, arc angle in degrees and how long its hit area stays active,
        /// in seconds. Views listen to it.
        /// </summary>
        public event Action<Vector2, float, float, float> Activated;

        internal void RaiseActivated(Vector2 direction, float reach, float angleDegrees, float activeSeconds)
        {
            Activated?.Invoke(direction, reach, angleDegrees, activeSeconds);
        }
    }
}
