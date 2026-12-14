using System;

namespace Game.Core
{
    /// <summary>
    /// The best result of one stage (GAME_DESIGN_OVERVIEW.md, Menus and navigation): the longest time survived until the
    /// first victory, then the fastest victory. Saved in <see cref="ProfileData"/>.
    /// </summary>
    [Serializable]
    public sealed class StageResult
    {
        public string StageId;
        public int BestSeconds;

        /// <summary>0 until the stage is cleared.</summary>
        public int FastestVictorySeconds;

        public bool IsCleared => FastestVictorySeconds > 0;

        /// <summary>Takes a finished run in. Returns true for a first victory and when an earlier result was beaten.</summary>
        public bool Record(bool won, int seconds)
        {
            if (won)
            {
                bool first = !IsCleared;
                if (!first && seconds >= FastestVictorySeconds)
                    return false;

                FastestVictorySeconds = Math.Max(1, seconds);
                return true;
            }

            if (IsCleared || seconds <= BestSeconds)
                return false;

            bool beaten = BestSeconds > 0;
            BestSeconds = seconds;
            return beaten;
        }
    }
}
