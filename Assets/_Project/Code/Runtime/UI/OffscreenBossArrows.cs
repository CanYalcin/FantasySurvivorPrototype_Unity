using System.Collections.Generic;
using Game.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime
{
    /// <summary>
    /// Points at each living boss that is off screen, from the edge of this rect (GAME_DESIGN_OVERVIEW.md, Section 3;
    /// TECHNICAL_DESIGN.md, Section 7.9). The colour and size tell a mini-boss from the stage boss.
    /// </summary>
    /// <remarks>
    /// Place it under the safe-area root of the overlay canvas. The arrow sprite points right. The fixed set of arrows is
    /// reused every frame, so nothing allocates.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class OffscreenBossArrows : MonoBehaviour
    {
        private const float k_Inset = 48f;
        private const float k_StageBossScale = 1.5f;

        private static readonly Color s_MiniBoss = new Color(1f, 0.45f, 0.2f);
        private static readonly Color s_StageBoss = new Color(1f, 0.15f, 0.15f);

        [SerializeField]
        private Image[] m_Arrows = new Image[0];

        private BossTracker m_Bosses;
        private Camera m_Camera;

        public void Initialize(BossTracker bosses, Camera camera)
        {
            m_Bosses = bosses;
            m_Camera = camera;
            Refresh();
        }

        private void LateUpdate()
        {
            if (m_Bosses != null)
                Refresh();
        }

        public void Refresh()
        {
            IReadOnlyList<Enemy> bosses = m_Bosses.Living;
            int shown = 0;
            for (int i = 0; i < bosses.Count && shown < m_Arrows.Length; i++)
            {
                // A cleared boss stays listed until the next gameplay tick, which a pause can hold back. A teleporting one is nowhere.
                if (bosses[i].IsTargetable && !IsVisible(bosses[i]))
                    Show(m_Arrows[shown++], bosses[i]);
            }

            for (int i = shown; i < m_Arrows.Length; i++)
                m_Arrows[i].enabled = false;
        }

        // On screen as soon as any part of the body is.
        private bool IsVisible(Enemy boss)
        {
            float radius = boss.Definition.CollisionRadius;
            float halfHeight = m_Camera.orthographicSize + radius;
            float halfWidth = m_Camera.orthographicSize * m_Camera.aspect + radius;
            Vector2 offset = boss.Position - (Vector2)m_Camera.transform.position;
            return Mathf.Abs(offset.x) <= halfWidth && Mathf.Abs(offset.y) <= halfHeight;
        }

        private void Show(Image arrow, Enemy boss)
        {
            // In an overlay canvas, world positions are screen pixels.
            Vector2 target = transform.InverseTransformPoint((Vector2)m_Camera.WorldToScreenPoint(boss.Position));
            Rect rect = ((RectTransform)transform).rect;
            Vector2 position = ScreenEdgeRules.EdgePoint(rect, target - rect.center, k_Inset);
            Vector2 direction = target - position;

            bool isStageBoss = boss.Definition.Role == EnemyRole.StageBoss;
            float scale = isStageBoss ? k_StageBossScale : 1f;
            arrow.enabled = true;
            arrow.color = isStageBoss ? s_StageBoss : s_MiniBoss;
            RectTransform arrowTransform = arrow.rectTransform;
            arrowTransform.localPosition = position;
            arrowTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            arrowTransform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
