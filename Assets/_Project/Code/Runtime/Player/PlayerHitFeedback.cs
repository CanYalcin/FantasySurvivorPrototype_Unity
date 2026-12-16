using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// A short red tint on the player sprite when the player takes damage (GAME_DESIGN_OVERVIEW.md, Gameplay HUD and
    /// player feedback; TECHNICAL_DESIGN.md, Section 7.9).
    /// </summary>
    /// <remarks>
    /// Rate-limited to one tint per 0.3 seconds however many hits land, which keeps it within the guideline of no
    /// more than three flashes per second. The component is enabled only while a tint is showing, so its
    /// <c>LateUpdate</c> costs nothing the rest of the time. It uses
    /// unscaled time, so a pause or the end of the run never freezes the player in red.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class PlayerHitFeedback : MonoBehaviour
    {
        private const float k_MinInterval = 0.3f;
        private const float k_Duration = 0.1f;

        [SerializeField]
        private SpriteRenderer m_Renderer;

        [SerializeField]
        private Color m_HitColor = new Color(1f, 0.25f, 0.25f, 1f);

        private PlayerHealth m_Health;
        private Color m_OriginalColor;
        private float m_TintStartTime = float.NegativeInfinity;

        public void Initialize(PlayerHealth health)
        {
            m_Health = health;
            m_Health.Damaged += OnDamaged;
        }

        private void Awake()
        {
            enabled = false;
        }

        private void OnDestroy()
        {
            if (m_Health != null)
                m_Health.Damaged -= OnDamaged;
        }

        private void OnDamaged(float damage)
        {
            if (m_Renderer == null || Time.unscaledTime - m_TintStartTime < k_MinInterval)
                return;

            if (!enabled)
                m_OriginalColor = m_Renderer.color;

            m_TintStartTime = Time.unscaledTime;
            m_Renderer.color = m_HitColor;
            enabled = true;
        }

        private void LateUpdate()
        {
            if (Time.unscaledTime - m_TintStartTime < k_Duration)
                return;

            m_Renderer.color = m_OriginalColor;
            enabled = false;
        }
    }
}
