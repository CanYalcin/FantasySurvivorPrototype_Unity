using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime
{
    /// <summary>
    /// The HUD health bar (GAME_DESIGN_OVERVIEW.md, Gameplay HUD; TECHNICAL_DESIGN.md, Section 7.9). Bar only, no number.
    /// </summary>
    /// <remarks>Updates when health changes, never every frame.</remarks>
    [DisallowMultipleComponent]
    public sealed class HealthBar : MonoBehaviour
    {
        [SerializeField]
        [Tooltip("Filled, horizontal image showing the current health fraction.")]
        private Image m_Fill;

        private PlayerHealth m_Health;

        public void Initialize(PlayerHealth health)
        {
            m_Health = health;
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
            if (m_Fill != null)
                m_Fill.fillAmount = current / maximum;
        }
    }
}
