using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// Fits this RectTransform to <see cref="Screen.safeArea"/> plus a fixed extra margin (TECHNICAL_DESIGN.md,
    /// Section 7.1).
    /// </summary>
    /// <remarks>
    /// Place it on a direct child of a full-screen Screen Space - Overlay canvas. HUD elements and touch controls go
    /// under this root. The margin covers rounded corners and system gesture areas that the safe area may not include.
    /// The layout is re-applied whenever the safe area or the screen size changes, for example after a rotation.
    /// </remarks>
    [RequireComponent(typeof(RectTransform))]
    [DisallowMultipleComponent]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        private const float k_BaselineDpi = 160f; // 1 dp = 1 px at 160 dpi; also the fallback when the dpi is unknown

        [SerializeField, Min(0f)]
        [Tooltip("Extra margin inside the safe area, in density-independent pixels.")]
        private float m_ExtraMarginDp = 16f;

        private RectTransform m_Rect;
        private Canvas m_Canvas;
        private Rect m_AppliedSafeArea;
        private Vector2Int m_AppliedScreenSize;
        private float m_AppliedScale;

        private void Awake()
        {
            m_Rect = (RectTransform)transform;
            m_Canvas = GetComponentInParent<Canvas>();
            Apply();
        }

        private void Update()
        {
            // The scale factor is checked too: the CanvasScaler may set it after this Awake.
            if (Screen.safeArea != m_AppliedSafeArea ||
                Screen.width != m_AppliedScreenSize.x ||
                Screen.height != m_AppliedScreenSize.y ||
                CanvasScale() != m_AppliedScale)
            {
                Apply();
            }
        }

        /// <summary>
        /// Converts a margin in dp to canvas units. An unknown dpi (0 or NaN) counts as 160 and a non-positive canvas
        /// scale as 1, so the margin is never zero or infinite.
        /// </summary>
        public static float MarginInCanvasUnits(float marginDp, float dpi, float canvasScale)
        {
            float pixels = marginDp * (dpi > 0f ? dpi : k_BaselineDpi) / k_BaselineDpi;
            return pixels / (canvasScale > 0f ? canvasScale : 1f);
        }

        private float CanvasScale()
        {
            return m_Canvas != null && m_Canvas.scaleFactor > 0f ? m_Canvas.scaleFactor : 1f;
        }

        private void Apply()
        {
            var screenSize = new Vector2(Screen.width, Screen.height);
            if (screenSize.x <= 0f || screenSize.y <= 0f)
                return;

            Rect safeArea = Screen.safeArea;
            m_Rect.anchorMin = safeArea.min / screenSize;
            m_Rect.anchorMax = safeArea.max / screenSize;

            // Offsets are in canvas units, so convert the margin from screen pixels by the canvas scale factor.
            float scale = CanvasScale();
            float margin = MarginInCanvasUnits(m_ExtraMarginDp, Screen.dpi, scale);
            m_Rect.offsetMin = new Vector2(margin, margin);
            m_Rect.offsetMax = new Vector2(-margin, -margin);

            m_AppliedScale = scale;
            m_AppliedSafeArea = safeArea;
            m_AppliedScreenSize = new Vector2Int(Screen.width, Screen.height);
        }
    }
}
