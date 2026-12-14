using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>What collecting a pickup gives.</summary>
    public enum PickupKind
    {
        Xp,

        /// <summary>Heals the player; never merges and gives no XP.</summary>
        Health,
    }

    /// <summary>
    /// One XP or health pickup. <see cref="PickupSystem"/> spawns, ticks and despawns it (TECHNICAL_DESIGN.md, Section 7.8).
    /// </summary>
    /// <remarks>Has no <c>Update()</c>. An XP pickup's colour and size follow its value's tier; a health pickup has its own look.</remarks>
    [DisallowMultipleComponent]
    public sealed class Pickup : MonoBehaviour
    {
        [SerializeField]
        private SpriteRenderer m_Renderer;

        [SerializeField]
        [Tooltip("Colour per tier (1–4, 5–19, 20+ XP). Placeholders.")]
        private Color[] m_TierColors =
        {
            new Color(0.35f, 0.65f, 1f),
            new Color(0.35f, 0.95f, 0.45f),
            new Color(1f, 0.45f, 0.3f),
        };

        [SerializeField]
        [Tooltip("World size per tier. Placeholders.")]
        private float[] m_TierScales = { 0.25f, 0.35f, 0.45f };

        // Pink-magenta and larger than every XP tier, because the largest XP tier is already red-orange.
        [SerializeField] private Color m_HealthColor = new Color(1f, 0.3f, 0.75f);
        [SerializeField, Tooltip("World size of a health pickup; larger than every XP tier.")] private float m_HealthScale = 0.6f;

        private Transform m_Transform;
        private Vector2 m_Position;

        /// <summary>Index in the PickupSystem registry; -1 while pooled.</summary>
        internal int RegistryIndex { get; set; } = -1;

        /// <summary>Current speed while pulled, in units per second.</summary>
        internal float Speed { get; set; }

        /// <summary>Seconds until a pickup of <see cref="PickupSystem.PullAllXp"/> is at the player; 0 for any other.</summary>
        internal float ArrivesIn { get; set; }

        public int Value { get; private set; }
        public PickupKind Kind { get; private set; }
        public bool IsPulled { get; internal set; }

        public Vector2 Position
        {
            get => m_Position;
            internal set
            {
                m_Position = value;
                m_Transform.position = new Vector3(value.x, value.y, 0f);
            }
        }

        internal void Initialize(int value, Vector2 position)
        {
            // Awake does not run for instances created in EditMode tests; every life starts here, so cache here.
            if (m_Transform == null)
                m_Transform = transform;
            if (m_Renderer == null)
                m_Renderer = GetComponent<SpriteRenderer>();

            IsPulled = false;
            Speed = 0f;
            ArrivesIn = 0f;
            Kind = PickupKind.Xp;
            SetValue(value);
            Position = position;
        }

        internal void InitializeHealth(Vector2 position)
        {
            Initialize(0, position);
            Kind = PickupKind.Health;
            if (m_Renderer != null)
                m_Renderer.color = m_HealthColor;
            m_Transform.localScale = new Vector3(m_HealthScale, m_HealthScale, 1f);
        }

        internal void AddValue(int value)
        {
            SetValue(Value + value);
        }

        internal void ResetForPool()
        {
            Value = 0;
            Kind = PickupKind.Xp;
            IsPulled = false;
            Speed = 0f;
            RegistryIndex = -1;
        }

        private void SetValue(int value)
        {
            Value = value;
            int tier = PickupTiers.TierFor(value);
            if (m_Renderer != null && tier < m_TierColors.Length)
                m_Renderer.color = m_TierColors[tier];
            if (tier < m_TierScales.Length)
                m_Transform.localScale = new Vector3(m_TierScales[tier], m_TierScales[tier], 1f);
        }
    }
}
