namespace Game.Core
{
    /// <summary>An enemy's encounter role (TECHNICAL_DESIGN.md, Section 7.4). Bosses are tracked, never culled and not part of the refill target.</summary>
    public enum EnemyRole
    {
        Ordinary,
        MiniBoss,
        StageBoss,
    }
}
