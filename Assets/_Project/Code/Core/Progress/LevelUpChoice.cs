using UnityEngine;

namespace Game.Core
{
    /// <summary>What a level-up choice does (TECHNICAL_DESIGN.md, Section 7.7). 3b adds new skills; 3c adds evolutions.</summary>
    public enum LevelUpChoiceKind
    {
        NewPassive,
        UpgradePassive,
        UpgradeSkill,
        Heal,
        Gold,
    }

    /// <summary>One card on the level-up screen.</summary>
    public readonly struct LevelUpChoice : System.IEquatable<LevelUpChoice>
    {
        public LevelUpChoice(LevelUpChoiceKind kind, ScriptableObject definition, int fromLevel, int toLevel)
        {
            Kind = kind;
            Definition = definition;
            FromLevel = fromLevel;
            ToLevel = toLevel;
        }

        public LevelUpChoiceKind Kind { get; }
        public ScriptableObject Definition { get; }
        public int FromLevel { get; }
        public int ToLevel { get; }

        public SkillDefinition Skill => Definition as SkillDefinition;
        public PassiveDefinition Passive => Definition as PassiveDefinition;
        public bool IsFallback => Kind == LevelUpChoiceKind.Heal || Kind == LevelUpChoiceKind.Gold;

        public bool Equals(LevelUpChoice other) =>
            Kind == other.Kind && Definition == other.Definition && FromLevel == other.FromLevel && ToLevel == other.ToLevel;

        public override bool Equals(object obj) => obj is LevelUpChoice other && Equals(other);

        public override int GetHashCode() => System.HashCode.Combine(Kind, Definition, FromLevel, ToLevel);
    }
}
