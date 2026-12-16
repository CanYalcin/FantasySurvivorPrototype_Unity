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

        [SerializeField]
        private EnemyRole m_Role;

        [SerializeField]
        [Tooltip("This enemy's own prefab, with an Enemy component on its root (usually a variant of the shared Enemy prefab). Empty uses the shared prefab.")]
        private GameObject m_Prefab;

        [Header("Status resistance (TECHNICAL_DESIGN.md, Section 7.6)")]
        [SerializeField, Min(0f)]
        [Tooltip("Multiplies the duration of stuns on this enemy: 1 = normal, 0 = immune.")]
        private float m_StunResistance = 1f;

        [SerializeField, Min(0f)]
        [Tooltip("Multiplies the strength of slows on this enemy: 1 = normal, 0.5 = half as slowed.")]
        private float m_SlowResistance = 1f;

        [Header("Contact (TECHNICAL_DESIGN.md, Section 7.3)")]
        [SerializeField, Min(0f)]
        [Tooltip("Damage per contact hit before defence. 0 = no contact damage. Prototype value.")]
        private float m_ContactDamage;

        [SerializeField, Min(0f)]
        [Tooltip("World units between enemy and player centres within which contact hits. Must be longer than the behaviour's stopping distance.")]
        private float m_ContactRange = 1f;

        [SerializeField, Min(0.05f)]
        [Tooltip("Seconds between this enemy's contact hits. Prototype value.")]
        private float m_ContactCooldown = 1f;

        [SerializeField, Min(0.05f)]
        [Tooltip("Radius used against obstacles and the play-area edge, in world units.")]
        private float m_CollisionRadius = 0.4f;

        [Header("Rewards")]
        [SerializeField, Min(0)]
        [Tooltip("XP of the pickup this enemy drops when killed; 0 drops nothing.")]
        private int m_XpReward = 1;

        [SerializeField]
        [Tooltip("A kill gives the XP of exactly one level at once, for mini-bosses.")]
        private bool m_GivesLevel;

        [SerializeField, Range(0f, 1f)]
        [Tooltip("Chance that a kill adds Run Gold. Value [Open].")]
        private float m_GoldChance;

        [SerializeField, Min(0)]
        [Tooltip("Run Gold added when the Gold chance succeeds. Value [Open].")]
        private int m_GoldAmount;

        [SerializeField, Range(0f, 1f)]
        [Tooltip("Chance that a kill drops a health pickup. Value [Open].")]
        private float m_HealthDropChance;

        [Header("Placeholder visuals")]
        [SerializeField]
        private Color m_Tint = Color.white;

        [SerializeField, Min(0.1f)]
        private float m_Scale = 1f;

        public string Id => m_Id;
        public float MaxHealth => m_MaxHealth;
        public float MoveSpeed => m_MoveSpeed;
        public EnemyBehaviour Behaviour => m_Behaviour;
        public EnemyRole Role => m_Role;
        public GameObject Prefab => m_Prefab;
        public float StunResistance => m_StunResistance;
        public float SlowResistance => m_SlowResistance;
        public float ContactDamage => m_ContactDamage;
        public float ContactRange => m_ContactRange;
        public float ContactCooldown => m_ContactCooldown;
        public float CollisionRadius => m_CollisionRadius;
        public int XpReward => m_XpReward;
        public bool GivesLevel => m_GivesLevel;
        public float GoldChance => m_GoldChance;
        public int GoldAmount => m_GoldAmount;
        public float HealthDropChance => m_HealthDropChance;
        public Color Tint => m_Tint;
        public float Scale => m_Scale;
    }
}
