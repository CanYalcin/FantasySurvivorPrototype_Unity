using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// The bar above a boss's head, a child of the boss's own prefab (TECHNICAL_DESIGN.md, Section 7.4), so each of two
    /// living bosses shows its own and ordinary enemies carry nothing.
    /// </summary>
    /// <remarks>
    /// World-space sprites above the crowd. The fill is scaled from its left edge and redrawn only when the health or the
    /// pooled boss's life changed. The bar undoes the boss's scale, so it has the same size on every boss.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class BossHealthBar : MonoBehaviour
    {
        private const float k_Gap = 0.6f;

        [SerializeField]
        private Enemy m_Enemy;

        [SerializeField]
        [Tooltip("The fill sprite's transform; centred, one unit wide at scale 1.")]
        private Transform m_Fill;

        [SerializeField, Min(0.1f)]
        private float m_Width = 1.6f;

        private int m_ShownSerial;
        private float m_ShownHealth = -1f;
        private bool m_IsShown = true;

        private void LateUpdate()
        {
            Refresh();
        }

        public void Refresh()
        {
            if (!m_Enemy.IsActive)
                return;

            if (m_ShownSerial != m_Enemy.SpawnSerial)
            {
                m_ShownSerial = m_Enemy.SpawnSerial;
                m_ShownHealth = -1f;
                float scale = m_Enemy.Definition.Scale;
                transform.localScale = new Vector3(1f / scale, 1f / scale, 1f);
                transform.localPosition = new Vector3(0f, 0.5f + k_Gap / scale, 0f); // the body is one unit wide before scaling
            }

            if (m_IsShown == m_Enemy.IsHidden)
            {
                m_IsShown = !m_Enemy.IsHidden;
                for (int i = 0; i < transform.childCount; i++)
                    transform.GetChild(i).gameObject.SetActive(m_IsShown);
            }

            float health = m_Enemy.CurrentHealth;
            if (health == m_ShownHealth)
                return;

            m_ShownHealth = health;
            float width = m_Width * Mathf.Clamp01(health / m_Enemy.MaxHealth);
            m_Fill.localScale = new Vector3(width, m_Fill.localScale.y, 1f);
            m_Fill.localPosition = new Vector3((width - m_Width) * 0.5f, 0f, 0f);
        }
    }
}
