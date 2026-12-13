namespace Game.Core
{
    /// <summary>
    /// A finished run's numbers, settled once when the run ends and shown by the Results screen (TECHNICAL_DESIGN.md,
    /// Section 6). Phase 5 adds <see cref="Gold"/> to the wallet.
    /// </summary>
    public readonly struct RunSummary
    {
        public RunSummary(bool won, float runTime, float bossTime, int kills, int runGold, int victoryReward)
        {
            Won = won;
            Seconds = (int)runTime;
            BossSeconds = (int)bossTime;
            Kills = kills;
            Gold = runGold + (won ? victoryReward : 0);
        }

        public bool Won { get; }

        /// <summary>Whole seconds played, the boss fight included.</summary>
        public int Seconds { get; }

        public int BossSeconds { get; }

        public int Kills { get; }

        /// <summary>Run Gold, plus the victory reward for a won run.</summary>
        public int Gold { get; }

        /// <summary>Lost before the stage boss came, so the boss time is still a goal to show.</summary>
        public bool EndedBeforeBoss => !Won && Seconds < BossSeconds;
    }
}
