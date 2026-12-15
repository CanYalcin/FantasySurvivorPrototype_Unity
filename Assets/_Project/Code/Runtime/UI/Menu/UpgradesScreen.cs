using System;
using System.Collections.Generic;
using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime
{
    /// <summary>
    /// The Upgrades screen: a tab per group, a card per upgrade, and for the selected one all its levels and the button
    /// that buys the next (GAME_DESIGN_OVERVIEW.md, Permanent upgrades; TECHNICAL_DESIGN.md, Section 11).
    /// </summary>
    /// <remarks>
    /// Landscape: cards left, details right. Portrait: details below the cards. Both shrink on screens that are too small
    /// for them, such as a 4:3 tablet.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class UpgradesScreen : MonoBehaviour
    {
        private const float k_TapLockSeconds = 0.3f;

        private static readonly Color s_Bought = new Color(0.5f, 0.9f, 0.55f);
        private static readonly Color s_Next = Color.white;
        private static readonly Color s_Later = new Color(1f, 1f, 1f, 0.45f);
        private static readonly Color s_Affordable = new Color(1f, 0.82f, 0.25f);
        private static readonly Color s_TooExpensive = new Color(1f, 0.35f, 0.3f);

        [SerializeField, Tooltip("Copied once per upgrade under its own parent, whose layout places the cards.")] private UpgradeCard m_CardTemplate;
        [SerializeField, Tooltip("Marks the open tab; one per group, in the order of UpgradeGroup.")] private GameObject[] m_TabMarks = new GameObject[0];
        [SerializeField] private TMP_Text m_Gold;
        [SerializeField, Tooltip("Shown while the last save failed.")] private GameObject m_SaveFailed;

        [Header("Selected upgrade")]
        [SerializeField] private TMP_Text m_DetailName;
        [SerializeField] private TMP_Text m_DetailLevel;
        [SerializeField, Tooltip("One line per level.")] private TMP_Text[] m_LevelLines = new TMP_Text[0];
        [SerializeField] private Button m_BuyButton;
        [SerializeField] private TMP_Text m_BuyLabel;
        [SerializeField, Tooltip("Coin and price; hidden at the maximum level.")] private GameObject m_PriceRoot;
        [SerializeField] private TMP_Text m_Price;

        [Header("Layout")]
        [SerializeField, Tooltip("Anchored to the top centre.")] private GridLayoutGroup m_Grid;
        [SerializeField, Tooltip("Anchored to the top centre.")] private RectTransform m_Details;
        [SerializeField] private float m_Top = 320f;
        [SerializeField] private float m_Gap = 36f;

        private readonly List<UpgradeCard> m_AllCards = new List<UpgradeCard>();
        private ProgressionService m_Progression;
        private LocalizationService m_Localization;
        private UpgradeDefinition m_Selected;
        private Vector2 m_LaidOutSize;
        private float m_OpenedAt;

        /// <summary>It has its own sound.</summary>
        public Button BuyButton => m_BuyButton;

        /// <summary>Raised after a level was bought.</summary>
        public event Action Bought;

        public void Initialize(ProgressionService progression, LocalizationService localization)
        {
            m_Progression = progression;
            m_Localization = localization;
            foreach (UpgradeDefinition upgrade in progression.Upgrades)
            {
                UpgradeCard card = Instantiate(m_CardTemplate, m_CardTemplate.transform.parent);
                card.Initialize(upgrade, localization, Select);
                m_AllCards.Add(card);
            }

            m_CardTemplate.gameObject.SetActive(false);
            if (gameObject.activeInHierarchy)
                OnEnable();
        }

        /// <summary>Called by a tab's click event with the group's index; selects the group's first upgrade.</summary>
        public void ShowGroup(int group)
        {
            UpgradeDefinition first = null;
            int count = 0;
            foreach (UpgradeCard card in m_AllCards)
            {
                bool shown = (int)card.Upgrade.Group == group;
                card.gameObject.SetActive(shown);
                if (!shown)
                    continue;
                if (first == null)
                    first = card.Upgrade;
                count++;
            }

            int rows = (count + m_Grid.constraintCount - 1) / m_Grid.constraintCount;
            var cards = (RectTransform)m_Grid.transform;
            cards.sizeDelta = new Vector2(cards.sizeDelta.x, rows * (m_Grid.cellSize.y + m_Grid.spacing.y) - m_Grid.spacing.y);
            Layout();

            for (int i = 0; i < m_TabMarks.Length; i++)
                m_TabMarks[i].SetActive(i == group);
            Select(first);
        }

        /// <summary>
        /// Called by the Upgrade button's click event. Ignored right after opening: the button can appear under the second
        /// tap of a double tap, and there is no refund.
        /// </summary>
        public void PressBuy()
        {
            if (Time.unscaledTime - m_OpenedAt >= k_TapLockSeconds)
                Buy();
        }

        /// <summary>Buys the selected upgrade's next level, if the Gold is enough.</summary>
        public void Buy()
        {
            if (m_Selected != null && m_Progression.TryBuy(m_Selected))
                Bought?.Invoke();
        }

        /// <summary>Places the cards and the details for the screen's current size.</summary>
        public void Layout()
        {
            m_LaidOutSize = ((RectTransform)transform).rect.size;
            var grid = (RectTransform)m_Grid.transform;
            Vector2 cards = grid.rect.size;
            Vector2 details = m_Details.rect.size;
            bool landscape = m_LaidOutSize.x >= m_LaidOutSize.y;
            Vector2 needed = landscape
                ? new Vector2(cards.x + m_Gap + details.x, Mathf.Max(cards.y, details.y))
                : new Vector2(Mathf.Max(cards.x, details.x), cards.y + m_Gap + details.y);
            float scale = Mathf.Min(1f, m_LaidOutSize.x / needed.x, (m_LaidOutSize.y - m_Top) / needed.y);

            grid.localScale = m_Details.localScale = new Vector3(scale, scale, 1f);
            grid.anchoredPosition = new Vector2(landscape ? (cards.x - needed.x) * 0.5f * scale : 0f, -m_Top);
            m_Details.anchoredPosition = landscape
                ? new Vector2((needed.x - details.x) * 0.5f * scale, -m_Top)
                : new Vector2(0f, -m_Top - (cards.y + m_Gap) * scale);
        }

        // Only while open: the progression outlives the scene, and Unity calls no OnDestroy on a panel that was never open.
        private void OnEnable()
        {
            if (m_Progression == null)
                return;

            m_Progression.SaveIfNeeded();
            m_Progression.Changed -= Refresh;
            m_Progression.Changed += Refresh;
            m_OpenedAt = Time.unscaledTime;
            ShowGroup((int)UpgradeGroup.General);
        }

        private void OnDisable()
        {
            if (m_Progression != null)
                m_Progression.Changed -= Refresh;
        }

        private void LateUpdate()
        {
            if (((RectTransform)transform).rect.size != m_LaidOutSize)
                Layout();
        }

        private void Select(UpgradeDefinition upgrade)
        {
            m_Selected = upgrade;
            Refresh();
        }

        private void Refresh()
        {
            m_Gold.SetText("{0}", m_Progression.Gold);
            m_SaveFailed.SetActive(m_Progression.HasUnsavedChanges);
            foreach (UpgradeCard card in m_AllCards)
            {
                card.ShowLevel(m_Progression.LevelOf(card.Upgrade));
                card.IsSelected = card.Upgrade == m_Selected;
            }

            m_Details.gameObject.SetActive(m_Selected != null);
            if (m_Selected != null)
                RefreshDetails();
        }

        private void RefreshDetails()
        {
            int level = m_Progression.LevelOf(m_Selected);
            int maximum = m_Selected.Levels.Count;
            m_DetailName.text = m_Localization.Get(m_Selected.NameKey);
            m_DetailLevel.text = m_Localization.Format("upgrades.level", level, maximum);
            for (int i = 0; i < m_LevelLines.Length; i++)
            {
                m_LevelLines[i].gameObject.SetActive(i < maximum);
                if (i >= maximum)
                    continue;

                UpgradeLevel step = m_Selected.Levels[i];
                string effect = m_Localization.Format(UpgradeText.Key(step.Effect), m_Localization.Value(UpgradeText.Amount(step)));
                // The arrow marks the next level without relying on colour alone.
                m_LevelLines[i].text = (i == level ? "> " : string.Empty) + (i + 1) + "   " + effect;
                m_LevelLines[i].color = i < level ? s_Bought : i == level ? s_Next : s_Later;
            }

            bool maxed = m_Progression.IsMaxed(m_Selected);
            bool affordable = m_Progression.CanBuy(m_Selected);
            m_BuyButton.interactable = affordable;
            m_BuyLabel.text = m_Localization.Get(maxed ? "upgrades.max" : "upgrades.buy");
            m_PriceRoot.SetActive(!maxed);
            if (!maxed)
            {
                m_Price.SetText("{0}", m_Selected.Levels[level].Price);
                m_Price.color = affordable ? s_Affordable : s_TooExpensive;
            }
        }

    }
}
