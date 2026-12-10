using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// Placeholder play-area edge: dark ground outside the area and a light border line (TECHNICAL_DESIGN.md, Section
    /// 7.10). The final edge visuals and camera behaviour are decided with the art style.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayAreaBorderView : MonoBehaviour
    {
        private const float k_OutsideDepth = 30f;

        [SerializeField]
        [Tooltip("A white square sprite one world unit wide.")]
        private Sprite m_Square;

        [SerializeField]
        private Color m_OutsideColor = new Color(0.05f, 0.05f, 0.06f, 1f);

        [SerializeField]
        private Color m_LineColor = new Color(0.8f, 0.8f, 0.82f, 1f);

        [SerializeField, Min(0.01f)]
        private float m_LineWidth = 0.15f;

        public void Initialize(Vector2 areaSize)
        {
            float halfWidth = areaSize.x * 0.5f;
            float halfHeight = areaSize.y * 0.5f;
            float outerWidth = areaSize.x + k_OutsideDepth * 2f;

            // Outside ground: top and bottom span the full outer width, left and right fill the sides.
            AddRect("Outside Top", new Vector2(0f, halfHeight + k_OutsideDepth * 0.5f), new Vector2(outerWidth, k_OutsideDepth), m_OutsideColor, -9);
            AddRect("Outside Bottom", new Vector2(0f, -halfHeight - k_OutsideDepth * 0.5f), new Vector2(outerWidth, k_OutsideDepth), m_OutsideColor, -9);
            AddRect("Outside Left", new Vector2(-halfWidth - k_OutsideDepth * 0.5f, 0f), new Vector2(k_OutsideDepth, areaSize.y), m_OutsideColor, -9);
            AddRect("Outside Right", new Vector2(halfWidth + k_OutsideDepth * 0.5f, 0f), new Vector2(k_OutsideDepth, areaSize.y), m_OutsideColor, -9);

            // Border line along the edge.
            AddRect("Border Top", new Vector2(0f, halfHeight), new Vector2(areaSize.x + m_LineWidth, m_LineWidth), m_LineColor, -8);
            AddRect("Border Bottom", new Vector2(0f, -halfHeight), new Vector2(areaSize.x + m_LineWidth, m_LineWidth), m_LineColor, -8);
            AddRect("Border Left", new Vector2(-halfWidth, 0f), new Vector2(m_LineWidth, areaSize.y + m_LineWidth), m_LineColor, -8);
            AddRect("Border Right", new Vector2(halfWidth, 0f), new Vector2(m_LineWidth, areaSize.y + m_LineWidth), m_LineColor, -8);
        }

        private void AddRect(string name, Vector2 centre, Vector2 size, Color color, int sortingOrder)
        {
            var rect = new GameObject(name);
            rect.transform.SetParent(transform, false);
            rect.transform.position = centre;
            rect.transform.localScale = new Vector3(size.x, size.y, 1f);
            var renderer = rect.AddComponent<SpriteRenderer>();
            renderer.sprite = m_Square;
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;
        }
    }
}
