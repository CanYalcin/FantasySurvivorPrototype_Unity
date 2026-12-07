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
        private Enemy m_EnemyPrefab;

        [SerializeField]
        [Tooltip("Parent for pooled enemy instances.")]
        private Transform m_EnemyContainer;

        /// <summary>The current run; null if the scene is not wired correctly.</summary>
        public RunSession Run { get; private set; }

        private void Awake()
        {
            // Fails fast with App's error message if the application bootstrap did not complete.
            _ = App.Services;

            if (m_Player == null || m_EnemyPrefab == null || m_EnemyContainer == null)
            {
                Debug.LogError("[StageRoot] Player, enemy prefab or enemy container reference is not assigned.", this);
                enabled = false;
                return;
            }

            Run = new RunSession(m_Player, new EnemySystem(m_EnemyPrefab, m_EnemyContainer));
        }

        private void Update()
        {
            // Run-state and pause gating are added with RunController and PauseController.
            Run.Tick(Time.deltaTime);
        }
    }
}
