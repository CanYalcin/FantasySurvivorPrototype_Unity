using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// Fits this RectTransform to <see cref="Screen.safeArea"/> (TECHNICAL_DESIGN.md, Section 7.1).
    /// </summary>
    /// <remarks>
    /// Place it on a direct child of a full-screen Screen Space - Overlay canvas. HUD elements go under this root.
    /// The layout is re-applied whenever the safe area or the screen size changes, for example after a rotation.
    /// </remarks>
    [RequireComponent(typeof(RectTransform))]
    [DisallowMultipleComponent]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform m_Rect;
        private Rect m_AppliedSafeArea;
        private Vector2Int m_AppliedScreenSize;

        private void Awake()
        {
            m_Rect = (RectTransform)transform;
            Apply();
        }

        private void Update()
        {
            if (Screen.safeArea != m_AppliedSafeArea ||
                Screen.width != m_AppliedScreenSize.x ||
                Screen.height != m_AppliedScreenSize.y)
            {
                Apply();
            }
        }

        private void Apply()
        {
            var screenSize = new Vector2(Screen.width, Screen.height);
            if (screenSize.x <= 0f || screenSize.y <= 0f)
                return;

            Rect safeArea = Screen.safeArea;
            m_Rect.anchorMin = safeArea.min / screenSize;
            m_Rect.anchorMax = safeArea.max / screenSize;
            m_Rect.offsetMin = Vector2.zero;
            m_Rect.offsetMax = Vector2.zero;

            m_AppliedSafeArea = safeArea;
            m_AppliedScreenSize = new Vector2Int(Screen.width, Screen.height);
        }
    }
}
