using System.Collections.Generic;
using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime
{
    /// <summary>
    /// Each skill's share of the run's damage and its damage per second, opened from the Results screen
    /// (Docs/Specs/2026-12-15-balancing-design.md).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StatisticsPanel : MonoBehaviour
    {
        private static readonly Color s_Best = new Color(1f, 0.82f, 0.25f);

        [SerializeField, Tooltip("One per active skill slot; the arrays below follow the same order.")] private GameObject[] m_Rows = new GameObject[0];
        [SerializeField] private Image[] m_Icons = new Image[0];
        [SerializeField] private TMP_Text[] m_Names = new TMP_Text[0];
        [SerializeField] private TMP_Text[] m_Shares = new TMP_Text[0];
        [SerializeField] private TMP_Text[] m_PerSecond = new TMP_Text[0];

        /// <param name="skills">Sorted by share.</param>
        public void Fill(IReadOnlyList<SkillDamage> skills, LocalizationService localization)
        {
            float fastest = 0f;
            foreach (SkillDamage skill in skills)
                fastest = Mathf.Max(fastest, skill.PerSecond);

            for (int i = 0; i < m_Rows.Length; i++)
            {
                bool used = i < skills.Count;
                m_Rows[i].SetActive(used);
                if (!used)
                    continue;

                SkillDamage skill = skills[i];
                m_Icons[i].sprite = skill.Skill.Icon;
                m_Names[i].text = localization.Get("skill." + skill.Skill.Id);
                m_Shares[i].text = localization.Value(Mathf.RoundToInt(skill.Share * 100f) + "%");
                m_Shares[i].color = i == 0 && skill.Share > 0f ? s_Best : Color.white;
                m_PerSecond[i].text = Mathf.RoundToInt(skill.PerSecond).ToString();
                m_PerSecond[i].color = skill.PerSecond > 0f && skill.PerSecond >= fastest ? s_Best : Color.white;
            }
        }
    }
}
