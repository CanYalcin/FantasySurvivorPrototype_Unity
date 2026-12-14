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

        private Transform m_Transform;
        private Vector2 m_Position;

        private ProjectileSpec m_Spec;
        /// <summary>What it was fired with.</summary>
        public ProjectileSpec Spec => m_Spec;

        internal float Travelled;
        internal int Hits;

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
            Hits = 0;
            HitEnemies.Clear();

            FaceVelocity();
            m_Transform.localScale = new Vector3(spec.Size.x, spec.Size.y, 1f);
            if (m_Renderer != null)
            {
                m_Renderer.sprite = spec.Sprite;
                m_Renderer.color = spec.Color;
            }

            Position = spec.Position;
        }

        /// <summary>
        /// Flies to where the player is now, once, and may hit every enemy again. Returns false when it already is there.
        /// </summary>
        internal bool TurnBack(Vector2 player)
        {
            Vector2 way = player - m_Position;
            float distance = way.magnitude;
            if (distance < 0.1f)
                return false;

            m_Spec.Returns = false;
            m_Spec.Velocity = way * (m_Spec.Velocity.magnitude / distance);
            m_Spec.Range = distance;
            Travelled = 0f;
            Hits = 0;
            HitEnemies.Clear();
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
