using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// One enemy instance. Owns its runtime state; <see cref="EnemySystem"/> spawns, ticks and despawns it
    /// (TECHNICAL_DESIGN.md, Section 7.4).
    /// </summary>
    /// <remarks>
    /// Has no <c>Update()</c>. The runtime fields are serialized only so they are visible in the Inspector for
    /// debugging; they are reset whenever the instance is returned to or taken from the pool.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class Enemy : MonoBehaviour
    {
        [SerializeField]
        [Tooltip("Cached renderer, used for the placeholder tint.")]
        private SpriteRenderer m_Renderer;

        [Header("Runtime state (debug view)")]
        [SerializeField]
        private EnemyDefinition m_Definition;

        [SerializeReference]
        private EnemyBehaviourState m_BehaviourState;

        [SerializeField]
        [Tooltip("Run time at which this enemy may next deal contact damage.")]
        private float m_NextContactTime;

        [SerializeField]
        [Tooltip("Run time at which the white hit flash ends; 0 while not flashing.")]
        private float m_FlashEndTime;

        private EnemyTickBehaviour m_Behaviour;
        private Health m_Health;
        private Transform m_Transform;
        private Vector2 m_Position;

        /// <summary>Index in the EnemySystem registry; -1 while pooled.</summary>
        internal int RegistryIndex { get; set; } = -1;

        /// <summary>True while a despawn requested during the tick is waiting to be applied.</summary>
        internal bool IsDespawnPending { get; set; }

        /// <summary>How long the white hit flash lasts, in seconds of run time.</summary>
        internal const float k_HitFlashSeconds = 0.1f;

        public EnemyDefinition Definition => m_Definition;
        public float CurrentHealth => IsActive ? m_Health.Current : 0f;

        /// <summary>True from the killing hit until EnemySystem.RemoveDead removes the enemy in tick step 7.</summary>
        public bool IsDead => IsActive && m_Health.IsDead;
        public EnemyBehaviourState BehaviourState => m_BehaviourState;

        /// <summary>True while the enemy is registered with the EnemySystem (spawned and not yet despawned).</summary>
        public bool IsActive => RegistryIndex >= 0;

        /// <summary>World position. Cached so that enemy-to-enemy checks do not read the Transform; set it only here.</summary>
        public Vector2 Position
        {
            get => m_Position;
            set
            {
                m_Position = value;
                m_Transform.position = new Vector3(value.x, value.y, 0f);
            }
        }

        private void Awake()
        {
            m_Transform = transform;
            if (m_Renderer == null)
                m_Renderer = GetComponent<SpriteRenderer>();
        }

        /// <summary>Prepares a pooled instance for a new life. Returns false if the definition is unusable.</summary>
        internal bool Initialize(EnemyDefinition definition, Vector2 position)
        {
            var behaviour = definition.Behaviour as EnemyTickBehaviour;
            if (behaviour == null)
            {
                Debug.LogError($"[Enemy] Definition '{definition.name}' has no behaviour that EnemySystem can tick.", definition);
                return false;
            }

            // Awake does not run for instances created in EditMode tests; every life starts here, so cache them here too.
            if (m_Transform == null)
                m_Transform = transform;
            if (m_Renderer == null)
                m_Renderer = GetComponent<SpriteRenderer>();

            m_Definition = definition;
            m_Behaviour = behaviour;
            m_BehaviourState = behaviour.CreateState();
            if (m_Health == null)
                m_Health = new Health(definition.MaxHealth);
            else
                m_Health.Reset(definition.MaxHealth);

            m_NextContactTime = 0f;
            m_FlashEndTime = 0f;
            IsDespawnPending = false;

            m_Transform.localScale = new Vector3(definition.Scale, definition.Scale, 1f);
            if (m_Renderer != null)
                m_Renderer.color = definition.Tint;

            Position = position;
            return true;
        }

        /// <summary>Applies damage (enemies have no defence yet) and starts the hit flash. Use EnemySystem.ApplyDamage.</summary>
        internal float TakeDamage(float damage, float runTime)
        {
            float taken = m_Health.ApplyDamage(damage, 0f);
            if (taken > 0f)
            {
                m_FlashEndTime = runTime + k_HitFlashSeconds;
                if (m_Renderer != null)
                    m_Renderer.color = Color.white;
            }

            return taken;
        }

        internal void Tick(in EnemyTickContext context, float deltaTime)
        {
            if (m_FlashEndTime > 0f && context.RunTime >= m_FlashEndTime)
            {
                m_FlashEndTime = 0f;
                if (m_Renderer != null)
                    m_Renderer.color = m_Definition.Tint;
            }

            // A dead enemy waits for removal in tick step 7: it neither moves nor deals contact damage.
            if (m_Health.IsDead)
                return;

            m_Behaviour.Tick(this, m_BehaviourState, context, deltaTime);

            // After movement and before the contact check, so contact uses the resolved position (Section 7.10).
            if (context.World != null)
                Position = context.World.Resolve(m_Position, m_Definition.CollisionRadius);

            // An enemy its behaviour removed this tick (for example an exploder) deals no contact damage as well.
            if (!IsDespawnPending)
                TryContactDamage(context);
        }

        // After movement, so contact uses this frame's position (TECHNICAL_DESIGN.md, Section 9.1).
        private void TryContactDamage(in EnemyTickContext context)
        {
            float damage = m_Definition.ContactDamage;
            if (damage <= 0f || context.RunTime < m_NextContactTime)
                return;

            float range = m_Definition.ContactRange;
            if ((context.PlayerPosition - m_Position).sqrMagnitude > range * range)
                return;

            context.Player.TakeDamage(damage);
            m_NextContactTime = context.RunTime + m_Definition.ContactCooldown;
        }

        /// <summary>Clears all runtime state so nothing survives into the next use of this instance.</summary>
        internal void ResetForPool()
        {
            m_Definition = null;
            m_Behaviour = null;
            m_BehaviourState = null;
            m_NextContactTime = 0f;
            m_FlashEndTime = 0f;
            RegistryIndex = -1;
            IsDespawnPending = false;
        }
    }
}
