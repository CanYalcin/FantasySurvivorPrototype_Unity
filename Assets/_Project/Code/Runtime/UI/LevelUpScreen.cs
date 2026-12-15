using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime
{
    /// <summary>
    /// The mandatory level-up screen (GAME_DESIGN_OVERVIEW.md, Level-up choices; TECHNICAL_DESIGN.md, Section 7.7): three
    /// cards side by side in landscape and stacked in portrait, and the reroll button while a reroll can change the
    /// choices. It cannot be dismissed; the back action is ignored while it is open.
    /// </summary>
    /// <remarks>
    /// Taps are ignored for 0.3 s after each new set of choices, so a tap meant for movement does not pick a card. Works at
    /// <c>Time.timeScale</c> 0 (unscaled time). The component is enabled only while the screen is shown.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class LevelUpScreen : MonoBehaviour
    {
        private const float k_TapLockSeconds = 0.3f;

        [SerializeField] private GameObject m_Root;
        [SerializeField] private LocalizedText m_Title;
        [SerializeField] private LevelUpCard[] m_Cards = new LevelUpCard[0];
        [SerializeField] private Button m_RerollButton;
        [SerializeField] private TMP_Text m_RerollLabel;

        [Header("Card layout")]
        [SerializeField] private Vector2 m_LandscapeCardSize = new Vector2(440f, 560f);
        [SerializeField] private Vector2 m_PortraitCardSize = new Vector2(900f, 330f);
        [SerializeField] private float m_Gap = 36f;

        private LevelUpFlow m_Flow;
        private LocalizationService m_Localization;
        private EconomyConfig m_Economy;
        private float m_ShownAt;
        private bool m_Landscape;

        public void Initialize(LevelUpFlow flow, LocalizationService localization, EconomyConfig economy)
        {
            m_Flow = flow;
            m_Localization = localization;
            m_Economy = economy;
            if (m_Title != null)
                m_Title.Initialize(localization);

            for (int i = 0; i < m_Cards.Length; i++)
            {
                int index = i;
                m_Cards[i].Button.onClick.AddListener(() => OnCardPressed(index));
            }

            if (m_RerollButton != null)
                m_RerollButton.onClick.AddListener(OnRerollPressed);

            m_Flow.ChoicesChanged += Refresh;
            m_Flow.Closed += Hide;
            m_Localization.LanguageChanged += OnLanguageChanged;
            Hide();
        }

        /// <summary>Picks a card as if tapped, ignoring the tap lock. For tests and tools.</summary>
        public void Choose(int index) => m_Flow.Choose(index);

        private void OnDestroy()
        {
            if (m_Flow == null)
                return;
            m_Flow.ChoicesChanged -= Refresh;
            m_Flow.Closed -= Hide;
            m_Localization.LanguageChanged -= OnLanguageChanged;
        }

        // The cards can wait behind the pause menu while the language changes.
        private void OnLanguageChanged()
        {
            if (enabled)
                Refresh();
        }

        private void LateUpdate()
        {
            bool landscape = Screen.width >= Screen.height;
            if (landscape != m_Landscape)
                Layout(landscape);
        }

        private void Refresh()
        {
            m_Root.SetActive(true);
            enabled = true;
            m_ShownAt = Time.unscaledTime;

            for (int i = 0; i < m_Cards.Length; i++)
            {
                bool used = i < m_Flow.Choices.Count;
                m_Cards[i].gameObject.SetActive(used);
                if (used)
                    m_Cards[i].Show(m_Flow.Choices[i], m_Localization, m_Economy);
            }

            Layout(Screen.width >= Screen.height);

            bool canReroll = m_Flow.CanReroll;
            if (m_RerollButton != null)
                m_RerollButton.gameObject.SetActive(canReroll);
            if (canReroll && m_RerollLabel != null)
                m_RerollLabel.text = m_Localization.Format("levelup.reroll", 1);
        }

        private void Hide()
        {
            if (m_Root != null)
                m_Root.SetActive(false);
            enabled = false;
        }

        private void OnCardPressed(int index)
        {
            if (Time.unscaledTime - m_ShownAt < k_TapLockSeconds)
                return;

            m_Flow.Choose(index);
        }

        private void OnRerollPressed()
        {
            if (Time.unscaledTime - m_ShownAt < k_TapLockSeconds)
                return;

            m_Flow.Reroll();
        }

        // Landscape: cards side by side; portrait: stacked. Positions are set directly, centred on the screen.
        private void Layout(bool landscape)
        {
            m_Landscape = landscape;
            int count = 0;
            for (int i = 0; i < m_Cards.Length; i++)
                if (m_Cards[i].gameObject.activeSelf)
                    count++;

            Vector2 size = landscape ? m_LandscapeCardSize : m_PortraitCardSize;
            float step = (landscape ? size.x : size.y) + m_Gap;
            float start = -(count - 1) * step * 0.5f;
            int slot = 0;
            for (int i = 0; i < m_Cards.Length; i++)
            {
                if (!m_Cards[i].gameObject.activeSelf)
                    continue;

                var rect = (RectTransform)m_Cards[i].transform;
                rect.sizeDelta = size;
                float offset = start + step * slot++;
                rect.anchoredPosition = landscape ? new Vector2(offset, -20f) : new Vector2(0f, -offset - 20f);
            }
        }
    }
}
