using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Runtime
{
    /// <summary>
    /// Owns the player's profile: the wallet, the best results and the bought upgrades (TECHNICAL_DESIGN.md, Sections 6
    /// and 10). The only class that changes the profile, and it saves every change at once.
    /// </summary>
    public sealed class ProgressionService
    {
        private readonly SaveService m_Save;
        private readonly int m_InitialGold;
        private ProfileData m_Profile;

        /// <param name="initialGold">The wallet of a new player.</param>
        /// <param name="upgrades">Every upgrade that is sold, in display order.</param>
        public ProgressionService(SaveService save, int initialGold, IReadOnlyList<UpgradeDefinition> upgrades = null)
        {
            Upgrades = upgrades ?? Array.Empty<UpgradeDefinition>();
            m_Save = save ?? throw new ArgumentNullException(nameof(save));
            m_InitialGold = initialGold;
            m_Profile = save.LoadProfile();
            if (m_Profile == null)
                StartOver();
        }

        public int Gold => m_Profile.Gold;

        public IReadOnlyList<UpgradeDefinition> Upgrades { get; }

        /// <summary>True while at least one upgrade can be bought with the current Gold.</summary>
        public bool CanBuyAny
        {
            get
            {
                for (int i = 0; i < Upgrades.Count; i++)
                    if (CanBuy(Upgrades[i]))
                        return true;
                return false;
            }
        }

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

        /// <summary>The bought level, never above the upgrade's maximum.</summary>
        public int LevelOf(UpgradeDefinition upgrade) => Math.Min(m_Profile.UpgradeLevel(upgrade.Id), upgrade.Levels.Count);

        public bool IsMaxed(UpgradeDefinition upgrade) => LevelOf(upgrade) >= upgrade.Levels.Count;

        public bool CanBuy(UpgradeDefinition upgrade) => !IsMaxed(upgrade) && Gold >= upgrade.Levels[LevelOf(upgrade)].Price;

        /// <summary>Buys the next level. Returns false, changing nothing, without enough Gold or at the maximum.</summary>
        public bool TryBuy(UpgradeDefinition upgrade)
        {
            if (!CanBuy(upgrade))
                return false;

            int level = LevelOf(upgrade);
            m_Profile.Gold -= upgrade.Levels[level].Price;
            m_Profile.SetUpgradeLevel(upgrade.Id, level + 1);
            Commit();
            return true;
        }

        /// <summary>What the bought upgrades give a run that starts now: the player's, or those of one skill.</summary>
        public UpgradeTotals Totals(SkillDefinition skill = null)
        {
            var totals = new UpgradeTotals();
            foreach (UpgradeDefinition upgrade in Upgrades)
            {
                if (upgrade.Skill == skill)
                    totals.Add(upgrade, LevelOf(upgrade));
            }

            return totals;
        }

        /// <summary>Every upgrade at its maximum, for free (developer tools).</summary>
        public void MaxUpgrades()
        {
            foreach (UpgradeDefinition upgrade in Upgrades)
                m_Profile.SetUpgradeLevel(upgrade.Id, upgrade.Levels.Count);
            Commit();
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

        /// <summary>A new player's profile: no results, no upgrades and the initial Gold (first start, developer reset).</summary>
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
