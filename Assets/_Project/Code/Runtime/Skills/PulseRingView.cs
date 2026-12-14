using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// Tremor's pulse: a thin ring that runs outward to the pulse's reach and fades (TECHNICAL_DESIGN.md, Section 7.6).
    /// At full strength the pulse covers the screen more than once a second, and a filled disc of that size looked like
    /// a flash (the user's test of 5d).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class PulseRingView : MonoBehaviour, ISkillView
    {
        private const int k_Segments = 64;
        private const float k_InnerShare = 0.94f;
        private const float k_StartShare = 0.25f;

        [SerializeField] private Color m_Color = new Color(0.8f, 0.55f, 0.3f, 0.45f);

        private readonly Color[] m_Colors = new Color[k_Segments * 2];
        private SkillInstance m_Skill;
        private MeshRenderer m_Renderer;
        private Mesh m_Mesh;
        private float m_Reach;
        private float m_ShowTime;
        private float m_Duration;

        /// <summary>Fills <paramref name="mesh"/> with a ring whose rim is one unit from its centre.</summary>
        public static void BuildRing(Mesh mesh)
        {
            var vertices = new Vector3[k_Segments * 2];
            var triangles = new int[k_Segments * 6];
            for (int i = 0; i < k_Segments; i++)
            {
                float angle = i * 2f * Mathf.PI / k_Segments;
                var rim = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                vertices[i * 2] = rim;
                vertices[i * 2 + 1] = rim * k_InnerShare;

                int outer = i * 2, inner = outer + 1, nextOuter = (outer + 2) % vertices.Length, nextInner = (inner + 2) % vertices.Length;
                int t = i * 6;
                triangles[t] = outer;
                triangles[t + 1] = inner;
                triangles[t + 2] = nextOuter;
                triangles[t + 3] = nextOuter;
                triangles[t + 4] = inner;
                triangles[t + 5] = nextInner;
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
            m_Mesh = new Mesh { name = "Pulse Ring" };
            m_Mesh.MarkDynamic();
            BuildRing(m_Mesh);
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

        private void OnActivated(Vector2 direction, float reach, float angleDegrees, float activeSeconds)
        {
            m_Reach = reach;
            m_ShowTime = Time.time;
            m_Duration = activeSeconds;
            Draw(0f);
            m_Renderer.enabled = true;
            enabled = true;
        }

        private void LateUpdate()
        {
            float progress = (Time.time - m_ShowTime) / m_Duration;
            if (progress < 1f)
            {
                Draw(progress);
                return;
            }

            m_Renderer.enabled = false;
            enabled = false;
        }

        // Rewrites the cached vertex colours in place, so fading allocates nothing.
        private void Draw(float progress)
        {
            float size = m_Reach * Mathf.Lerp(k_StartShare, 1f, progress);
            transform.localScale = new Vector3(size, size, 1f);
            System.Array.Fill(m_Colors, new Color(m_Color.r, m_Color.g, m_Color.b, m_Color.a * (1f - 0.7f * progress)));
            m_Mesh.colors = m_Colors;
        }
    }
}
