using UnityEngine;

namespace Game.Runtime
{
    public enum EnemyHazardKind
    {
        Strike,
        Meteor,
    }

    /// <summary>
    /// One pooled ground hazard and its placeholder visual. <see cref="EnemyHazardSystem"/> starts, ticks and despawns it
    /// (TECHNICAL_DESIGN.md, Section 9.4); it has no <c>Update()</c>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemyHazard : MonoBehaviour
    {
        private const int k_OutlinePoints = 64;
        private const float k_OutlineWidth = 0.08f;
        private const float k_FallHeight = 10f;

        private static readonly Color s_Outline = new Color(1f, 0.2f, 0.15f, 0.9f);
        private static readonly Color s_Fill = new Color(1f, 0.2f, 0.15f, 0.35f);
        private static readonly Color s_Flash = new Color(1f, 0.55f, 0.4f, 0.8f);

        // Shared by every hazard: filled and handed to the line renderer at once, on the main thread.
        private static readonly Vector3[] s_Points = new Vector3[k_OutlinePoints];

        [SerializeField]
        [Tooltip("A disc one world unit wide; grows to the radius as it counts down.")]
        private SpriteRenderer m_Fill;

        [SerializeField]
        [Tooltip("A looped line along the edge.")]
        private LineRenderer m_Outline;

        [SerializeField]
        [Tooltip("The falling rock of a meteor, one world unit wide; hidden for a strike.")]
        private SpriteRenderer m_Rock;

        public EnemyHazardKind Kind { get; private set; }
        public Vector2 Centre { get; private set; }

        public float Radius { get; private set; }

        public float Damage { get; private set; }

        internal float Delay;
        internal Enemy Owner;
        internal int OwnerSerial;
        internal float Elapsed;
        internal bool HasLanded;

        internal void Launch(EnemyHazardKind kind, Vector2 centre, float radius, float delay, float damage, Enemy owner)
        {
            Kind = kind;
            Centre = centre;
            Radius = radius;
            Delay = delay;
            Damage = damage;
            Owner = owner;
            OwnerSerial = owner != null ? owner.SpawnSerial : 0;
            Elapsed = 0f;
            HasLanded = false;
            transform.position = new Vector3(centre.x, centre.y, 0f);

            if (m_Rock != null)
            {
                m_Rock.enabled = kind == EnemyHazardKind.Meteor;
                m_Rock.transform.localScale = new Vector3(radius, radius, 1f);
            }

            ShowCountdown(0f);
            DrawOutline();
        }

        /// <summary>The disc reaches the edge, and a meteor's rock the ground, at the moment it lands.</summary>
        internal void ShowCountdown(float progress)
        {
            DrawFill(Radius * progress, s_Fill);
            if (m_Rock != null)
                m_Rock.transform.localPosition = new Vector3(0f, k_FallHeight * (1f - progress), 0f);
        }

        internal void ShowFlash()
        {
            DrawFill(Radius, s_Flash);
            if (m_Rock != null)
                m_Rock.enabled = false;
        }

        private void DrawFill(float radius, Color color)
        {
            if (m_Fill == null)
                return;

            m_Fill.transform.localScale = new Vector3(radius * 2f, radius * 2f, 1f);
            m_Fill.color = color;
        }

        private void DrawOutline()
        {
            if (m_Outline == null)
                return;

            for (int i = 0; i < k_OutlinePoints; i++)
            {
                float angle = i * 2f * Mathf.PI / k_OutlinePoints;
                s_Points[i] = new Vector3(Centre.x + Mathf.Cos(angle) * Radius, Centre.y + Mathf.Sin(angle) * Radius, 0f);
            }

            m_Outline.positionCount = k_OutlinePoints;
            m_Outline.SetPositions(s_Points);
            m_Outline.widthMultiplier = k_OutlineWidth;
            m_Outline.startColor = s_Outline;
            m_Outline.endColor = s_Outline;
        }
    }
}
