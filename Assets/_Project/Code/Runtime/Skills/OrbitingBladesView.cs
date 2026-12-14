using Game.Core;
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
        [SerializeField, Range(0f, 1f), Tooltip("Opacity of the outer ring, which crosses much of the screen.")] private float m_OuterAlpha = 0.5f;
        [SerializeField, Tooltip("Above enemies and projectiles, below the health bar.")] private int m_SortingOrder = 1;
        [SerializeField, Tooltip("World size of every blade sprite; it grows only with the permanent upgrade.")] private float m_Diameter = 0.6f;
        [SerializeField, Tooltip("How fast each blade spins on itself.")] private float m_SpinDegreesPerSecond = 720f;

        private readonly Transform[] m_Blades = new Transform[k_Renderers];
        private readonly SpriteRenderer[] m_Renderers = new SpriteRenderer[k_Renderers];
        private SkillInstance m_Skill;
        private OrbitingBladesBehaviour m_Behaviour;
        private float m_Spin;

        /// <summary>World size of a drawn blade, with the bought blade size.</summary>
        public float Diameter => m_Diameter * (1f + m_Skill.Upgrades[UpgradeEffect.BladeSizePercent]);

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
                renderer.color = i < k_MaxBlades ? m_Color : new Color(m_Color.r, m_Color.g, m_Color.b, m_Color.a * m_OuterAlpha);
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
            m_Spin = Mathf.Repeat(m_Spin + m_SpinDegreesPerSecond * Time.deltaTime, 360f);
            Draw(0, blades.Active ? blades.Count : 0, blades.AngleRadians, blades.Radius);
            Draw(k_MaxBlades, blades.Active ? blades.OuterCount : 0, blades.OuterAngleRadians, blades.OuterRadius);
        }

        // Round shuriken sprites; at level 5 the hit radius reaches a little past them (accepted).
        private void Draw(int first, int count, float angle0, float radius)
        {
            // Scale the sprite's own width to the wanted diameter, whatever its import size.
            float width = m_Sprite != null ? m_Sprite.bounds.size.x : 1f;
            var scale = new Vector3(Diameter / width, Diameter / width, 1f);
            Quaternion spin = Quaternion.Euler(0f, 0f, m_Spin);
            for (int i = 0; i < k_MaxBlades; i++)
            {
                bool shown = i < count;
                m_Renderers[first + i].enabled = shown;
                if (!shown)
                    continue;

                float angle = angle0 + i * 2f * Mathf.PI / count;
                Transform blade = m_Blades[first + i];
                blade.localPosition = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius;
                blade.localRotation = spin;
                blade.localScale = scale;
            }
        }
    }
}
