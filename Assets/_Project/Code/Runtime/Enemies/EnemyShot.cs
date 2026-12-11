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
        }
    }
}
