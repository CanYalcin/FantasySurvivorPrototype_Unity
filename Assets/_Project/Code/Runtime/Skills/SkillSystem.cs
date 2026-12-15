using System;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// Holds the run's skill instances and ticks them in tick step 4 (TECHNICAL_DESIGN.md, Sections 6 and 7.6).
    /// Owned by <see cref="RunSession"/>; starts with the character's basic attack.
    /// </summary>
    public sealed class SkillSystem
    {
        private readonly List<SkillInstance> m_Instances = new List<SkillInstance>(4);

        public IReadOnlyList<SkillInstance> Instances => m_Instances;

        /// <summary>Gives a skill that joins the run its permanent upgrades; null for none.</summary>
        public Func<SkillDefinition, UpgradeTotals> UpgradesFor { get; set; }

        /// <summary>Raised once when a skill joins the run (never on a level change), so its view can be created.</summary>
        public event Action<SkillInstance> Added;

        /// <summary>Raised when an evolution swaps a skill for its evolved form in the same slot: (old, new).</summary>
        public event Action<SkillInstance, SkillInstance> Replaced;

        /// <summary>Adds a skill at Level 1. Returns null if its behaviour cannot be ticked.</summary>
        public SkillInstance Add(SkillDefinition definition)
        {
            if (definition == null)
                throw new ArgumentNullException(nameof(definition));

            if (!(definition.Behaviour is SkillTickBehaviour behaviour))
            {
                Debug.LogError($"[SkillSystem] Skill '{definition.name}' has no behaviour that SkillSystem can tick.", definition);
                return null;
            }

            var instance = new SkillInstance(definition, behaviour, UpgradesFor?.Invoke(definition));
            m_Instances.Add(instance);
            Added?.Invoke(instance);
            return instance;
        }

        /// <summary>
        /// Swaps <paramref name="old"/> for a new instance of <paramref name="definition"/> at the same index (evolution).
        /// Returns null, changing nothing, if <paramref name="old"/> is not owned or the definition cannot be ticked.
        /// </summary>
        public SkillInstance Replace(SkillInstance old, SkillDefinition definition)
        {
            int index = m_Instances.IndexOf(old);
            if (index < 0 || definition == null)
                return null;

            if (!(definition.Behaviour is SkillTickBehaviour behaviour))
            {
                Debug.LogError($"[SkillSystem] Skill '{definition.name}' has no behaviour that SkillSystem can tick.", definition);
                return null;
            }

            var instance = new SkillInstance(definition, behaviour, old.Upgrades, old.Record);
            m_Instances[index] = instance;
            Replaced?.Invoke(old, instance);
            return instance;
        }

        /// <summary>Each skill's share and damage per second, the strongest first.</summary>
        public List<SkillDamage> DamageTable(float runTime)
        {
            double total = 0;
            foreach (SkillInstance skill in m_Instances)
                total += skill.Record.Damage;

            var table = new List<SkillDamage>(m_Instances.Count);
            foreach (SkillInstance skill in m_Instances)
            {
                float seconds = skill.Record.StartTime < 0f ? 0f : runTime - skill.Record.StartTime;
                table.Add(new SkillDamage(skill.Definition, total > 0 ? (float)(skill.Record.Damage / total) : 0f,
                    seconds > 0f ? (float)(skill.Record.Damage / seconds) : 0f));
            }

            table.Sort((a, b) => b.Share.CompareTo(a.Share));
            return table;
        }

        public void Tick(in SkillTickContext context, float deltaTime)
        {
            for (int i = 0; i < m_Instances.Count; i++)
            {
                SkillInstance skill = m_Instances[i];
                if (skill.Record.StartTime < 0f)
                    skill.Record.StartTime = context.RunTime;
                skill.Behaviour.Tick(skill, skill.State, context.For(skill), deltaTime);
            }
        }
    }
}
