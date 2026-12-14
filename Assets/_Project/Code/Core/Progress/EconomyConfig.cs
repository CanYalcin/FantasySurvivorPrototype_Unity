using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// Economy configuration (TECHNICAL_DESIGN.md, Section 8). Holds the XP curve, the fallback amounts, the
    /// initial wallet and the victory reward.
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

        [SerializeField, Min(0f)]
        [Tooltip("Extra XP per level squared, so late levels take longer. [Open].")]
        private float m_XpAcceleration;

        [SerializeField, Range(0f, 1f)]
        [Tooltip("Fraction of max health restored by the Heal fallback choice. Value [Open].")]
        private float m_HealFraction = 0.2f;

        [SerializeField, Min(0)]
        [Tooltip("Run Gold given by the Gold fallback choice. Value [Open].")]
        private int m_FallbackGold = 25;

        [SerializeField, Range(0f, 1f)]
        [Tooltip("Fraction of max health restored by a health pickup. Value [Open].")]
        private float m_HealthPickupFraction = 0.15f;

        [SerializeField, Min(0)]
        [Tooltip("Gold a new player starts with. Placeholder until the upgrades have prices; [Open].")]
        private int m_InitialGold = 100;

        public int InitialGold => m_InitialGold;

        [SerializeField, Min(0)]
        [Tooltip("Gold added to the run's Gold when the run is won. Placeholder until the upgrades have prices; [Open].")]
        private int m_VictoryReward = 100;

        public int VictoryReward => m_VictoryReward;
        [SerializeField, Min(0f)]
        [Tooltip("Seconds after an ordinary enemy's health pickup in which no other ordinary enemy drops one. Value [Open].")]
        private float m_HealthPickupInterval = 30f;

        public float HealthPickupInterval => m_HealthPickupInterval;
        public float HealFraction => m_HealFraction;
        public float HealthPickupFraction => m_HealthPickupFraction;
        public int FallbackGold => m_FallbackGold;

        public int XpToNextLevel(int level)
        {
            return XpCurve.ToNextLevel(level, m_XpBase, m_XpGrowth, m_XpAcceleration);
        }
    }
}
