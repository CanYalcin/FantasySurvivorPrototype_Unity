using System;
using System.Collections.Generic;
using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime
{
    /// <summary>
    /// Stage Selection: the wallet, a card per stage and Play, which needs a selected stage (GAME_DESIGN_OVERVIEW.md,
    /// Menus and navigation; TECHNICAL_DESIGN.md, Section 11).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StageSelectionScreen : MonoBehaviour
    {
        [SerializeField]
        [Tooltip("Copied once per stage under its own parent, whose layout places the cards.")]
        private StageCard m_CardTemplate;

        [SerializeField] private Button m_PlayButton;
        [SerializeField] private TMP_Text m_Gold;

        [SerializeField]
        [Tooltip("Shown while the last save failed.")]
        private GameObject m_SaveFailed;

        [SerializeField]
        [Tooltip("The dot on the Upgrades button: something can be bought.")]
        private GameObject m_UpgradeHint;

        private readonly List<StageCard> m_Cards = new List<StageCard>();
        private ProgressionService m_Progression;
        private Action<StageDefinition> m_OnPlay;
        private StageDefinition m_Selected;

        public void Initialize(IReadOnlyList<StageDefinition> stages, ProgressionService progression, LocalizationService localization,
            Action<StageDefinition> play)
        {
            m_Progression = progression;
            m_OnPlay = play;
            for (int i = 0; i < stages.Count; i++)
            {
                StageCard card = Instantiate(m_CardTemplate, m_CardTemplate.transform.parent);
                card.Initialize(stages[i], localization, Select);
                card.gameObject.SetActive(true);
                m_Cards.Add(card);
            }

            m_CardTemplate.gameObject.SetActive(false);
            ClearSelection();
            if (gameObject.activeInHierarchy)
                OnEnable();
        }

        /// <summary>For every entry from the Main Menu or a run; returning from a screen opened here keeps the selection.</summary>
        public void ClearSelection() => Select(null);

        /// <summary>Called by the Play button's click event. Works once, because the scene changes after it.</summary>
        public void Play()
        {
            if (m_Selected == null || !m_PlayButton.interactable)
                return;

            m_PlayButton.interactable = false;
            m_OnPlay(m_Selected);
        }

        // Only while open: the progression outlives the scene, and Unity calls no OnDestroy on a panel that was never open.
        private void OnEnable()
        {
            if (m_Progression == null)
                return;

            m_Progression.SaveIfNeeded();
            m_Progression.Changed -= Refresh;
            m_Progression.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            if (m_Progression != null)
                m_Progression.Changed -= Refresh;
        }

        private void Select(StageDefinition stage)
        {
            m_Selected = stage;
            m_PlayButton.interactable = stage != null;
            foreach (StageCard card in m_Cards)
                card.IsSelected = card.Stage == stage;
        }

        private void Refresh()
        {
            m_Gold.SetText("{0}", m_Progression.Gold);
            m_SaveFailed.SetActive(m_Progression.HasUnsavedChanges);
            m_UpgradeHint.SetActive(m_Progression.CanBuyAny);
            foreach (StageCard card in m_Cards)
                card.ShowResult(m_Progression.ResultFor(card.Stage.Id));
        }
    }
}
