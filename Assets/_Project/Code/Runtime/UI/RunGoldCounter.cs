using Game.Core;
using TMPro;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// The compact Run Gold counter at the top right of the HUD (TECHNICAL_DESIGN.md, Section 7.9). Updates immediately
    /// when Run Gold changes; no coin objects or floating text.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RunGoldCounter : MonoBehaviour
    {
        [SerializeField]
        private TMP_Text m_Text;

        private RunState m_Progress;

        public void Initialize(RunState progress)
        {
            m_Progress = progress;
            m_Progress.RunGoldChanged += Refresh;
            Refresh();
        }

        private void OnDestroy()
        {
            if (m_Progress != null)
                m_Progress.RunGoldChanged -= Refresh;
        }

        private void Refresh()
        {
            if (m_Text != null)
                m_Text.SetText("{0}", m_Progress.RunGold);
        }
    }
}
