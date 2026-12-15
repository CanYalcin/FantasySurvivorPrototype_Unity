using System.Collections.Generic;
using System.Text;
using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime
{
    /// <summary>
    /// One level-up choice card: icon, name, "New" or "Lv a → b", up to five stat lines and five level pips
    /// (TECHNICAL_DESIGN.md, Section 7.7). Items without an icon show a coloured square.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LevelUpCard : MonoBehaviour
    {
        private static readonly Color s_SkillColor = new Color(0.95f, 0.75f, 0.3f);
        private static readonly Color s_PassiveColor = new Color(0.55f, 0.75f, 1f);
        private static readonly Color s_HealColor = new Color(0.45f, 0.9f, 0.5f);
        private static readonly Color s_GoldColor = new Color(1f, 0.85f, 0.2f);
        private static readonly Color s_EvolutionColor = new Color(1f, 0.8f, 0.25f);
        private static readonly Color s_PipOn = Color.white;
        private static readonly Color s_PipOff = new Color(1f, 1f, 1f, 0.2f);

        [SerializeField] private Button m_Button;
        [SerializeField] private Image m_Icon;
        [SerializeField] private TMP_Text m_NameText;
        [SerializeField] private TMP_Text m_Level;
        [SerializeField] private TMP_Text m_Lines;
        [SerializeField] private Image[] m_Pips = new Image[0];
        [SerializeField, Tooltip("The card's background; it turns dark gold for an evolution.")] private Image m_Background;
        [SerializeField, Tooltip("A bright-gold border shown only on evolution cards.")] private Outline m_Border;

        private static readonly Color s_EvolutionBackground = new Color(0.36f, 0.26f, 0.06f, 0.97f);
        private Color m_DefaultBackground;
        private bool m_HasDefaultBackground;

        private readonly List<StatLine> m_From = new List<StatLine>(5);
        private readonly List<StatLine> m_To = new List<StatLine>(5);
        private readonly List<StatLine> m_Shown = new List<StatLine>(5);
        private readonly StringBuilder m_Builder = new StringBuilder(128);

        public Button Button => m_Button;

        /// <summary>The text the card shows, for tests and screenshots.</summary>
        public string LinesText => m_Lines != null ? m_Lines.text : string.Empty;

        public void Show(LevelUpChoice choice, LocalizationService localization, EconomyConfig economy)
        {
            int pips = 0;
            Color pipOn = s_PipOn;
            ShowEvolutionFrame(choice.Kind == LevelUpChoiceKind.Evolve);
            m_Shown.Clear();
            switch (choice.Kind)
            {
                case LevelUpChoiceKind.NewSkill:
                    SetHeader(s_SkillColor, choice.Skill.Icon, localization.Get(SkillNameKey(choice.Skill)), localization.Get("levelup.new"));
                    m_From.Clear();
                    choice.Skill.Behaviour.DescribeLevel(1, m_To);
                    StatLines.Diff(m_From, m_To, m_Shown);
                    pips = 1;
                    break;
                case LevelUpChoiceKind.Evolve:
                    SkillDefinition evolved = choice.Skill.EvolvedForm;
                    SetHeader(s_EvolutionColor, evolved.Icon, localization.Get(SkillNameKey(evolved)), localization.Get("levelup.evolution"));
                    m_From.Clear();
                    evolved.Behaviour.DescribeLevel(Loadout.EvolvedLevel, m_To);
                    StatLines.Diff(m_From, m_To, m_Shown);
                    pips = Loadout.MaxLevel;
                    pipOn = s_EvolutionColor;
                    break;
                case LevelUpChoiceKind.UpgradeSkill:
                    SetHeader(s_SkillColor, choice.Skill.Icon, localization.Get(SkillNameKey(choice.Skill)), localization.Format("levelup.level_change", choice.FromLevel, choice.ToLevel));
                    choice.Skill.Behaviour.DescribeLevel(choice.FromLevel, m_From);
                    choice.Skill.Behaviour.DescribeLevel(choice.ToLevel, m_To);
                    StatLines.Diff(m_From, m_To, m_Shown);
                    pips = choice.ToLevel;
                    break;
                case LevelUpChoiceKind.NewPassive:
                case LevelUpChoiceKind.UpgradePassive:
                    bool isNew = choice.Kind == LevelUpChoiceKind.NewPassive;
                    SetHeader(s_PassiveColor, choice.Passive.Icon, localization.Get(choice.Passive.NameKey),
                        isNew ? localization.Get("levelup.new") : localization.Format("levelup.level_change", choice.FromLevel, choice.ToLevel));
                    StatLines.ForPassive(choice.Passive, choice.FromLevel, m_From);
                    StatLines.ForPassive(choice.Passive, choice.ToLevel, m_To);
                    StatLines.Diff(m_From, m_To, m_Shown);
                    pips = choice.ToLevel;
                    break;
                case LevelUpChoiceKind.Heal:
                    SetHeader(s_HealColor, null, localization.Get("levelup.heal"), string.Empty);
                    m_Shown.Add(new StatLine("stat.heal", "+" + Mathf.RoundToInt(economy.HealFraction * 100f) + "%"));
                    break;
                case LevelUpChoiceKind.Gold:
                    SetHeader(s_GoldColor, null, localization.Get("levelup.gold"), string.Empty);
                    m_Shown.Add(new StatLine("stat.gold", "+" + economy.FallbackGold));
                    break;
            }

            m_Builder.Clear();
            for (int i = 0; i < m_Shown.Count; i++)
            {
                if (i > 0)
                    m_Builder.Append('\n');
                m_Builder.Append(localization.Get(m_Shown[i].LabelKey)).Append("  ").Append(localization.Value(m_Shown[i].Value));
            }

            if (m_Lines != null)
                m_Lines.text = m_Builder.ToString();

            for (int i = 0; i < m_Pips.Length; i++)
            {
                m_Pips[i].enabled = pips > 0;
                m_Pips[i].color = i < pips ? pipOn : s_PipOff;
            }
        }

        // An icon shows in white; without one, the coloured square stays as the placeholder.
        // The whole card turns gold for an evolution, so it reads as special at a glance.
        private void ShowEvolutionFrame(bool evolution)
        {
            if (m_Background != null)
            {
                if (!m_HasDefaultBackground)
                {
                    m_DefaultBackground = m_Background.color;
                    m_HasDefaultBackground = true;
                }

                m_Background.color = evolution ? s_EvolutionBackground : m_DefaultBackground;
            }

            if (m_Border != null)
                m_Border.enabled = evolution;
        }

        private void SetHeader(Color color, Sprite icon, string name, string level)
        {
            if (m_Icon != null)
            {
                m_Icon.sprite = icon;
                m_Icon.color = icon != null ? Color.white : color;
            }
            if (m_NameText != null)
                m_NameText.text = name;
            if (m_Level != null)
                m_Level.text = level;
        }

        private static string SkillNameKey(SkillDefinition skill) => "skill." + skill.Id;
    }
}
