using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// Economy configuration (TECHNICAL_DESIGN.md, Section 8). Holds the XP curve parameters for now; starting Gold,
    /// victory reward and fallback amounts join it in later phases.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Economy Config", fileName = "EconomyConfig")]
    public sealed class EconomyConfig : ScriptableObject
    {
        [SerializeField, Min(1)]
        [Tooltip("XP needed from level 1 to 2. Temporary value; [Open].")]
        private int m_XpBase = 5;

        [SerializeField, Min(0)]
        [Tooltip("Extra XP needed per level after that. Temporary value; [Open].")]
        private int m_XpGrowth = 3;

        public int XpToNextLevel(int level)
        {
            return XpCurve.ToNextLevel(level, m_XpBase, m_XpGrowth);
        }
    }
}
