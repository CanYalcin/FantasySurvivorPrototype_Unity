namespace Game.Core
{
    /// <summary>Visual tier of an XP pickup by its value (TECHNICAL_DESIGN.md, Section 7.8). Thresholds are placeholders.</summary>
    public static class PickupTiers
    {
        public const int TierCount = 3;

        /// <summary>0 below 5 XP, 1 below 20 XP, otherwise 2.</summary>
        public static int TierFor(int value)
        {
            if (value < 5)
                return 0;
            return value < 20 ? 1 : 2;
        }
    }
}
