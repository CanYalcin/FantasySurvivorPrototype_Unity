using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime
{
    /// <summary>
    /// A static red tint at the screen edges while health is below 30% (GAME_DESIGN_OVERVIEW.md, Gameplay HUD and player
    /// feedback; TECHNICAL_DESIGN.md, Section 7.9).
    /// </summary>
    /// <remarks>
    /// It does not pulse: it changes only when health crosses the threshold. The soft edge gradient is generated once
    /// at startup, so no art asset is needed.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class LowHealthOverlay : MonoBehaviour
    {
        private const float k_Threshold = 0.3f;
        private const int k_TextureSize = 64;
        private const float k_EdgeAlpha = 0.15f; // low because UI blends in linear colour space, which makes the tint look stronger
        private const float k_FadeStart = 0.75f; // fraction of the half-size where the tint begins

        [SerializeField]
        [Tooltip("Full-screen, non-interactive image; its colour sets the tint.")]
        private Image m_Overlay;

        private PlayerHealth m_Health;
        private Texture2D m_Texture;
        private Sprite m_Sprite;

        public void Initialize(PlayerHealth health)
        {
            m_Health = health;
            m_Health.HealthChanged += OnHealthChanged;
            OnHealthChanged(health.Current, health.Maximum);
        }

        private void Awake()
        {
            if (m_Overlay == null)
                return;

            m_Texture = CreateEdgeGradient();
            m_Sprite = Sprite.Create(m_Texture, new Rect(0f, 0f, k_TextureSize, k_TextureSize), new Vector2(0.5f, 0.5f));
            m_Overlay.sprite = m_Sprite;
            m_Overlay.raycastTarget = false;
            m_Overlay.enabled = false;
        }

        private void OnDestroy()
        {
            if (m_Health != null)
                m_Health.HealthChanged -= OnHealthChanged;

            if (m_Sprite != null)
                Destroy(m_Sprite);
            if (m_Texture != null)
                Destroy(m_Texture);
        }

        private void OnHealthChanged(float current, float maximum)
        {
            // The cast rounds to float; without it the runtime may compare at higher precision, and exactly 30% would
            // count as below the threshold.
            bool show = (float)(current / maximum) < k_Threshold;
            if (m_Overlay != null && m_Overlay.enabled != show)
                m_Overlay.enabled = show;
        }

        // White with alpha rising from the centre region to the edges; the Image colour tints it.
        private static Texture2D CreateEdgeGradient()
        {
            var texture = new Texture2D(k_TextureSize, k_TextureSize, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave,
            };

            var pixels = new Color32[k_TextureSize * k_TextureSize];
            float half = (k_TextureSize - 1) * 0.5f;
            for (int y = 0; y < k_TextureSize; y++)
            {
                for (int x = 0; x < k_TextureSize; x++)
                {
                    float edge = Mathf.Max(Mathf.Abs(x - half), Mathf.Abs(y - half)) / half;
                    float alpha = k_EdgeAlpha * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(k_FadeStart, 1f, edge));
                    pixels[y * k_TextureSize + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }
    }
}
