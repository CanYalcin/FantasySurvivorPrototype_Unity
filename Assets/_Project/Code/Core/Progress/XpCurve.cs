namespace Game.Core
{
    /// <summary>The XP curve (TECHNICAL_DESIGN.md, Section 7.8). Its values are [Open].</summary>
    public static class XpCurve
    {
        /// <summary>
        /// XP needed to go from <paramref name="level"/> to the next: <c>base + growth × (level − 1) + acceleration × (level −
        /// 1)²</c>, rounded. The acceleration hardly touches the first levels and keeps late ones from flooding in. Never less than 1, so a misconfigured curve cannot make level gain loop forever.
        /// </summary>
        public static int ToNextLevel(int level, int baseXp, int growth, float acceleration = 0f)
        {
            int step = level - 1;
            return System.Math.Max(1, baseXp + growth * step + (int)System.Math.Round(acceleration * step * step));
        }
    }
}
