using System;

namespace Game.Core
{
    /// <summary>
    /// What all bought upgrade levels add up to, per effect (TECHNICAL_DESIGN.md, Section 7.2). Bonuses of the same kind
    /// add; the passives of a run multiply on top of them in <see cref="PlayerStats"/>.
    /// </summary>
    public sealed class UpgradeTotals
    {
        /// <summary>Nothing bought. Never add to it.</summary>
        public static readonly UpgradeTotals None = new UpgradeTotals();

        private readonly float[] m_Amounts = new float[Enum.GetValues(typeof(UpgradeEffect)).Length];

        public float this[UpgradeEffect effect] => m_Amounts[(int)effect];

        /// <summary>Adds an upgrade's levels 1 to <paramref name="level"/>.</summary>
        public void Add(UpgradeDefinition upgrade, int level)
        {
            for (int i = 0; i < level && i < upgrade.Levels.Count; i++)
                m_Amounts[(int)upgrade.Levels[i].Effect] += upgrade.Levels[i].Amount;
        }

        /// <summary><c>(base + flat) × (1 + percent)</c>.</summary>
        public float Apply(float baseValue, UpgradeEffect flat, UpgradeEffect percent)
        {
            return (baseValue + this[flat]) * (1f + this[percent]);
        }
    }
}
