namespace Game.Runtime
{
    /// <summary>Why the game is paused (TECHNICAL_DESIGN.md, Section 6, Pause model).</summary>
    public enum PauseReason
    {
        PauseMenu,
        LevelUp,
        AppBackground,

        /// <summary>Never removed: it freezes everything that still moves behind the Results screen.</summary>
        RunEnded,
    }
}
