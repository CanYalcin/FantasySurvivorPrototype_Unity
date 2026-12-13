using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// One pooled enemy shot. <see cref="EnemyProjectileSystem"/> fires, moves and despawns it (TECHNICAL_DESIGN.md,
    /// Section 9.2); it has no <c>Update()</c>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemyShot : MonoBehaviour
    {
        private Transform m_Transform;
        private Vector2 m_Position;

        public Vector2 Velocity { get; internal set; }
        public float Damage { get; internal set; }
        internal float Range;
        internal float Travelled;

        /// <summary>True for a wave: a front across the flight direction instead of a round shot.</summary>
        public bool IsWave { get; private set; }

        /// <summary>Half the wave's width now; grows with the distance travelled.</summary>
        public float HalfWidth { get; private set; }

        internal EnemyLink Owner;
        internal bool HasHit;
        private float m_StartHalfWidth;
        private float m_GrowthPerUnit;
        private float m_MaxHalfWidth;

        public Vector2 Position
        {
            get => m_Position;
            internal set
            {
                m_Position = value;
                m_Transform.position = new Vector3(value.x, value.y, 0f);
            }
        }

        internal void Launch(Vector2 position, Vector2 velocity, float damage, float range)
        {
            // Awake does not run for instances created in EditMode tests, so cache here.
            if (m_Transform == null)
                m_Transform = transform;

            Velocity = velocity;
            Damage = damage;
            Range = range;
            Travelled = 0f;
            Position = position;
            IsWave = false;
            HalfWidth = 0f;
            Owner = default;
            HasHit = false;
        }

        internal void MakeWave(float halfWidth, float growthPerUnit, float maxHalfWidth, Enemy owner)
        {
            IsWave = true;
            Owner = new EnemyLink(owner);
            m_StartHalfWidth = halfWidth;
            m_GrowthPerUnit = growthPerUnit;
            m_MaxHalfWidth = maxHalfWidth;
            m_Transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(Velocity.y, Velocity.x) * Mathf.Rad2Deg);
            SetWaveWidth(halfWidth);
        }

        internal float WaveHalfWidthAt(float travelled) => Mathf.Min(m_StartHalfWidth + m_GrowthPerUnit * travelled, m_MaxHalfWidth);

        /// <summary>The wave's sprite is one unit wide across the flight direction, so it is drawn as wide as it hits.</summary>
        internal void SetWaveWidth(float halfWidth)
        {
            HalfWidth = halfWidth;
            m_Transform.localScale = new Vector3(halfWidth * 2f, halfWidth * 2f, 1f);
        }
    }
}
