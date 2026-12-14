using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// The swing visual of the melee arc basic attack: a brief translucent fan matching exactly the area that was hit
    /// (TECHNICAL_DESIGN.md, Sections 7.6 and 9.1).
    /// </summary>
    /// <remarks>
    /// The fan mesh is generated in code and rebuilt, without allocating, only when the reach or angle changes. It is drawn below enemies
    /// so it never hides a threat. The component is enabled only while the fan is showing, so its <c>LateUpdate</c>
    /// costs nothing the rest of the time.
    /// </remarks>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class MeleeArcView : MonoBehaviour, ISkillView
    {
        private const int k_Segments = 24;

        [SerializeField]
        [Tooltip("Fan colour; keep it faint (linear colour space).")]
        private Color m_Color = new Color(1f, 1f, 1f, 0.25f);

        [SerializeField]
        [Tooltip("Fade the fan out over its duration (Tremor's pulse); off keeps the basic attack's steady fan.")]
        private bool m_FadeOut;

        // Shared by every fan: filled and handed to the mesh at once, on the main thread.
        private static Vector3[] s_Vertices = new Vector3[0];
        private static int[] s_Triangles = new int[0];

        private readonly Color[] m_Colors = new Color[k_Segments + 2];

        private SkillInstance m_Skill;
        private MeshRenderer m_Renderer;
        private Mesh m_Mesh;
        private float m_Reach;
        private float m_Angle;
        private float m_ShowTime;
        private float m_Duration;

        /// <summary>
        /// Fills <paramref name="mesh"/> with a fan facing local +X: a centre vertex and <c>segments + 1</c> rim
        /// vertices from −angle/2 to +angle/2 at distance <paramref name="reach"/>.
        /// </summary>
        public static void BuildFan(Mesh mesh, float reach, float angleDegrees, int segments)
        {
            if (s_Vertices.Length != segments + 2)
            {
                s_Vertices = new Vector3[segments + 2];
                s_Triangles = new int[segments * 3];
            }

            Vector3[] vertices = s_Vertices;
            int[] triangles = s_Triangles;
            float start = -angleDegrees * 0.5f * Mathf.Deg2Rad;
            float step = angleDegrees * Mathf.Deg2Rad / segments;
            for (int i = 0; i <= segments; i++)
            {
                float angle = start + step * i;
                vertices[i + 1] = new Vector3(Mathf.Cos(angle) * reach, Mathf.Sin(angle) * reach, 0f);
            }

            for (int i = 0; i < segments; i++)
            {
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = i + 2;
                triangles[i * 3 + 2] = i + 1;
            }

            mesh.Clear();
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
        }

        public void Initialize(SkillInstance skill)
        {
            m_Skill = skill;
            m_Skill.Activated += OnActivated;
        }

        private void Awake()
        {
            m_Renderer = GetComponent<MeshRenderer>();
            m_Renderer.enabled = false;
            m_Mesh = new Mesh { name = "Melee Arc" };
            m_Mesh.MarkDynamic();
            GetComponent<MeshFilter>().sharedMesh = m_Mesh;
            enabled = false;
        }

        private void OnDestroy()
        {
            if (m_Skill != null)
                m_Skill.Activated -= OnActivated;
            if (m_Mesh != null)
                Destroy(m_Mesh);
        }

        // Shown for the arc's active window, so the visible fan is exactly where and when enemies are hit.
        private void OnActivated(Vector2 direction, float reach, float angleDegrees, float activeSeconds)
        {
            if (reach != m_Reach || angleDegrees != m_Angle)
            {
                m_Reach = reach;
                m_Angle = angleDegrees;
                BuildFan(m_Mesh, reach, angleDegrees, k_Segments);
                SetAlpha(m_Color.a);
            }
            else if (m_FadeOut)
            {
                SetAlpha(m_Color.a);
            }

            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            m_ShowTime = Time.time;
            m_Duration = activeSeconds;
            m_Renderer.enabled = true;
            enabled = true;
        }

        // Rewrites the cached vertex colours in place, so fading allocates nothing.
        private void SetAlpha(float alpha)
        {
            var color = new Color(m_Color.r, m_Color.g, m_Color.b, alpha);
            for (int i = 0; i < m_Colors.Length; i++)
                m_Colors[i] = color;
            m_Mesh.colors = m_Colors;
        }

        private void LateUpdate()
        {
            float shown = Time.time - m_ShowTime;
            if (shown < m_Duration)
            {
                if (m_FadeOut)
                    SetAlpha(m_Color.a * (1f - shown / m_Duration));

                return;
            }

            m_Renderer.enabled = false;
            enabled = false;
        }
    }
}
