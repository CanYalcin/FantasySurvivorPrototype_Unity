using System;

namespace Game.Core
{
    /// <summary>
    /// One run's progress: level, XP within the level and level-ups waiting for the choice interface
    /// (TECHNICAL_DESIGN.md, Sections 7.7 and 7.8). Run Gold joins it in phase 4.
    /// </summary>
    /// <remarks>Plain C# so its rules are covered by EditMode tests. There is no level cap.</remarks>
    public sealed class RunState
    {
        private readonly EconomyConfig m_Economy;

        public EconomyConfig Economy => m_Economy;

        public RunState(EconomyConfig economy)
        {
            m_Economy = economy ?? throw new ArgumentNullException(nameof(economy));
            XpToNextLevel = m_Economy.XpToNextLevel(Level);
        }

        public int Level { get; private set; } = 1;

        /// <summary>XP collected inside the current level.</summary>
        public int Xp { get; private set; }

        public int XpToNextLevel { get; private set; }

        /// <summary>Level-ups earned but not yet chosen; the phase 3 level-up interface consumes them.</summary>
        public int PendingLevelUps { get; private set; }

        /// <summary>Raised once per gain that changed the XP or the level.</summary>
        public event Action XpChanged;

        /// <summary>Gold earned in this run; added to the wallet at settlement (phase 4).</summary>
        public int RunGold { get; private set; }

        /// <summary>Raised when Run Gold changes (TECHNICAL_DESIGN.md, Section 5).</summary>
        public event Action RunGoldChanged;

        public void AddRunGold(int amount)
        {
            if (amount <= 0)
                return;

            RunGold += amount;
            RunGoldChanged?.Invoke();
        }

        /// <summary>Spends one pending level-up after its choice is made. Returns false when none is pending.</summary>
        public bool ConsumeLevelUp()
        {
            if (PendingLevelUps <= 0)
                return false;

            PendingLevelUps--;
            return true;
        }

        /// <summary>Adds XP, carrying surplus across levels. Returns the number of levels gained.</summary>
        public int AddXp(int amount)
        {
            if (amount <= 0)
                return 0;

            int gained = 0;
            Xp += amount;
            while (Xp >= XpToNextLevel)
            {
                Xp -= XpToNextLevel;
                Level++;
                gained++;
                XpToNextLevel = m_Economy.XpToNextLevel(Level);
            }

            PendingLevelUps += gained;
            XpChanged?.Invoke();
            return gained;
        }
    }
}
