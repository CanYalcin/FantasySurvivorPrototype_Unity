using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// The run's owned skills and passives with their levels (TECHNICAL_DESIGN.md, Sections 7.6 and 7.7). Choices are
    /// final for the run: items are never removed or replaced.
    /// </summary>
    public sealed class Loadout
    {
        public const int SkillSlots = 4;
        public const int PassiveSlots = 4;
        public const int MaxLevel = 5;

        /// <summary>The level of an evolved skill; reached only through evolution, never through upgrades.</summary>
        public const int EvolvedLevel = 6;

        private readonly List<SkillDefinition> m_Skills = new List<SkillDefinition>(SkillSlots);
        private readonly List<PassiveDefinition> m_Passives = new List<PassiveDefinition>(PassiveSlots);
        private readonly Dictionary<SkillDefinition, int> m_SkillLevels = new Dictionary<SkillDefinition, int>();
        private readonly Dictionary<PassiveDefinition, int> m_PassiveLevels = new Dictionary<PassiveDefinition, int>();

        // Base skills that were evolved; they have left their slot and are never offered or granted again.
        private readonly HashSet<SkillDefinition> m_Evolved = new HashSet<SkillDefinition>();

        public IReadOnlyList<SkillDefinition> Skills => m_Skills;
        public IReadOnlyList<PassiveDefinition> Passives => m_Passives;

        /// <summary>Raised whenever a skill or passive is added or levelled.</summary>
        public event Action Changed;

        /// <summary>Adds a skill (at level 1 unless given), if a slot is free and it is not owned yet.</summary>
        public void AddSkill(SkillDefinition skill, int level = 1)
        {
            if (m_SkillLevels.ContainsKey(skill) || m_Skills.Count >= SkillSlots)
                return;

            m_Skills.Add(skill);
            m_SkillLevels[skill] = Math.Max(1, Math.Min(level, MaxLevel));
            Changed?.Invoke();
        }

        public int SkillLevel(SkillDefinition skill) => m_SkillLevels.TryGetValue(skill, out int level) ? level : 0;

        public bool IsEvolved(SkillDefinition skill) => SkillLevel(skill) == EvolvedLevel;

        public bool WasEvolved(SkillDefinition baseSkill) => m_Evolved.Contains(baseSkill);

        /// <summary>Puts <paramref name="to"/> in <paramref name="from"/>'s slot at the evolved level.</summary>
        internal void ReplaceSkill(SkillDefinition from, SkillDefinition to)
        {
            int slot = m_Skills.IndexOf(from);
            if (slot < 0 || to == null)
                return;

            m_Skills[slot] = to;
            m_SkillLevels.Remove(from);
            m_SkillLevels[to] = EvolvedLevel;
            m_Evolved.Add(from);
            Changed?.Invoke();
        }

        public int PassiveLevel(PassiveDefinition passive) => m_PassiveLevels.TryGetValue(passive, out int level) ? level : 0;

        internal void SetSkillLevel(SkillDefinition skill, int level)
        {
            if (!m_SkillLevels.ContainsKey(skill))
            {
                if (m_Skills.Count >= SkillSlots)
                    return;
                m_Skills.Add(skill);
            }

            m_SkillLevels[skill] = Math.Min(level, MaxLevel);
            Changed?.Invoke();
        }

        internal void SetPassiveLevel(PassiveDefinition passive, int level)
        {
            if (!m_PassiveLevels.ContainsKey(passive))
            {
                if (m_Passives.Count >= PassiveSlots)
                    return;
                m_Passives.Add(passive);
            }

            m_PassiveLevels[passive] = Math.Min(level, MaxLevel);
            Changed?.Invoke();
        }
    }
}
