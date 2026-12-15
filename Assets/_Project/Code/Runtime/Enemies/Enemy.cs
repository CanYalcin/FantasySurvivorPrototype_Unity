using Game.Core;
using UnityEngine;
using UnityEngine.Pool;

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

        [SerializeField]
        [Tooltip("Optional warning line (a child sprite, disabled by default) that chargers show before dashing.")]
        private SpriteRenderer m_Telegraph;

        [SerializeField, Min(0.01f)]
        private float m_TelegraphWidth = 0.5f;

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

        [SerializeField]
        [Tooltip("Burn damage per second; applies while the burn end time is set.")]
        private float m_BurnDps;
        private SkillRecord m_BurnSource;

        [SerializeField]
        [Tooltip("Run time at which the burn ends; 0 while not burning.")]
        private float m_BurnEndTime;

        [SerializeField]
        private float m_NextBurnTime;

        [SerializeField]
        [Tooltip("Fraction of move speed removed while slowed.")]
        private float m_SlowFactor;

        [SerializeField]
        [Tooltip("Run time at which the slow ends; 0 while not slowed.")]
        private float m_SlowEndTime;

        [SerializeField]
        [Tooltip("Run time at which the stun ends; 0 while not stunned.")]
        private float m_StunEndTime;

        private EnemyTickBehaviour m_Behaviour;
        private Health m_Health;
        private Transform m_Transform;
        private Vector2 m_Position;
        private Vector2 m_PreviousPosition;
        private float m_DamageMultiplier = 1f;
        private EliteSettings m_Elite;

        /// <summary>Index in the EnemySystem registry; -1 while pooled.</summary>
        internal int RegistryIndex { get; set; } = -1;

        /// <summary>Unique per spawn within a run, so a holder of a pooled enemy can tell that the instance was reused.</summary>
        public int SpawnSerial { get; internal set; }

        /// <summary>The pool this instance returns to.</summary>
        internal ObjectPool<Enemy> Pool { get; set; }

        /// <summary>True while a despawn requested during the tick is waiting to be applied.</summary>
        internal bool IsDespawnPending { get; set; }

        /// <summary>Set by the spawn director for swarm enemies until they were on screen; they start farther away.</summary>
        internal bool AwaitsView { get; set; }

        /// <summary>Set by EnemySystem at every spawn; applies to every hit and burn tick.</summary>
        internal float DamageTakenMultiplier { get; set; } = 1f;

        /// <summary>How long the white hit flash lasts, in seconds of run time.</summary>
        internal const float k_HitFlashSeconds = 0.1f;

        /// <summary>Seconds between burn damage ticks; the first lands this long after a burn starts.</summary>
        internal const float k_BurnInterval = 0.5f;

        // Placeholder status tints, in priority order after the hit flash: stun, slow, burn.
        private static readonly Color s_StunTint = new Color(0.6f, 0.6f, 0.6f);
        private static readonly Color s_SlowTint = new Color(0.55f, 0.8f, 1f);
        private static readonly Color s_BurnTint = new Color(1f, 0.55f, 0.2f);

        public EnemyDefinition Definition => m_Definition;
        public float CurrentHealth => IsActive ? m_Health.Current : 0f;
        public float MaxHealth => IsActive ? m_Health.Maximum : 0f;

        /// <summary>True from the killing hit until EnemySystem.RemoveDead removes the enemy in tick step 7.</summary>
        public bool IsDead => IsActive && m_Health.IsDead;
        public EnemyBehaviourState BehaviourState => m_BehaviourState;

        public bool IsElite => m_Elite != null;

        /// <summary>The golden ring an elite wears; null for everyone else.</summary>
        internal Transform EliteMarker { get; set; }

        // What an elite changes; everything that deals with a living enemy reads these instead of its definition.
        private float SizeMultiplier => m_Elite != null ? m_Elite.SizeMultiplier : 1f;
        public float Scale => m_Definition.Scale * SizeMultiplier;
        public float CollisionRadius => m_Definition.CollisionRadius * SizeMultiplier;
        public float ContactRange => m_Definition.ContactRange * SizeMultiplier;
        public float StunResistance => m_Definition.StunResistance * (m_Elite != null ? m_Elite.StunMultiplier : 1f);
        public int XpReward => m_Definition.XpReward * (m_Elite != null ? m_Elite.XpMultiplier : 1);
        public float GoldChance => m_Elite != null ? 1f : m_Definition.GoldChance;
        public int GoldAmount => m_Definition.GoldAmount * (m_Elite != null ? m_Elite.GoldMultiplier : 1);
        public float HealthDropChance => m_Elite != null ? m_Elite.HealthDropChance : m_Definition.HealthDropChance;

        /// <summary>
        /// True while it is gone for a moment, such as a teleporting boss: not drawn, and it neither hurts nor can be hurt. Its
        /// behaviour and a burn that already runs go on.
        /// </summary>
        public bool IsHidden { get; private set; }

        /// <summary>Whether skills may choose and hit it.</summary>
        public bool IsTargetable => IsActive && !IsDead && !IsHidden;

        /// <summary>True while the enemy is registered with the EnemySystem (spawned and not yet despawned).</summary>
        public bool IsActive => RegistryIndex >= 0;

        /// <summary>The strength multiplier for this enemy's damage (contact and shots), set at spawn.</summary>
        public float DamageMultiplier => m_DamageMultiplier;

        /// <summary>True while a warning line is shown (a charger's wind-up).</summary>
        public bool IsTelegraphing { get; private set; }

        public bool IsBurning => m_BurnEndTime > 0f;
        public bool IsSlowed => m_SlowEndTime > 0f;
        public bool IsStunned => m_StunEndTime > 0f;

        /// <summary>What behaviours multiply the move speed by: 0 while stunned, 1 − slow while slowed, otherwise 1.</summary>
        public float MoveSpeedMultiplier => IsStunned ? 0f : IsSlowed ? 1f - m_SlowFactor : 1f;

        /// <summary>The position at the start of the enemy's last tick (or its spawn position), for swept projectile hits.</summary>
        public Vector2 PreviousPosition => m_PreviousPosition;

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
        internal bool Initialize(EnemyDefinition definition, Vector2 position, float healthMultiplier = 1f, float damageMultiplier = 1f,
            EliteSettings elite = null)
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
            m_Elite = elite;
            float maxHealth = definition.MaxHealth * healthMultiplier * (elite != null ? elite.HealthMultiplier : 1f);
            m_DamageMultiplier = damageMultiplier * (elite != null ? elite.DamageMultiplier : 1f);
            if (m_Health == null)
                m_Health = new Health(maxHealth);
            else
                m_Health.Reset(maxHealth);

            m_NextContactTime = 0f;
            m_FlashEndTime = 0f;
            ClearStatuses();
            IsDespawnPending = false;

            m_Transform.localScale = new Vector3(Scale, Scale, 1f);
            if (m_Renderer != null)
                m_Renderer.color = definition.Tint;

            Position = position;
            m_PreviousPosition = position;
            HideTelegraph();
            SetHidden(false);
            return true;
        }

        internal void SetHidden(bool hidden)
        {
            IsHidden = hidden;
            if (m_Renderer != null)
                m_Renderer.enabled = !hidden;
        }

        /// <summary>Moves at once, without sweeping through what lies between (projectiles measure from the previous position).</summary>
        internal void JumpTo(Vector2 position)
        {
            Position = position;
            m_PreviousPosition = position;
        }

        /// <summary>
        /// Applies damage (enemies have no defence yet) and, unless <paramref name="flash"/> is false, starts the hit
        /// flash. Use EnemySystem.ApplyDamage; only burn ticks call this directly, without the flash.
        /// </summary>
        internal float TakeDamage(float damage, float runTime, bool flash = true)
        {
            float taken = m_Health.ApplyDamage(damage * DamageTakenMultiplier, 0f);
            if (taken > 0f && flash)
            {
                m_FlashEndTime = runTime + k_HitFlashSeconds;
                RefreshTint();
            }

            return taken;
        }

        /// <summary>Lets the behaviour answer its death, such as an exploder. Use from the kill handler only.</summary>
        internal void NotifyKilled(EnemyHazardSystem hazards) => m_Behaviour.OnKilled(this, hazards);

        /// <summary>Starts or refreshes a burn: the rate and end time are replaced, the tick schedule kept. Use EnemySystem.ApplyBurn.</summary>
        internal void ApplyBurn(float damagePerSecond, float duration, float runTime, SkillRecord source = null)
        {
            m_BurnSource = source;
            if (!IsBurning)
                m_NextBurnTime = runTime + k_BurnInterval;
            m_BurnDps = damagePerSecond;
            m_BurnEndTime = runTime + duration;
            RefreshTint();
        }

        /// <summary>Applies a slow unless a stronger one is active; an equal one never shortens it. Use EnemySystem.ApplySlow.</summary>
        internal void ApplySlow(float factor, float duration, float runTime)
        {
            if (IsSlowed && factor < m_SlowFactor)
                return;

            float end = runTime + duration;
            if (IsSlowed && factor == m_SlowFactor)
            {
                m_SlowEndTime = Mathf.Max(m_SlowEndTime, end);
                return;
            }

            m_SlowFactor = Mathf.Clamp01(factor);
            m_SlowEndTime = end;
            RefreshTint();
        }

        /// <summary>Stuns until at least <paramref name="runTime"/> + <paramref name="duration"/>. Use EnemySystem.ApplyStun.</summary>
        internal void ApplyStun(float duration, float runTime)
        {
            m_StunEndTime = Mathf.Max(m_StunEndTime, runTime + duration);
            RefreshTint();
        }

        internal void Tick(in EnemyTickContext context, float deltaTime)
        {
            m_PreviousPosition = m_Position;
            UpdateStatuses(context.RunTime);

            // A dead enemy waits for removal in tick step 7: it neither moves nor deals contact damage.
            if (m_Health.IsDead)
            {
                HideTelegraph();
                return;
            }

            // A stunned enemy neither moves nor deals contact damage; a charger's warning hides until it resumes.
            if (IsStunned)
            {
                HideTelegraph();
                return;
            }

            m_Behaviour.Tick(this, m_BehaviourState, context, deltaTime);

            // After movement and before the contact check, so contact uses the resolved position (Section 7.10).
            if (context.World != null)
                Position = context.World.Resolve(m_Position, CollisionRadius, confined: m_Definition.Role != EnemyRole.Ordinary);

            // An enemy its behaviour removed this tick (for example an exploder) deals no contact damage as well.
            if (!IsDespawnPending && !IsHidden)
                TryContactDamage(context);
        }

        // After movement, so contact uses this frame's position (TECHNICAL_DESIGN.md, Section 9.1).
        private void TryContactDamage(in EnemyTickContext context)
        {
            float damage = m_Definition.ContactDamage * m_DamageMultiplier;
            if (damage <= 0f || context.RunTime < m_NextContactTime)
                return;

            float range = ContactRange;
            if ((context.PlayerPosition - m_Position).sqrMagnitude > range * range)
                return;

            context.Player.TakeDamage(damage);
            m_NextContactTime = context.RunTime + m_Definition.ContactCooldown;
        }

        /// <summary>Shows the warning line from the enemy along <paramref name="direction"/>, <paramref name="length"/> long.</summary>
        internal void ShowTelegraph(Vector2 direction, float length)
        {
            IsTelegraphing = true;
            if (m_Telegraph == null)
                return;

            Transform line = m_Telegraph.transform;
            float scale = m_Definition != null ? Scale : 1f;
            line.position = (Vector3)(m_Position + direction * (length * 0.5f));
            line.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            // The line is a child, so undo the enemy's own scale.
            line.localScale = new Vector3(length / scale, m_TelegraphWidth / scale, 1f);
            m_Telegraph.enabled = true;
        }

        internal void HideTelegraph()
        {
            IsTelegraphing = false;
            if (m_Telegraph != null)
                m_Telegraph.enabled = false;
        }

        // Ends the flash and expired statuses and deals due burn ticks, then shows the tint of what remains.
        private void UpdateStatuses(float runTime)
        {
            bool changed = false;
            if (m_FlashEndTime > 0f && runTime >= m_FlashEndTime)
            {
                m_FlashEndTime = 0f;
                changed = true;
            }

            if (IsBurning)
            {
                while (m_NextBurnTime <= runTime && m_NextBurnTime <= m_BurnEndTime && !m_Health.IsDead)
                {
                    float taken = TakeDamage(m_BurnDps * k_BurnInterval, runTime, flash: false);
                    m_BurnSource?.Add(taken);
                    m_NextBurnTime += k_BurnInterval;
                }

                if (runTime >= m_BurnEndTime)
                {
                    m_BurnEndTime = 0f;
                    m_BurnDps = 0f;
                    changed = true;
                }
            }

            if (IsSlowed && runTime >= m_SlowEndTime)
            {
                m_SlowEndTime = 0f;
                m_SlowFactor = 0f;
                changed = true;
            }

            if (IsStunned && runTime >= m_StunEndTime)
            {
                m_StunEndTime = 0f;
                changed = true;
            }

            if (changed)
                RefreshTint();
        }

        private void RefreshTint()
        {
            if (m_Renderer == null || m_Definition == null)
                return;

            m_Renderer.color = m_FlashEndTime > 0f ? Color.white
                : IsStunned ? s_StunTint
                : IsSlowed ? s_SlowTint
                : IsBurning ? s_BurnTint
                : m_Definition.Tint;
        }

        private void ClearStatuses()
        {
            m_BurnDps = 0f;
            m_BurnSource = null;
            m_BurnEndTime = 0f;
            m_NextBurnTime = 0f;
            m_SlowFactor = 0f;
            m_SlowEndTime = 0f;
            m_StunEndTime = 0f;
        }

        /// <summary>Clears all runtime state so nothing survives into the next use of this instance.</summary>
        internal void ResetForPool()
        {
            m_Definition = null;
            m_Elite = null;
            m_Behaviour = null;
            m_BehaviourState = null;
            m_NextContactTime = 0f;
            m_FlashEndTime = 0f;
            ClearStatuses();
            HideTelegraph();
            SetHidden(false);
            RegistryIndex = -1;
            IsDespawnPending = false;
        }
    }
}
