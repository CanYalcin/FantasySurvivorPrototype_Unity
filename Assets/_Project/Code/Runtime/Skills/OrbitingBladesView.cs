using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// Draws Orbiting Blades: one placeholder sprite per blade at the positions the behaviour reports, shown only
    /// while the blades are active (TECHNICAL_DESIGN.md, Section 7.6). Lives under the player.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OrbitingBladesView : MonoBehaviour, ISkillView
    {
        private const int k_MaxBlades = 8;

        [SerializeField] private Sprite m_Sprite;
        [SerializeField] private Color m_Color = new Color(0.85f, 0.88f, 0.95f);
        [SerializeField, Tooltip("Above enemies and projectiles, below the health bar.")] private int m_SortingOrder = 1;
        [SerializeField, Tooltip("Sprite length and width as multiples of the blade's hit radius.")] private Vector2 m_SizeInRadii = new Vector2(3f, 1.2f);

        private readonly Transform[] m_Blades = new Transform[k_MaxBlades];
        private readonly SpriteRenderer[] m_Renderers = new SpriteRenderer[k_MaxBlades];
        private SkillInstance m_Skill;
        private OrbitingBladesBehaviour m_Behaviour;

        public void Initialize(SkillInstance skill)
        {
            m_Skill = skill;
            m_Behaviour = skill.Definition.Behaviour as OrbitingBladesBehaviour;
            for (int i = 0; i < k_MaxBlades; i++)
            {
                var blade = new GameObject("Blade " + i);
                blade.transform.SetParent(transform, false);
                SpriteRenderer renderer = blade.AddComponent<SpriteRenderer>();
                renderer.sprite = m_Sprite;
                renderer.color = m_Color;
                renderer.sortingOrder = m_SortingOrder;
                renderer.enabled = false;
                m_Blades[i] = blade.transform;
                m_Renderers[i] = renderer;
            }
        }

        private void LateUpdate()
        {
            if (m_Behaviour == null)
                return;

            OrbitingBladesBehaviour.BladeSnapshot blades = m_Behaviour.Snapshot(m_Skill);
            var scale = new Vector3(blades.BladeRadius * m_SizeInRadii.x, blades.BladeRadius * m_SizeInRadii.y, 1f);
            for (int i = 0; i < k_MaxBlades; i++)
            {
                bool shown = blades.Active && i < blades.Count;
                m_Renderers[i].enabled = shown;
                if (!shown)
                    continue;

                float angle = blades.AngleRadians + i * 2f * Mathf.PI / blades.Count;
                m_Blades[i].localPosition = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * blades.Radius;
                // Long side along the orbit, like a blade sweeping round.
                m_Blades[i].localRotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg + 90f);
                m_Blades[i].localScale = scale;
            }
        }
    }
}
