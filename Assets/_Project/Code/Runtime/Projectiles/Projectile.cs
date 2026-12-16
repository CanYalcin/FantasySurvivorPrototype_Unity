using System.Collections.Generic;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// One pooled projectile. <see cref="ProjectileSystem"/> spawns, moves and despawns it (TECHNICAL_DESIGN.md,
    /// Section 9.2); it has no <c>Update()</c>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Projectile : MonoBehaviour
    {
        [SerializeField]
        [Tooltip("Cached renderer for the placeholder look.")]
        private SpriteRenderer m_Renderer;

        private const float k_ReturnDamage = 0.5f;
        private const float k_ReturnSpeed = 1.6f;
        private const float k_ReturnHitInterval = 0.4f;
        private const float k_LongestReturn = 3f;
        private const float k_HomeDistance = 0.3f;

        private Transform m_Transform;
        private Vector2 m_Position;

        private ProjectileSpec m_Spec;
        /// <summary>What it was fired with.</summary>
        public ProjectileSpec Spec => m_Spec;

        internal float Travelled { get; private set; }
        internal int Hits;

        /// <summary>True on the way back to the player.</summary>
        public bool IsReturning { get; private set; }

        /// <summary>Its hit radius now: it widens on the way out and narrows again on the way back.</summary>
        public float HitRadius => m_Spec.Radius * Scale;

        private float Scale => m_Spec.Growth > 0f ? 1f + m_Spec.Growth * m_Grown : 1f;

        private float m_Grown; // 0 when fired, 1 at the end of its range
        private float m_TurnDistance; // from the player when it turned; 0 until it flies home
        private float m_ReturnSeconds;
        private float m_NextFreshHits;

        // Enemies this projectile has hit; reused across lives, so spawning allocates nothing once warmed up.
        // shortcut: a pooled enemy that dies and respawns while this projectile flies is not hit by it again; rare and harmless.
        internal readonly HashSet<Enemy> HitEnemies = new HashSet<Enemy>();

        public Vector2 Position
        {
            get => m_Position;
            internal set
            {
                m_Position = value;
                m_Transform.position = new Vector3(value.x, value.y, 0f);
            }
        }

        internal void Launch(in ProjectileSpec spec)
        {
            // Awake does not run for instances created in EditMode tests, so cache here.
            if (m_Transform == null)
                m_Transform = transform;
            if (m_Renderer == null)
                m_Renderer = GetComponent<SpriteRenderer>();

            m_Spec = spec;
            Travelled = 0f;
            m_Grown = 0f;
            Hits = 0;
            IsReturning = false;
            HitEnemies.Clear();

            FaceVelocity();
            ShowSize();
            if (m_Renderer != null)
            {
                m_Renderer.sprite = spec.Sprite;
                m_Renderer.color = spec.Color;
            }

            Position = spec.Position;
        }

        /// <summary>Counts the distance flown and shows the size that goes with it.</summary>
        internal void Travel(float distance)
        {
            Travelled += distance;
            if (m_Spec.Growth <= 0f)
                return;

            if (!IsReturning)
                m_Grown = Travelled / m_Spec.Range;
            ShowSize();
        }

        private void ShowSize()
        {
            Vector2 size = m_Spec.Size * Scale;
            m_Transform.localScale = new Vector3(size.x, size.y, 1f);
        }

        /// <summary>Starts the way back: faster, half the damage, any number of hits.</summary>
        internal void TurnBack()
        {
            IsReturning = true;
            m_ReturnSeconds = 0f;
            m_TurnDistance = 0f;
            m_NextFreshHits = k_ReturnHitInterval;
            HitEnemies.Clear();
            m_Spec.Returns = false;
            m_Spec.Damage *= k_ReturnDamage;
            m_Spec.MaxHits = int.MaxValue;
            m_Spec.Range = float.PositiveInfinity;
            m_Spec.Velocity *= k_ReturnSpeed;
        }

        /// <summary>Aims at the player, wherever they are now. Returns false once it has arrived, or has followed for too long.</summary>
        internal bool FlyHome(Vector2 player, float deltaTime)
        {
            Vector2 way = player - m_Position;
            float distance = way.magnitude;
            float speed = m_Spec.Velocity.magnitude;
            m_ReturnSeconds += deltaTime;
            if (distance <= Mathf.Max(k_HomeDistance, speed * deltaTime) || m_ReturnSeconds > k_LongestReturn)
                return false;

            if (m_TurnDistance <= 0f)
                m_TurnDistance = distance;
            m_Grown = Mathf.Min(1f, distance / m_TurnDistance);

            // An enemy that stays in its path, such as one that chases the player, is hit again now and then.
            if (m_ReturnSeconds >= m_NextFreshHits)
            {
                m_NextFreshHits += k_ReturnHitInterval;
                HitEnemies.Clear();
            }

            m_Spec.Velocity = way * (speed / distance);
            FaceVelocity();
            return true;
        }

        private void FaceVelocity() =>
            m_Transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(m_Spec.Velocity.y, m_Spec.Velocity.x) * Mathf.Rad2Deg);

        internal void ResetForPool()
        {
            m_Spec = default;
            HitEnemies.Clear();
            if (m_Renderer != null)
                m_Renderer.sprite = null;
        }
    }
}
