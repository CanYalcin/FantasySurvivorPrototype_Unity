using UnityEngine;

namespace Game.Runtime
{
    /// <summary>One pooled disc on the ground: an ice pit or an explosion's flash. <see cref="SkillEffectSystem"/> owns it.</summary>
    [DisallowMultipleComponent]
    public sealed class SkillEffect : MonoBehaviour
    {
        [SerializeField]
        [Tooltip("A disc one world unit wide.")]
        private SpriteRenderer m_Renderer;

        internal Vector2 Centre;
        internal float Radius;
        internal float EndTime;

        /// <summary>Above 0 for a pit.</summary>
        internal float SlowFactor;

        internal void Show(Vector2 centre, float radius)
        {
            Centre = centre;
            Radius = radius;
            transform.position = new Vector3(centre.x, centre.y, 0f);
            transform.localScale = new Vector3(radius * 2f, radius * 2f, 1f);
        }

        internal void SetColor(Color color)
        {
            if (m_Renderer != null)
                m_Renderer.color = color;
        }
    }
}
