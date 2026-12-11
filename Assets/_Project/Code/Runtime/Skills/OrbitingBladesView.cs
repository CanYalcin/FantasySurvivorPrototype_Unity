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
        private const int k_Renderers = k_MaxBlades * 2; // inner and outer ring

        [SerializeField] private Sprite m_Sprite;
        [SerializeField] private Color m_Color = new Color(0.85f, 0.88f, 0.95f);
        [SerializeField, Tooltip("Above enemies and projectiles, below the health bar.")] private int m_SortingOrder = 1;
        [SerializeField, Tooltip("Sprite length and width as multiples of the blade's hit radius.")] private Vector2 m_SizeInRadii = new Vector2(3f, 1.2f);

        private readonly Transform[] m_Blades = new Transform[k_Renderers];
        private readonly SpriteRenderer[] m_Renderers = new SpriteRenderer[k_Renderers];
        private SkillInstance m_Skill;
        private OrbitingBladesBehaviour m_Behaviour;

        public void Initialize(SkillInstance skill)
        {
            m_Skill = skill;
            m_Behaviour = skill.Definition.Behaviour as OrbitingBladesBehaviour;
            for (int i = 0; i < k_Renderers; i++)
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
            Draw(0, blades.Active ? blades.Count : 0, blades.AngleRadians, blades.Radius, blades.BladeRadius);
            Draw(k_MaxBlades, blades.Active ? blades.OuterCount : 0, blades.OuterAngleRadians, blades.OuterRadius, blades.OuterBladeRadius);
        }

        private void Draw(int first, int count, float angle0, float radius, float bladeRadius)
        {
            var scale = new Vector3(bladeRadius * m_SizeInRadii.x, bladeRadius * m_SizeInRadii.y, 1f);
            for (int i = 0; i < k_MaxBlades; i++)
            {
                bool shown = i < count;
                m_Renderers[first + i].enabled = shown;
                if (!shown)
                    continue;

                float angle = angle0 + i * 2f * Mathf.PI / count;
                Transform blade = m_Blades[first + i];
                blade.localPosition = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius;
                // Long side along the orbit, like a blade sweeping round.
                blade.localRotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg + 90f);
                blade.localScale = scale;
            }
        }
    }
}
