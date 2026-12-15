using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Runtime
{
    /// <summary>
    /// Runs the level-up flow (TECHNICAL_DESIGN.md, Sections 6 and 7.7): opens the choices for each pending level-up after
    /// the frame's run checks, keeps the game paused with the <see cref="PauseReason.LevelUp"/> reason until a choice is
    /// made, applies the choice, and offers the next pending level-up or closes.
    /// </summary>
    /// <remarks>Ticked by <see cref="StageRoot"/> after the run tick. A run end takes precedence: nothing opens once it ended.</remarks>
    public sealed class LevelUpFlow
    {
        private readonly RunSession m_Run;
        private readonly PauseController m_Pause;
        private readonly PlayerStats m_Stats;
        private readonly IReadOnlyList<PassiveDefinition> m_Pool;
        private readonly IReadOnlyList<SkillDefinition> m_SkillPool;
        private readonly List<SkillDefinition> m_Evolvable = new List<SkillDefinition>();
        private readonly EconomyConfig m_Economy;
        private readonly Random m_Random;
        private readonly List<LevelUpChoice> m_Choices = new List<LevelUpChoice>(LevelUpService.ChoiceCount);
        private bool m_RerollUnused = true;

        public LevelUpFlow(RunSession run, PauseController pause, Loadout loadout, PlayerStats stats,
            IReadOnlyList<SkillDefinition> skillPool, IReadOnlyList<PassiveDefinition> pool, EconomyConfig economy, int seed)
        {
            m_Run = run ?? throw new ArgumentNullException(nameof(run));
            m_Pause = pause ?? throw new ArgumentNullException(nameof(pause));
            Loadout = loadout ?? throw new ArgumentNullException(nameof(loadout));
            m_Stats = stats ?? throw new ArgumentNullException(nameof(stats));
            m_SkillPool = skillPool ?? throw new ArgumentNullException(nameof(skillPool));
            m_Pool = pool ?? throw new ArgumentNullException(nameof(pool));
            m_Economy = economy != null ? economy : throw new ArgumentNullException(nameof(economy));
            m_Random = new Random(seed);

            // The run starts with the character's skills (the basic attack) in the loadout.
            IReadOnlyList<SkillInstance> skills = m_Run.Skills.Instances;
            for (int i = 0; i < skills.Count; i++)
                Loadout.AddSkill(skills[i].Definition, skills[i].Level);

            for (int i = 0; i < skills.Count; i++)
                AddEvolvable(skills[i].Definition);
            for (int i = 0; i < m_SkillPool.Count; i++)
                AddEvolvable(m_SkillPool[i]);
        }

        public Loadout Loadout { get; }
        public bool IsOpen { get; private set; }
        public IReadOnlyList<LevelUpChoice> Choices => m_Choices;

        /// <summary>The acquirable skills offered on level-up.</summary>
        public IReadOnlyList<SkillDefinition> SkillPool => m_SkillPool;

        /// <summary>The run's skills that can evolve: the starting skills and the pool's (developer tools).</summary>
        public IReadOnlyList<SkillDefinition> EvolvableSkills => m_Evolvable;

        /// <summary>The one free reroll, while it can still change the choices.</summary>
        public bool CanReroll => IsOpen && LevelUpService.CanReroll(m_RerollUnused, m_Choices, LevelUpService.CountCandidates(Loadout, m_SkillPool, m_Pool));

        /// <summary>Raised when a new set of choices is shown (opening, the next pending level-up, or a reroll).</summary>
        public event Action ChoicesChanged;

        public event Action Closed;

        /// <summary>The player picked this card; raised before the next cards or the closing.</summary>
        public event Action<LevelUpChoice> Chosen;

        public void Tick()
        {
            // A won run is over for the player, even while its last moment still plays. Developer damage can kill while the cards are open.
            if (m_Run.Controller.Phase != RunPhase.Playing || m_Run.IsVictoryPending || m_Run.PlayerHealth.IsDead)
            {
                if (IsOpen)
                    Close();
                return;
            }

            if (!IsOpen && m_Run.Progress.PendingLevelUps > 0)
            {
                IsOpen = true;
                m_Pause.Add(PauseReason.LevelUp);
                ShowNextChoices();
            }
        }

        public void Choose(int index)
        {
            if (!IsOpen || index < 0 || index >= m_Choices.Count)
                return;

            Apply(m_Choices[index]);
            Chosen?.Invoke(m_Choices[index]);
            m_Run.Progress.ConsumeLevelUp();

            if (m_Run.Progress.PendingLevelUps > 0 && m_Run.Controller.Phase == RunPhase.Playing)
                ShowNextChoices();
            else
                Close();
        }

        /// <summary>
        /// Adds a skill or raises its level through the normal apply path, outside a level-up (developer tools).
        /// Returns false while the level-up screen is open (its cards would go stale), when the skill is maxed, or when
        /// it would need a free skill slot that does not exist.
        /// </summary>
        public bool GrantSkill(SkillDefinition skill)
        {
            int level = Loadout.SkillLevel(skill);
            if (IsOpen || Loadout.WasEvolved(skill) || level >= Loadout.MaxLevel || (level == 0 && Loadout.Skills.Count >= Loadout.SkillSlots))
                return false;

            Apply(new LevelUpChoice(level == 0 ? LevelUpChoiceKind.NewSkill : LevelUpChoiceKind.UpgradeSkill, skill, level, level + 1));
            return true;
        }

        /// <summary>
        /// Makes a skill's evolution available (developer tools): raises the skill to level 5 and adds its evolution
        /// passive, both through the normal apply path. Refuses, changing nothing, while the screen is open, for a skill
        /// that cannot evolve or already did, or when the skill or its passive would need a free slot that does not exist.
        /// </summary>
        public bool PrepareEvolution(SkillDefinition skill)
        {
            PassiveDefinition passive = skill.EvolutionPassive;
            if (IsOpen || skill.EvolvedForm == null || passive == null || Loadout.WasEvolved(skill) || Loadout.IsEvolved(skill))
                return false;

            bool skillNeedsSlot = Loadout.SkillLevel(skill) == 0 && Loadout.Skills.Count >= Loadout.SkillSlots;
            bool passiveNeedsSlot = Loadout.PassiveLevel(passive) == 0 && Loadout.Passives.Count >= Loadout.PassiveSlots;
            if (skillNeedsSlot || passiveNeedsSlot)
                return false;

            while (Loadout.SkillLevel(skill) < Loadout.MaxLevel && GrantSkill(skill))
            {
            }

            if (Loadout.PassiveLevel(passive) == 0)
                Apply(new LevelUpChoice(LevelUpChoiceKind.NewPassive, passive, 0, 1));
            return true;
        }

        public void Reroll()
        {
            if (!CanReroll)
                return;

            m_RerollUnused = false;
            ShowNextChoices();
        }

        private void ShowNextChoices()
        {
            LevelUpService.Generate(Loadout, m_SkillPool, m_Pool, m_Random, m_Choices);
            ChoicesChanged?.Invoke();
        }

        private void Apply(LevelUpChoice choice)
        {
            switch (choice.Kind)
            {
                case LevelUpChoiceKind.NewSkill:
                    LevelUpService.Apply(Loadout, choice);
                    m_Run.Skills.Add(choice.Skill);
                    break;
                case LevelUpChoiceKind.Evolve:
                    IReadOnlyList<SkillInstance> owned = m_Run.Skills.Instances;
                    for (int i = 0; i < owned.Count; i++)
                    {
                        if (owned[i].Definition != choice.Skill)
                            continue;

                        SkillInstance evolved = m_Run.Skills.Replace(owned[i], choice.Skill.EvolvedForm);
                        if (evolved == null)
                            break; // misconfigured: the loadout keeps the old skill too

                        evolved.Level = Loadout.EvolvedLevel;
                        LevelUpService.Apply(Loadout, choice);
                        break;
                    }
                    break;
                case LevelUpChoiceKind.UpgradeSkill:
                    LevelUpService.Apply(Loadout, choice);
                    IReadOnlyList<SkillInstance> skills = m_Run.Skills.Instances;
                    for (int i = 0; i < skills.Count; i++)
                    {
                        if (skills[i].Definition == choice.Skill)
                            skills[i].Level = choice.ToLevel;
                    }
                    break;
                case LevelUpChoiceKind.NewPassive:
                case LevelUpChoiceKind.UpgradePassive:
                    LevelUpService.Apply(Loadout, choice);
                    m_Stats.SetPassiveLevel(choice.Passive, choice.ToLevel);
                    break;
                case LevelUpChoiceKind.Heal:
                    m_Run.PlayerHealth.Heal(m_Run.PlayerHealth.Maximum * m_Economy.HealFraction);
                    break;
                case LevelUpChoiceKind.Gold:
                    m_Run.Progress.AddRunGold(m_Economy.FallbackGold);
                    break;
            }
        }

        private void AddEvolvable(SkillDefinition skill)
        {
            if (skill != null && skill.EvolvedForm != null && !m_Evolvable.Contains(skill))
                m_Evolvable.Add(skill);
        }

        private void Close()
        {
            IsOpen = false;
            m_Choices.Clear();
            m_Pause.Remove(PauseReason.LevelUp);
            Closed?.Invoke();
        }
    }
}
