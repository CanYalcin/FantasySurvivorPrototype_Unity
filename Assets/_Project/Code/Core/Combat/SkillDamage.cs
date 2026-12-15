namespace Game.Core
{
    /// <summary>One skill's part in a finished run, for the statistics (Docs/Specs/2026-12-15-balancing-design.md).</summary>
    public readonly struct SkillDamage
    {
        public SkillDamage(SkillDefinition skill, float share, float perSecond)
        {
            Skill = skill;
            Share = share;
            PerSecond = perSecond;
        }

        public SkillDefinition Skill { get; }

        /// <summary>Of all skills' damage, 0 to 1.</summary>
        public float Share { get; }

        /// <summary>Average since the skill was taken.</summary>
        public float PerSecond { get; }
    }
}
