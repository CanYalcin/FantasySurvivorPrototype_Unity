using System;
using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime
{
    /// <summary>One stage in Stage Selection: its name, best result and whether it is hard (TECHNICAL_DESIGN.md, Section 11).</summary>
    [DisallowMultipleComponent]
    public sealed class StageCard : MonoBehaviour
    {
        [SerializeField] private Button m_Button;
        [SerializeField, Tooltip("Shown while this stage is selected.")] private GameObject m_Selected;
        [SerializeField, Tooltip("Red background and label; shown on a hard stage.")] private GameObject m_Hard;
        [SerializeField] private TMP_Text m_Title;
        [SerializeField] private TMP_Text m_Result;

        private LocalizationService m_Localization;

        public StageDefinition Stage { get; private set; }

        public bool IsSelected
        {
            get => m_Selected.activeSelf;
            set => m_Selected.SetActive(value);
        }

        public bool IsHard => m_Hard.activeSelf;
        public string NameText => m_Title.text;
        public string ResultText => m_Result.text;

        public void Initialize(StageDefinition stage, LocalizationService localization, Action<StageDefinition> onSelected)
        {
            Stage = stage;
            m_Localization = localization;
            m_Hard.SetActive(stage.IsHard);
            m_Button.onClick.AddListener(() => onSelected(stage));
        }

        /// <param name="result">Null before the stage's first run.</param>
        public void ShowResult(StageResult result)
        {
            m_Title.text = m_Localization.Get(Stage.NameKey); // here, because the language may have changed
            if (result == null)
                m_Result.text = string.Empty;
            else if (result.IsCleared)
                m_Result.text = m_Localization.Format("stage.cleared", ResultsScreen.Clock(result.FastestVictorySeconds));
            else
                m_Result.text = m_Localization.Format("stage.best", ResultsScreen.Clock(result.BestSeconds));
        }
    }
}
