namespace Game.Core
{
    /// <summary>The player stat a passive raises (TECHNICAL_DESIGN.md, Section 7.2).</summary>
    public enum PassiveStat
    {
        MaxHealth,
        MoveSpeed,
        Damage,
        PickupRadius,

        /// <summary>Skill cooldowns shrink by the bonus (Haste).</summary>
        Cooldown,

        /// <summary>Skill hit areas grow by the bonus (Expanse).</summary>
        Area,
    }
}
