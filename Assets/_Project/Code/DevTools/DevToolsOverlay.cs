using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.DevTools
{
    /// <summary>
    /// Development-only overlay: frame-rate readout and runtime orientation switch (TECHNICAL_DESIGN.md, Section 15).
    /// </summary>
    /// <remarks>
    /// Compiled only when GAME_DEVTOOLS is defined (the Android – Dev build profile). It creates itself at startup,
    /// so Runtime code never references it. Drawn with IMGUI, so it needs no Canvas; taps on the orientation buttons
    /// are read through the Input System's pointer, not IMGUI events.
    /// The frame-rate reading is averaged over a short window of unscaled time and rebuilt once per window.
    /// </remarks>
    public sealed class DevToolsOverlay : MonoBehaviour
    {
        private const float k_SampleWindowSeconds = 0.5f;
        private const float k_Margin = 8f;

        // Sizes the box for the widest reading, so its width stays constant as the text changes.
        private static readonly GUIContent s_WidestReading = new GUIContent("FPS 000.0  000.0 ms  target 000");

        private static readonly GUIContent[] s_OrientationLabels =
        {
            new GUIContent("Portrait"),
            new GUIContent("Landscape"),
            new GUIContent("Auto"),
        };

        private static readonly ScreenOrientation[] s_Orientations =
        {
            ScreenOrientation.Portrait,
            ScreenOrientation.LandscapeLeft,
            ScreenOrientation.AutoRotation,
        };

        private readonly GUIContent m_Content = new GUIContent("FPS --");
        private readonly Rect[] m_ButtonRects = new Rect[3]; // IMGUI coordinates, from the last repaint
        private int m_FramesInWindow;
        private float m_UnscaledTimeInWindow;

        private GUIStyle m_Style;
        private GUIStyle m_SelectedStyle;
        private Texture2D m_Background;
        private int m_StyledForShortSide;
        private Vector2 m_BoxSize;
        private float m_ButtonWidth;

        /// <summary>The orientation last requested through the overlay; AutoRotation until a button is used.</summary>
        public ScreenOrientation RequestedOrientation { get; private set; } = ScreenOrientation.AutoRotation;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (FindAnyObjectByType<DevToolsOverlay>() != null)
                return;

            var overlay = new GameObject("DevTools Overlay");
            DontDestroyOnLoad(overlay);
            overlay.AddComponent<DevToolsOverlay>();
        }

        /// <summary>Applies an orientation request. Called by the overlay's buttons.</summary>
        public void RequestOrientation(ScreenOrientation orientation)
        {
            RequestedOrientation = orientation;
            Screen.orientation = orientation;
        }

        private void Awake()
        {
            // Skip IMGUI's layout pass; everything is positioned manually.
            useGUILayout = false;
        }

        private void Update()
        {
            HandleButtonPress();
            UpdateFrameRate();
        }

        private void HandleButtonPress()
        {
            Pointer pointer = Pointer.current;
            if (pointer == null || !pointer.press.wasPressedThisFrame)
                return;

            // Input System screen coordinates start at the bottom-left; IMGUI's at the top-left.
            Vector2 position = pointer.position.ReadValue();
            var guiPosition = new Vector2(position.x, Screen.height - position.y);
            for (int i = 0; i < m_ButtonRects.Length; i++)
            {
                if (m_ButtonRects[i].Contains(guiPosition))
                {
                    RequestOrientation(s_Orientations[i]);
                    return;
                }
            }
        }

        private void UpdateFrameRate()
        {
            m_FramesInWindow++;
            m_UnscaledTimeInWindow += Time.unscaledDeltaTime;
            if (m_UnscaledTimeInWindow < k_SampleWindowSeconds)
                return;

            float fps = m_FramesInWindow / m_UnscaledTimeInWindow;
            float frameMs = 1000f * m_UnscaledTimeInWindow / m_FramesInWindow;
            int target = Application.targetFrameRate;
            m_Content.text = target > 0
                ? string.Format(CultureInfo.InvariantCulture, "FPS {0:0.0}  {1:0.0} ms  target {2}", fps, frameMs, target)
                : string.Format(CultureInfo.InvariantCulture, "FPS {0:0.0}  {1:0.0} ms", fps, frameMs);

            m_FramesInWindow = 0;
            m_UnscaledTimeInWindow = 0f;
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint)
                return;

            EnsureStyle();

            // IMGUI's origin is the top-left corner; Screen.safeArea's origin is the bottom-left.
            Rect safeArea = Screen.safeArea;
            float x = safeArea.xMin + k_Margin;
            float y = Screen.height - safeArea.yMax + k_Margin;
            GUI.Label(new Rect(x, y, m_BoxSize.x, m_BoxSize.y), m_Content, m_Style);

            y += m_BoxSize.y + k_Margin;
            for (int i = 0; i < s_OrientationLabels.Length; i++)
            {
                var rect = new Rect(x + i * (m_ButtonWidth + k_Margin), y, m_ButtonWidth, m_BoxSize.y);
                m_ButtonRects[i] = rect;
                GUI.Label(rect, s_OrientationLabels[i], s_Orientations[i] == RequestedOrientation ? m_SelectedStyle : m_Style);
            }
        }

        private void EnsureStyle()
        {
            int shortSide = Mathf.Min(Screen.width, Screen.height);
            if (m_Style != null && m_StyledForShortSide == shortSide)
                return;

            if (m_Background == null)
            {
                // Opaque, so the overlay fully redraws its own area each frame.
                m_Background = new Texture2D(1, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
                m_Background.SetPixel(0, 0, Color.black);
                m_Background.Apply();
            }

            int fontSize = Mathf.Max(12, shortSide / 40);
            int padding = Mathf.Max(4, fontSize / 3);
            m_Style = new GUIStyle(GUI.skin.label)
            {
                fontSize = fontSize,
                wordWrap = false,
                clipping = TextClipping.Overflow,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(padding, padding, padding / 2, padding / 2),
                normal = { textColor = Color.white, background = m_Background },
            };
            m_SelectedStyle = new GUIStyle(m_Style) { normal = { textColor = new Color(1f, 0.8f, 0.3f), background = m_Background } };

            m_BoxSize = m_Style.CalcSize(s_WidestReading);
            m_ButtonWidth = 0f;
            foreach (GUIContent label in s_OrientationLabels)
                m_ButtonWidth = Mathf.Max(m_ButtonWidth, m_Style.CalcSize(label).x);

            m_StyledForShortSide = shortSide;
        }

        private void OnDestroy()
        {
            if (m_Background != null)
                Destroy(m_Background);
        }
    }
}
