namespace Game.Core
{
    /// <summary>The XP curve (TECHNICAL_DESIGN.md, Section 7.8). Temporary linear form; its values are [Open].</summary>
    public static class XpCurve
    {
        /// <summary>XP needed to go from <paramref name="level"/> to the next: <c>base + growth × (level − 1)</c>.</summary>
        public static int ToNextLevel(int level, int baseXp, int growth)
        {
            return baseXp + growth * (level - 1);
        }
    }
}
