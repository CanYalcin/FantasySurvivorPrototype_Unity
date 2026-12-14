using System;
using Game.Core;

namespace Game.Runtime
{
    /// <summary>
    /// Owns the player's profile: the wallet and the best results (TECHNICAL_DESIGN.md, Sections 6 and 10). The only
    /// class that changes the profile, and it saves every change at once.
    /// </summary>
    public sealed class ProgressionService
    {
        private readonly SaveService m_Save;
        private readonly int m_InitialGold;
        private ProfileData m_Profile;

        /// <param name="initialGold">The wallet of a new player.</param>
        public ProgressionService(SaveService save, int initialGold)
        {
            m_Save = save ?? throw new ArgumentNullException(nameof(save));
            m_InitialGold = initialGold;
            m_Profile = save.LoadProfile();
            if (m_Profile == null)
                StartOver();
        }

        public int Gold => m_Profile.Gold;

        /// <summary>True while the last save failed; the changes are only in memory.</summary>
        public bool HasUnsavedChanges { get; private set; }

        /// <summary>Raised after the profile changed or an earlier failed save succeeded.</summary>
        public event Action Changed;

        /// <summary>The stage's best result; null before its first run.</summary>
        public StageResult ResultFor(string stageId) => m_Profile.ResultFor(stageId);

        /// <summary>Takes a finished run in: its Gold and its result. Returns true for a new best result.</summary>
        public bool ApplySettlement(string stageId, in RunSummary summary)
        {
            m_Profile.Gold += summary.Gold;
            bool newBest = m_Profile.Record(stageId, summary.Won, summary.Seconds);
            Commit();
            return newBest;
        }

        public void AddGold(int amount)
        {
            m_Profile.Gold += Math.Max(0, amount);
            Commit();
        }

        /// <summary>Tries again after a failed save; does nothing otherwise.</summary>
        public void SaveIfNeeded()
        {
            if (HasUnsavedChanges)
                Commit();
        }

        /// <summary>A new player's profile: no results and the initial Gold (first start, developer reset).</summary>
        public void StartOver()
        {
            m_Profile = ProfileData.Fresh(m_InitialGold);
            Commit();
        }

        private void Commit()
        {
            HasUnsavedChanges = !m_Save.SaveProfile(m_Profile);
            Changed?.Invoke();
        }
    }
}
