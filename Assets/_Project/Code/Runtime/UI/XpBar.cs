using Game.Core;
using TMPro;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// The XP bar along the top of the safe area, with the level number large at its right end (GAME_DESIGN_OVERVIEW.md, Gameplay
    /// HUD; TECHNICAL_DESIGN.md, Section 7.9).
    /// </summary>
    /// <remarks>Updates on XP changes only, never every frame; the level text uses the allocation-free SetText.</remarks>
    [DisallowMultipleComponent]
    public sealed class XpBar : MonoBehaviour
    {
        [SerializeField]
        [Tooltip("Plain image stretched over the bar; its right anchor shows progress through the current level.")]
        private RectTransform m_Fill;

        [SerializeField]
        private TMP_Text m_LevelText;

        private RunState m_Progress;
        private int m_ShownLevel = -1;

        /// <summary>The bar's rectangle, for placing other overlays below it.</summary>
        public RectTransform Rect => (RectTransform)transform;

        /// <summary>The level number's rectangle; the number is taller than the bar, so overlays clear it too.</summary>
        public RectTransform LevelTextRect => m_LevelText != null ? m_LevelText.rectTransform : Rect;

        public void Initialize(RunState progress)
        {
            m_Progress = progress;
            m_Progress.XpChanged += Refresh;
            Refresh();
        }

        private void OnDestroy()
        {
            if (m_Progress != null)
                m_Progress.XpChanged -= Refresh;
        }

        private void Refresh()
        {
            if (m_Fill != null)
            {
                float fraction = Mathf.Clamp01((float)m_Progress.Xp / m_Progress.XpToNextLevel);
                m_Fill.anchorMax = new Vector2(fraction, m_Fill.anchorMax.y);
            }

            if (m_LevelText != null && m_Progress.Level != m_ShownLevel)
            {
                m_ShownLevel = m_Progress.Level;
                m_LevelText.SetText("{0}", m_ShownLevel);
            }
        }
    }
}
