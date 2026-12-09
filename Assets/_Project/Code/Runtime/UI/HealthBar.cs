using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime
{
    /// <summary>
    /// The HUD health bar (GAME_DESIGN_OVERVIEW.md, Gameplay HUD; TECHNICAL_DESIGN.md, Section 7.9). Bar only, no number.
    /// </summary>
    /// <remarks>
    /// Updates when health changes, never every frame. The fill is a plain image whose right anchor follows the health
    /// fraction, so it needs no sprite (a Filled image needs one, and the built-in rounded sprite distorts when filled).
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class HealthBar : MonoBehaviour
    {
        [SerializeField]
        [Tooltip("Plain image stretched over the bar; its right anchor shows the current health fraction.")]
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
            if (m_Fill == null)
                return;

            RectTransform rect = m_Fill.rectTransform;
            rect.anchorMax = new Vector2(Mathf.Clamp01(current / maximum), rect.anchorMax.y);
        }
    }
}
