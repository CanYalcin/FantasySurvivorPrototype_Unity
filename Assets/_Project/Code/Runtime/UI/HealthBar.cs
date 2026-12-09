using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// The player's health bar, drawn above the character's head and moving with it (GAME_DESIGN_OVERVIEW.md, Gameplay
    /// HUD; TECHNICAL_DESIGN.md, Section 7.9). Bar only, no number.
    /// </summary>
    /// <remarks>
    /// World-space sprites, drawn above enemies so the crowd never hides it. The fill is scaled from its left edge. It
    /// updates when health changes visibly, never every frame.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class HealthBar : MonoBehaviour
    {
        // Regeneration changes health every frame; smaller steps than this are not redrawn. Empty and full are always
        // shown exactly.
        private const float k_MinVisibleStep = 0.005f;

        [SerializeField]
        [Tooltip("The fill sprite's transform, set up as the full bar; its X scale shows the health fraction.")]
        private Transform m_Fill;

        private PlayerHealth m_Health;
        private float m_FullWidth;
        private float m_LeftEdge;
        private float m_ShownFraction = 1f;

        public void Initialize(PlayerHealth health)
        {
            m_Health = health;
            if (m_Fill != null)
            {
                m_FullWidth = m_Fill.localScale.x;
                m_LeftEdge = m_Fill.localPosition.x - m_FullWidth * 0.5f;
            }

            m_Health.HealthChanged += OnHealthChanged;
            OnHealthChanged(health.Current, health.Maximum);
        }

        private void OnDestroy()
        {
            if (m_Health != null)
                m_Health.HealthChanged -= OnHealthChanged;
        }

        private void OnHealthChanged(float current, float maximum)
        {
            if (m_Fill == null)
                return;

            float fraction = Mathf.Clamp01(current / maximum);
            if (Mathf.Abs(fraction - m_ShownFraction) < k_MinVisibleStep && fraction > 0f && fraction < 1f)
                return;

            m_ShownFraction = fraction;
            float width = m_FullWidth * fraction;
            Vector3 scale = m_Fill.localScale;
            m_Fill.localScale = new Vector3(width, scale.y, scale.z);
            Vector3 position = m_Fill.localPosition;
            m_Fill.localPosition = new Vector3(m_LeftEdge + width * 0.5f, position.y, position.z);
        }
    }
}
