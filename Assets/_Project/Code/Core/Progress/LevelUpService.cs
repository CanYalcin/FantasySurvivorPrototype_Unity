using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// Generates and applies level-up choices (TECHNICAL_DESIGN.md, Section 7.7): up to three distinct valid choices,
    /// no unowned items once their slots are full, no maxed items, an evolution for each eligible level 5 skill, and exactly
    /// Heal and Gold when nothing else remains.
    /// </summary>
    public static class LevelUpService
    {
        public const int ChoiceCount = 3;

        private static readonly List<LevelUpChoice> s_Candidates = new List<LevelUpChoice>(16);

        public static int CountCandidates(Loadout loadout, IReadOnlyList<SkillDefinition> skillPool, IReadOnlyList<PassiveDefinition> passivePool)
        {
            CollectCandidates(loadout, skillPool, passivePool);
            return s_Candidates.Count;
        }

        /// <summary>Fills <paramref name="results"/> with up to three random distinct candidates, or Heal and Gold.</summary>
        public static void Generate(Loadout loadout, IReadOnlyList<SkillDefinition> skillPool, IReadOnlyList<PassiveDefinition> passivePool,
            System.Random random, List<LevelUpChoice> results)
        {
            results.Clear();
            CollectCandidates(loadout, skillPool, passivePool);
            if (s_Candidates.Count == 0)
            {
                results.Add(new LevelUpChoice(LevelUpChoiceKind.Heal, null, 0, 0));
                results.Add(new LevelUpChoice(LevelUpChoiceKind.Gold, null, 0, 0));
                return;
            }

            // Partial Fisher–Yates: the first picks are uniformly random and distinct.
            int count = System.Math.Min(ChoiceCount, s_Candidates.Count);
            for (int i = 0; i < count; i++)
            {
                int j = random.Next(i, s_Candidates.Count);
                (s_Candidates[i], s_Candidates[j]) = (s_Candidates[j], s_Candidates[i]);
                results.Add(s_Candidates[i]);
            }
        }

        /// <summary>Applies a skill or passive choice to the loadout; Heal and Gold are applied by the run.</summary>
        public static void Apply(Loadout loadout, LevelUpChoice choice)
        {
            switch (choice.Kind)
            {
                case LevelUpChoiceKind.NewSkill:
                case LevelUpChoiceKind.UpgradeSkill:
                    loadout.SetSkillLevel(choice.Skill, choice.ToLevel);
                    break;
                case LevelUpChoiceKind.NewPassive:
                case LevelUpChoiceKind.UpgradePassive:
                    loadout.SetPassiveLevel(choice.Passive, choice.ToLevel);
                    break;
                case LevelUpChoiceKind.Evolve:
                    loadout.ReplaceSkill(choice.Skill, choice.Skill.EvolvedForm);
                    break;
            }
        }

        /// <summary>
        /// Whether the run's reroll can be used now: it must be unused, the choices must not be the fallback, and more
        /// than three candidates must exist, or a redraw could only reshuffle the same cards.
        /// </summary>
        public static bool CanReroll(bool rerollUnused, List<LevelUpChoice> current, int candidateCount)
        {
            if (!rerollUnused || candidateCount <= ChoiceCount)
                return false;

            return current.Count == 0 || !current[0].IsFallback;
        }

        private static void CollectCandidates(Loadout loadout, IReadOnlyList<SkillDefinition> skillPool, IReadOnlyList<PassiveDefinition> pool)
        {
            s_Candidates.Clear();
            IReadOnlyList<SkillDefinition> skills = loadout.Skills;
            for (int i = 0; i < skills.Count; i++)
            {
                SkillDefinition skill = skills[i];
                int level = loadout.SkillLevel(skill);
                if (level < Loadout.MaxLevel)
                    s_Candidates.Add(new LevelUpChoice(LevelUpChoiceKind.UpgradeSkill, skill, level, level + 1));
                else if (level == Loadout.MaxLevel && skill.EvolvedForm != null && skill.EvolutionPassive != null &&
                         loadout.PassiveLevel(skill.EvolutionPassive) > 0)
                    s_Candidates.Add(new LevelUpChoice(LevelUpChoiceKind.Evolve, skill, Loadout.MaxLevel, Loadout.EvolvedLevel));
            }

            if (skills.Count < Loadout.SkillSlots)
            {
                for (int i = 0; i < skillPool.Count; i++)
                {
                    if (loadout.SkillLevel(skillPool[i]) == 0 && !loadout.WasEvolved(skillPool[i]))
                        s_Candidates.Add(new LevelUpChoice(LevelUpChoiceKind.NewSkill, skillPool[i], 0, 1));
                }
            }

            bool passiveSlotFree = loadout.Passives.Count < Loadout.PassiveSlots;
            for (int i = 0; i < pool.Count; i++)
            {
                int level = loadout.PassiveLevel(pool[i]);
                if (level == 0)
                {
                    if (passiveSlotFree)
                        s_Candidates.Add(new LevelUpChoice(LevelUpChoiceKind.NewPassive, pool[i], 0, 1));
                }
                else if (level < Loadout.MaxLevel)
                {
                    s_Candidates.Add(new LevelUpChoice(LevelUpChoiceKind.UpgradePassive, pool[i], level, level + 1));
                }
            }
        }
    }
}
