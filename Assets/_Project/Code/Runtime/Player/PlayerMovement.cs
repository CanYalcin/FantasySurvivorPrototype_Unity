using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Runtime
{
    /// <summary>
    /// Moves the player by Transform from the Move action (TECHNICAL_DESIGN.md, Section 7.1). No physics.
    /// </summary>
    /// <remarks>
    /// The Move action (Player/Move in the project-wide actions) is fed by the keyboard and by the On-Screen Stick,
    /// which drives <c>&lt;Gamepad&gt;/leftStick</c>. Input is clamped to length 1, so diagonal movement is never faster
    /// than straight movement, while analog deflection below full still moves more slowly.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class PlayerMovement : MonoBehaviour
    {
        [SerializeField]
        [Tooltip("Vector2 movement action (Player/Move).")]
        private InputActionReference m_MoveAction;

        [SerializeField, Min(0f)]
        [Tooltip("World units per second at full deflection. Initial prototype value, not a balance decision.")]
        private float m_MoveSpeed = 5f;

        [SerializeField, Min(0.05f)]
        [Tooltip("Radius used against obstacles and the play-area edge, in world units.")]
        private float m_CollisionRadius = 0.5f;

        private InputAction m_Move;

        public float CollisionRadius => m_CollisionRadius;

        /// <summary>The configured base move speed, before passives.</summary>
        public float BaseMoveSpeed => m_MoveSpeed;

        private float m_CurrentMoveSpeed = -1f;

        /// <summary>Sets the move speed from the player's stats.</summary>
        public void SetMoveSpeed(float speed) => m_CurrentMoveSpeed = speed;

        /// <summary>The current or last non-zero movement direction (unit length), for fixed-direction attacks.</summary>
        public Vector2 FacingDirection { get; private set; } = Vector2.right;

        /// <summary>The velocity applied this frame, in world units per second.</summary>
        public Vector2 Velocity { get; private set; }

        private void Awake()
        {
            if (m_MoveAction == null || m_MoveAction.action == null)
            {
                Debug.LogError("[PlayerMovement] The Move action reference is not assigned.", this);
                enabled = false;
                return;
            }

            m_Move = m_MoveAction.action;
        }

        private void OnEnable()
        {
            // Project-wide actions are normally enabled at startup; this only covers the case where they are not.
            // The shared action is deliberately not disabled in OnDisable.
            if (m_Move != null && !m_Move.enabled)
                m_Move.Enable();
        }

        /// <summary>The player's current world position.</summary>
        public Vector2 Position
        {
            get => transform.position;
            set => transform.position = new Vector3(value.x, value.y, transform.position.z);
        }

        /// <summary>Reads the movement input and moves the player. Called by RunSession; there is no Update().</summary>
        public void Tick(float deltaTime)
        {
            if (!enabled || m_Move == null)
                return;

            Vector2 input = Vector2.ClampMagnitude(m_Move.ReadValue<Vector2>(), 1f);
            Velocity = input * (m_CurrentMoveSpeed >= 0f ? m_CurrentMoveSpeed : m_MoveSpeed);

            if (input != Vector2.zero)
                FacingDirection = input.normalized;

            transform.position += (Vector3)(Velocity * deltaTime);
        }
    }
}
