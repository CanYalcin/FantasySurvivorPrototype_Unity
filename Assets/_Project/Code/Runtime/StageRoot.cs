using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// The Stage scene's composition root (TECHNICAL_DESIGN.md, Sections 4 and 6).
    /// </summary>
    /// <remarks>
    /// Lives as long as the Stage scene. Reads the application context from <see cref="App.Services"/> in
    /// <c>Awake</c> and wires the scene: it passes services and the specific <see cref="Game.Core.ContentCatalog"/>
    /// definitions each system needs. It contains wiring only, no gameplay or UI logic. Other scene objects
    /// never access <see cref="App"/> themselves.
    /// It owns the only gameplay <c>Update()</c>, which ticks the <see cref="RunSession"/>.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class StageRoot : MonoBehaviour
    {
        [SerializeField]
        private PlayerMovement m_Player;

        [SerializeField]
        [Tooltip("The gameplay camera (orthographic); its visible area keeps on-screen pickups from merging.")]
        private Camera m_Camera;

        [SerializeField]
        private PlayerHealth m_PlayerHealth;

        [SerializeField]
        private Enemy m_EnemyPrefab;

        [SerializeField]
        [Tooltip("Parent for pooled enemy instances.")]
        private Transform m_EnemyContainer;

        [SerializeField]
        [Tooltip("The character's built-in basic attack (the prototype has one fixed character).")]
        private SkillDefinition m_BasicAttack;

        [Header("XP")]
        [SerializeField]
        private EconomyConfig m_Economy;

        [SerializeField]
        private Pickup m_PickupPrefab;

        [SerializeField]
        [Tooltip("Parent for pooled XP pickups.")]
        private Transform m_PickupContainer;

        [SerializeField]
        private PickupSettings m_PickupSettings = PickupSettings.Default;

        [Header("Feedback and HUD")]
        [SerializeField]
        private PlayerHitFeedback m_PlayerHitFeedback;

        [SerializeField]
        private HealthBar m_HealthBar;

        [SerializeField]
        private XpBar m_XpBar;

        [SerializeField]
        private LowHealthOverlay m_LowHealthOverlay;

        [SerializeField]
        private DefeatOverlay m_DefeatOverlay;

        [SerializeField]
        private MeleeArcView m_MeleeArcView;

        /// <summary>The current run; null if the scene is not wired correctly.</summary>
        public RunSession Run { get; private set; }

        private void Awake()
        {
            // Fails fast with App's error message if the application bootstrap did not complete.
            _ = App.Services;

            if (m_Player == null || m_Camera == null || m_PlayerHealth == null || m_EnemyPrefab == null || m_EnemyContainer == null || m_BasicAttack == null ||
                m_Economy == null || m_PickupPrefab == null || m_PickupContainer == null ||
                m_PlayerHitFeedback == null || m_HealthBar == null || m_XpBar == null || m_LowHealthOverlay == null || m_DefeatOverlay == null ||
                m_MeleeArcView == null)
            {
                Debug.LogError("[StageRoot] A player, enemy, skill, XP, feedback or HUD reference is not assigned.", this);
                enabled = false;
                return;
            }

            var skills = new SkillSystem();
            SkillInstance basicAttack = skills.Add(m_BasicAttack);
            if (basicAttack == null)
            {
                enabled = false;
                return;
            }

            Run = new RunSession(m_Player, m_PlayerHealth, new EnemySystem(m_EnemyPrefab, m_EnemyContainer), skills,
                new PickupSystem(m_PickupPrefab, m_PickupContainer, m_PickupSettings), new RunState(m_Economy), new RunEvents());

            m_PlayerHitFeedback.Initialize(m_PlayerHealth);
            m_HealthBar.Initialize(m_PlayerHealth);
            m_XpBar.Initialize(Run.Progress);
            m_LowHealthOverlay.Initialize(m_PlayerHealth);
            m_DefeatOverlay.Initialize(Run.Controller);
            m_MeleeArcView.Initialize(basicAttack);
        }

        private void Update()
        {
            // RunSession stops simulating once the run has ended; pause gating is added with PauseController.
            Run.Tick(Time.deltaTime, VisibleWorldArea(m_Camera));
        }

        private static Rect VisibleWorldArea(Camera view)
        {
            float halfHeight = view.orthographicSize;
            float halfWidth = halfHeight * view.aspect;
            Vector3 centre = view.transform.position;
            return new Rect(centre.x - halfWidth, centre.y - halfHeight, halfWidth * 2f, halfHeight * 2f);
        }
    }
}
