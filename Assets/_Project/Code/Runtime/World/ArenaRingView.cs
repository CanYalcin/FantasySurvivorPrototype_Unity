using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// Draws the ring of fire around the stage boss fight and lets it burn the obstacles it touches (TECHNICAL_DESIGN.md,
    /// Section 7.10). Placeholder: a line that grows to its width.
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    [DisallowMultipleComponent]
    public sealed class ArenaRingView : MonoBehaviour
    {
        private const int k_Points = 128;
        private const float k_RiseSeconds = 1f;

        [SerializeField, Min(0.01f)] private float m_Width = 0.5f;

        private LineRenderer m_Line;
        private StageWorld m_World;
        private ObstacleView m_Obstacles;
        private float m_Risen;

        public void Initialize(StageWorld world, ObstacleView obstacles)
        {
            m_Line = GetComponent<LineRenderer>();
            m_Line.enabled = false;
            m_World = world;
            m_Obstacles = obstacles;
            m_World.ArenaChanged += OnArenaChanged;
        }

        private void OnDestroy()
        {
            if (m_World != null)
                m_World.ArenaChanged -= OnArenaChanged;
        }

        private void OnArenaChanged()
        {
            bool rises = !m_Line.enabled;
            m_Line.enabled = m_World.Arena != null;
            if (m_World.Arena == null)
                return;

            Circle arena = m_World.Arena.Value;
            m_Line.positionCount = k_Points;
            for (int i = 0; i < k_Points; i++)
            {
                float angle = i * 2f * Mathf.PI / k_Points;
                m_Line.SetPosition(i, arena.Centre + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * arena.Radius);
            }

            if (!rises)
                return; // it only shrinks

            m_Obstacles.HideTouching(arena);
            m_Risen = 0f;
            m_Line.widthMultiplier = 0f;
        }

        private void Update()
        {
            if (m_Risen >= 1f || !m_Line.enabled)
                return;

            m_Risen = Mathf.Min(1f, m_Risen + Time.deltaTime / k_RiseSeconds);
            m_Line.widthMultiplier = m_Width * m_Risen;
        }
    }
}
