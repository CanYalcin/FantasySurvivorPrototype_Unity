using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// Authored configuration for one enemy type (TECHNICAL_DESIGN.md, Sections 7.4 and 8).
    /// </summary>
    /// <remarks>
    /// Read-only at runtime: per-enemy values such as current health live on the Enemy component.
    /// All numbers are prototype values, not balance decisions.
    /// </remarks>
    [CreateAssetMenu(menuName = "Game/Enemy Definition", fileName = "EnemyDefinition")]
    public sealed class EnemyDefinition : ScriptableObject
    {
        [SerializeField]
        [Tooltip("Stable ID for content lookups and save data. Do not change once in use.")]
        private string m_Id;

        [SerializeField, Min(1f)]
        [Tooltip("Prototype value.")]
        private float m_MaxHealth = 10f;

        [SerializeField, Min(0f)]
        [Tooltip("World units per second. Prototype value.")]
        private float m_MoveSpeed = 2.5f;

        [SerializeField]
        private EnemyBehaviour m_Behaviour;

        [Header("Placeholder visuals")]
        [SerializeField]
        private Color m_Tint = Color.white;

        [SerializeField, Min(0.1f)]
        private float m_Scale = 1f;

        public string Id => m_Id;
        public float MaxHealth => m_MaxHealth;
        public float MoveSpeed => m_MoveSpeed;
        public EnemyBehaviour Behaviour => m_Behaviour;
        public Color Tint => m_Tint;
        public float Scale => m_Scale;
    }
}
