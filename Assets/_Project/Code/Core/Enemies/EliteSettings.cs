using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// What makes an elite stronger than an ordinary enemy of its type (TECHNICAL_DESIGN.md, Section 7.4). One asset for
    /// every type; all values are [Open].
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Elite Settings", fileName = "EliteSettings")]
    public sealed class EliteSettings : ScriptableObject
    {
        [SerializeField, Min(1f)] private float m_HealthMultiplier = 4f;
        [SerializeField, Min(1f)] private float m_DamageMultiplier = 1.5f;
        [SerializeField, Min(1f), Tooltip("Of the body, its collision and its contact range.")] private float m_SizeMultiplier = 1.3f;
        [SerializeField, Min(0f), Tooltip("On top of the type's own stun resistance.")] private float m_StunMultiplier = 0.5f;
        [SerializeField, Min(1)] private int m_XpMultiplier = 5;
        [SerializeField, Min(1), Tooltip("Elites always drop their Gold.")] private int m_GoldMultiplier = 5;
        [SerializeField, Range(0f, 1f)] private float m_HealthDropChance = 0.25f;

        public float HealthMultiplier => m_HealthMultiplier;
        public float DamageMultiplier => m_DamageMultiplier;
        public float SizeMultiplier => m_SizeMultiplier;
        public float StunMultiplier => m_StunMultiplier;
        public int XpMultiplier => m_XpMultiplier;
        public int GoldMultiplier => m_GoldMultiplier;
        public float HealthDropChance => m_HealthDropChance;
    }
}
