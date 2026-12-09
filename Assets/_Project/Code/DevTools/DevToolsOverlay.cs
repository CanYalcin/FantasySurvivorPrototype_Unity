using System.Globalization;
using Game.Core;
using Game.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Game.DevTools
{
    /// <summary>
    /// Development-only overlay: frame-rate readout, runtime orientation switch, enemy test spawning, player health
    /// controls, a read-only basic attack reading, and XP and pickup controls (TECHNICAL_DESIGN.md, Section 15).
    /// </summary>
    /// <remarks>
    /// Compiled only when GAME_DEVTOOLS is defined (the Android – Dev build profile). It creates itself at startup,
    /// so Runtime code never references it. Drawn with IMGUI, so it needs no Canvas; taps on its buttons are read
    /// through the Input System's touchscreen and mouse, not IMGUI events.
    /// It starts collapsed to a small FPS box in the top-right corner of the safe area, so it never covers the HUD;
    /// tapping the box opens the panel there, and its close button collapses it again.
    /// The frame-rate reading is averaged over a short window of unscaled time and rebuilt once per window.
    /// The enemy and player rows appear only while a Stage scene with a running <see cref="RunSession"/> is loaded.
    /// As a development tool root, it reads the content catalog from <see cref="App.Services"/>.
    /// </remarks>
    public sealed class DevToolsOverlay : MonoBehaviour
    {
        private const float k_SampleWindowSeconds = 0.5f;
        private const float k_Margin = 8f; // between elements
        private const float k_EdgeMarginDp = 16f; // from the safe-area edge, like the HUD (SafeAreaFitter)
        private const float k_MinTouchDp = 48f; // minimum size of the open and close targets
        private const string k_TestEnemyId = "chaser";
        private const float k_SpawnMarginWorldUnits = 1f;
        private const float k_RowHeightScale = 2f; // taller rows, because these buttons are tapped repeatedly
        private const float k_HurtAmount = 10f;
        private const float k_HealAmount = 25f;
        private const int k_XpAmount = 10;
        private const int k_SpawnPickupCount = 50;

        // Sizes the boxes for the widest reading, so their widths stay constant as the text changes.
        private static readonly GUIContent s_WidestReading = new GUIContent("FPS 000.0  000.0 ms  target 000");
        private static readonly GUIContent s_WidestShortReading = new GUIContent("000");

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

        private static readonly GUIContent s_CloseLabel = new GUIContent("X");
        private static readonly GUIContent s_SpawnLabel = new GUIContent("Spawn Chaser");
        private static readonly GUIContent s_ClearLabel = new GUIContent("Clear Enemies");
        private static readonly GUIContent s_WidestCount = new GUIContent("Enemies 0000");
        private static readonly GUIContent s_WidestHealth = new GUIContent("HP 0000/0000");
        private static readonly GUIContent s_HurtLabel = new GUIContent("Hurt 10");
        private static readonly GUIContent s_HealLabel = new GUIContent("Heal 25");
        private static readonly GUIContent s_InvulnerableLabel = new GUIContent("Invuln");
        private static readonly GUIContent s_RestartLabel = new GUIContent("Restart");
        private static readonly GUIContent s_WidestAttack = new GUIContent("Attack 000  0.00 s  reach 0.0  000°");
        private static readonly GUIContent s_AddXpLabel = new GUIContent("+XP 10");
        private static readonly GUIContent s_SpawnPickupsLabel = new GUIContent("Spawn 50 pickups");
        private static readonly GUIContent s_WidestProgress = new GUIContent("Lv 000  XP 0000/0000  pending 000");
        private static readonly GUIContent s_WidestPickups = new GUIContent("Pickups 0000  dropped 000000 XP");
        private static readonly Vector3[] s_Corners = new Vector3[4];

        private readonly GUIContent m_Content = new GUIContent("FPS --");
        private readonly GUIContent m_ShortContent = new GUIContent("--");
        private readonly GUIContent m_EnemyCount = new GUIContent("Enemies 0");
        private readonly GUIContent m_HealthReading = new GUIContent("HP --");
        private readonly GUIContent m_AttackReading = new GUIContent("Attack --");
        private readonly GUIContent m_ProgressReading = new GUIContent("Lv --");
        private readonly GUIContent m_PickupReading = new GUIContent("Pickups --");
        private readonly Rect[] m_OrientationRects = new Rect[3]; // IMGUI coordinates, from the last repaint
        private Rect m_CollapsedRect;
        private Rect m_CloseRect;
        private Rect m_SpawnRect;
        private Rect m_ClearRect;
        private Rect m_HurtRect;
        private Rect m_HealRect;
        private Rect m_InvulnerableRect;
        private Rect m_RestartRect;
        private Rect m_AddXpRect;
        private Rect m_SpawnPickupsRect;
        private int m_FramesInWindow;
        private float m_UnscaledTimeInWindow;
        private int m_ShownEnemyCount = -1;
        private int m_ShownHealth = -1;
        private int m_ShownMaxHealth = -1;
        private MeleeArcBehaviour.Level m_ShownAttack;
        private bool m_HasShownAttack;
        private int m_ShownLevel = -1;
        private int m_ShownXp = -1;
        private int m_ShownXpToNext = -1;
        private int m_ShownPending = -1;
        private int m_ShownPickups = -1;
        private int m_ShownDropped = -1;
        private bool m_IsExpanded;

        private StageRoot m_StageRoot;
        private XpBar m_XpBar;
        private EnemyDefinition m_TestEnemy;

        private GUIStyle m_Style;
        private GUIStyle m_SelectedStyle;
        private GUIStyle m_CenteredStyle;
        private Texture2D m_Background;
        private int m_StyledForShortSide;
        private Vector2 m_BoxSize;
        private float m_ShortWidth;
        private float m_CloseSize;
        private float m_EdgeMargin;
        private float m_ButtonWidth;
        private float m_SpawnWidth;
        private float m_ClearWidth;
        private float m_CountWidth;
        private float m_HealthWidth;
        private float m_HurtWidth;
        private float m_HealWidth;
        private float m_InvulnerableWidth;
        private float m_RestartWidth;
        private float m_AttackWidth;
        private float m_AddXpWidth;
        private float m_SpawnPickupsWidth;
        private float m_ProgressWidth;
        private float m_PickupsWidth;
        private float m_PanelWidth;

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

        /// <summary>Spawns one test Chaser just outside the camera's visible area. Called by the overlay's button.</summary>
        public bool SpawnTestEnemy()
        {
            RunSession run = m_StageRoot != null ? m_StageRoot.Run : null;
            Camera view = Camera.main;
            EnemyDefinition definition = GetTestEnemy();
            if (run == null || view == null || definition == null)
                return false;

            return run.Enemies.Spawn(definition, RandomPointOutsideView(view, k_SpawnMarginWorldUnits)) != null;
        }

        /// <summary>Despawns every active enemy. Called by the overlay's button.</summary>
        public void ClearEnemies()
        {
            RunSession run = m_StageRoot != null ? m_StageRoot.Run : null;
            run?.Enemies.DespawnAll();
        }

        /// <summary>Starts a fresh run by reloading the Stage scene (one run per Stage-scene load).</summary>
        public void RestartRun()
        {
            if (HasRun())
                SceneManager.LoadScene(m_StageRoot.gameObject.scene.buildIndex);
        }

        private void Awake()
        {
            // Skip IMGUI's layout pass; everything is positioned manually.
            useGUILayout = false;
            SceneManager.sceneLoaded += OnSceneLoaded;
            m_StageRoot = FindAnyObjectByType<StageRoot>();
            m_XpBar = FindAnyObjectByType<XpBar>();
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (m_Background != null)
                Destroy(m_Background);
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            m_StageRoot = FindAnyObjectByType<StageRoot>();
            m_XpBar = FindAnyObjectByType<XpBar>();
        }

        private void Update()
        {
            HandleButtonPress();
            UpdateFrameRate();
            UpdateEnemyCount();
            UpdateHealthReading();
            UpdateAttackReading();
            UpdateProgressReadings();
        }

        private void HandleButtonPress()
        {
            // Every finger is checked, so the buttons also work while another finger holds the joystick.
            Touchscreen touchscreen = Touchscreen.current;
            if (touchscreen != null)
            {
                for (int i = 0; i < touchscreen.touches.Count; i++)
                {
                    if (touchscreen.touches[i].press.wasPressedThisFrame)
                        PressAt(touchscreen.touches[i].position.ReadValue());
                }
            }

            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
                PressAt(mouse.position.ReadValue());
        }

        private void PressAt(Vector2 position)
        {
            // Input System screen coordinates start at the bottom-left; IMGUI's at the top-left.
            var guiPosition = new Vector2(position.x, Screen.height - position.y);
            if (!m_IsExpanded)
            {
                if (m_CollapsedRect.Contains(guiPosition))
                    m_IsExpanded = true;
                return;
            }

            if (m_CloseRect.Contains(guiPosition))
            {
                m_IsExpanded = false;
                return;
            }

            for (int i = 0; i < m_OrientationRects.Length; i++)
            {
                if (m_OrientationRects[i].Contains(guiPosition))
                {
                    RequestOrientation(s_Orientations[i]);
                    return;
                }
            }

            if (!HasRun())
                return;

            PlayerHealth health = m_StageRoot.Run.PlayerHealth;
            if (m_SpawnRect.Contains(guiPosition))
                SpawnTestEnemy();
            else if (m_ClearRect.Contains(guiPosition))
                ClearEnemies();
            else if (m_HurtRect.Contains(guiPosition))
                health.TakeDamage(k_HurtAmount);
            else if (m_HealRect.Contains(guiPosition))
                health.Heal(k_HealAmount);
            else if (m_InvulnerableRect.Contains(guiPosition))
                health.IsInvulnerable = !health.IsInvulnerable;
            else if (m_RestartRect.Contains(guiPosition))
                RestartRun();
            else if (m_AddXpRect.Contains(guiPosition))
                m_StageRoot.Run.AddXp(k_XpAmount);
            else if (m_SpawnPickupsRect.Contains(guiPosition))
                SpawnTestPickups();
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
            m_ShortContent.text = Mathf.RoundToInt(fps).ToString(CultureInfo.InvariantCulture);

            m_FramesInWindow = 0;
            m_UnscaledTimeInWindow = 0f;
        }

        private void UpdateEnemyCount()
        {
            int count = HasRun() ? m_StageRoot.Run.Enemies.ActiveCount : 0;
            if (count == m_ShownEnemyCount)
                return;

            m_ShownEnemyCount = count;
            m_EnemyCount.text = "Enemies " + count.ToString(CultureInfo.InvariantCulture);
        }

        private void UpdateHealthReading()
        {
            if (!HasRun())
                return;

            // Rounded up, so the reading shows 0 only when the player is actually dead.
            PlayerHealth health = m_StageRoot.Run.PlayerHealth;
            int current = Mathf.CeilToInt(health.Current);
            int maximum = Mathf.RoundToInt(health.Maximum);
            if (current == m_ShownHealth && maximum == m_ShownMaxHealth)
                return;

            m_ShownHealth = current;
            m_ShownMaxHealth = maximum;
            m_HealthReading.text = "HP " + current.ToString(CultureInfo.InvariantCulture) + "/" + maximum.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>Spawns 50 pickups worth 1 XP just outside the camera's view, through the normal spawn path.</summary>
        public void SpawnTestPickups()
        {
            Camera view = Camera.main;
            if (!HasRun() || view == null)
                return;

            for (int i = 0; i < k_SpawnPickupCount; i++)
                m_StageRoot.Run.Pickups.Spawn(1, RandomPointOutsideView(view, k_SpawnMarginWorldUnits));
        }

        private void UpdateProgressReadings()
        {
            if (!HasRun())
                return;

            RunSession run = m_StageRoot.Run;
            Game.Core.RunState progress = run.Progress;
            if (progress.Level != m_ShownLevel || progress.Xp != m_ShownXp || progress.XpToNextLevel != m_ShownXpToNext ||
                progress.PendingLevelUps != m_ShownPending)
            {
                m_ShownLevel = progress.Level;
                m_ShownXp = progress.Xp;
                m_ShownXpToNext = progress.XpToNextLevel;
                m_ShownPending = progress.PendingLevelUps;
                m_ProgressReading.text = string.Format(CultureInfo.InvariantCulture, "Lv {0}  XP {1}/{2}  pending {3}",
                    m_ShownLevel, m_ShownXp, m_ShownXpToNext, m_ShownPending);
            }

            int count = run.Pickups.ActiveCount;
            int dropped = run.Pickups.TotalXpDropped;
            if (count != m_ShownPickups || dropped != m_ShownDropped)
            {
                m_ShownPickups = count;
                m_ShownDropped = dropped;
                m_PickupReading.text = string.Format(CultureInfo.InvariantCulture, "Pickups {0}  dropped {1} XP", count, dropped);
            }
        }

        // Values are tuned in the Inspector on the behaviour asset; the text is rebuilt only when they change.
        private void UpdateAttackReading()
        {
            if (!HasRun())
                return;

            var skills = m_StageRoot.Run.Skills.Instances;
            for (int i = 0; i < skills.Count; i++)
            {
                if (!(skills[i].Definition.Behaviour is MeleeArcBehaviour arc))
                    continue;

                MeleeArcBehaviour.Level level = arc.GetLevel(skills[i].Level);
                if (m_HasShownAttack && level.Equals(m_ShownAttack))
                    return;

                m_HasShownAttack = true;
                m_ShownAttack = level;
                m_AttackReading.text = string.Format(CultureInfo.InvariantCulture, "Attack {0:0.#}  {1:0.##} s  reach {2:0.#}  {3:0}°",
                    level.Damage, level.Cooldown, level.Reach, level.AngleDegrees);
                return;
            }
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint)
                return;

            EnsureStyle();

            // IMGUI's origin is the top-left corner; Screen.safeArea's origin is the bottom-left.
            Rect safeArea = Screen.safeArea;
            float right = safeArea.xMax - m_EdgeMargin;
            float y = Screen.height - safeArea.yMax + m_EdgeMargin;
            if (m_XpBar != null)
            {
                // Below the XP bar and its level number, so the HUD keeps its full width. An overlay canvas's world
                // corners are screen pixels with y up.
                m_XpBar.Rect.GetWorldCorners(s_Corners);
                float bottom = s_Corners[0].y;
                m_XpBar.LevelTextRect.GetWorldCorners(s_Corners);
                bottom = Mathf.Min(bottom, s_Corners[0].y);
                y = Mathf.Max(y, Screen.height - bottom + k_Margin);
            }

            if (!m_IsExpanded)
            {
                ClearPanelRects();
                m_CollapsedRect = new Rect(right - m_ShortWidth, y, m_ShortWidth, m_CloseSize);
                GUI.Label(m_CollapsedRect, m_ShortContent, m_CenteredStyle);
                return;
            }

            m_CollapsedRect = default;
            float x = right - m_PanelWidth;

            GUI.Label(new Rect(x, y, m_BoxSize.x, m_BoxSize.y), m_Content, m_Style);
            m_CloseRect = new Rect(right - m_CloseSize, y, m_CloseSize, m_CloseSize);
            GUI.Label(m_CloseRect, s_CloseLabel, m_CenteredStyle);

            y += m_CloseSize + k_Margin;
            for (int i = 0; i < s_OrientationLabels.Length; i++)
            {
                var rect = new Rect(x + i * (m_ButtonWidth + k_Margin), y, m_ButtonWidth, m_BoxSize.y);
                m_OrientationRects[i] = rect;
                GUI.Label(rect, s_OrientationLabels[i], s_Orientations[i] == RequestedOrientation ? m_SelectedStyle : m_Style);
            }

            if (!HasRun())
            {
                ClearRunRects();
                return;
            }

            float rowHeight = m_BoxSize.y * k_RowHeightScale;

            y += m_BoxSize.y + k_Margin;
            m_SpawnRect = new Rect(x, y, m_SpawnWidth, rowHeight);
            m_ClearRect = new Rect(m_SpawnRect.xMax + k_Margin, y, m_ClearWidth, rowHeight);
            GUI.Label(m_SpawnRect, s_SpawnLabel, m_Style);
            GUI.Label(m_ClearRect, s_ClearLabel, m_Style);
            GUI.Label(new Rect(m_ClearRect.xMax + k_Margin, y, m_CountWidth, rowHeight), m_EnemyCount, m_Style);

            y += rowHeight + k_Margin;
            var healthRect = new Rect(x, y, m_HealthWidth, rowHeight);
            m_HurtRect = new Rect(healthRect.xMax + k_Margin, y, m_HurtWidth, rowHeight);
            m_HealRect = new Rect(m_HurtRect.xMax + k_Margin, y, m_HealWidth, rowHeight);
            m_InvulnerableRect = new Rect(m_HealRect.xMax + k_Margin, y, m_InvulnerableWidth, rowHeight);
            m_RestartRect = new Rect(m_InvulnerableRect.xMax + k_Margin, y, m_RestartWidth, rowHeight);
            GUI.Label(healthRect, m_HealthReading, m_Style);
            GUI.Label(m_HurtRect, s_HurtLabel, m_Style);
            GUI.Label(m_HealRect, s_HealLabel, m_Style);
            GUI.Label(m_InvulnerableRect, s_InvulnerableLabel, m_StageRoot.Run.PlayerHealth.IsInvulnerable ? m_SelectedStyle : m_Style);
            GUI.Label(m_RestartRect, s_RestartLabel, m_Style);

            y += rowHeight + k_Margin;
            var progressRect = new Rect(x, y, m_ProgressWidth, rowHeight);
            m_AddXpRect = new Rect(progressRect.xMax + k_Margin, y, m_AddXpWidth, rowHeight);
            GUI.Label(progressRect, m_ProgressReading, m_Style);
            GUI.Label(m_AddXpRect, s_AddXpLabel, m_Style);

            y += rowHeight + k_Margin;
            var pickupRect = new Rect(x, y, m_PickupsWidth, rowHeight);
            m_SpawnPickupsRect = new Rect(pickupRect.xMax + k_Margin, y, m_SpawnPickupsWidth, rowHeight);
            GUI.Label(pickupRect, m_PickupReading, m_Style);
            GUI.Label(m_SpawnPickupsRect, s_SpawnPickupsLabel, m_Style);

            y += rowHeight + k_Margin;
            GUI.Label(new Rect(x, y, m_AttackWidth, m_BoxSize.y), m_AttackReading, m_Style);
        }

        // Hidden elements must not react to taps.
        private void ClearPanelRects()
        {
            m_CloseRect = default;
            for (int i = 0; i < m_OrientationRects.Length; i++)
                m_OrientationRects[i] = default;

            ClearRunRects();
        }

        private void ClearRunRects()
        {
            m_SpawnRect = default;
            m_ClearRect = default;
            m_HurtRect = default;
            m_HealRect = default;
            m_InvulnerableRect = default;
            m_RestartRect = default;
            m_AddXpRect = default;
            m_SpawnPickupsRect = default;
        }

        private bool HasRun()
        {
            return m_StageRoot != null && m_StageRoot.Run != null;
        }

        private EnemyDefinition GetTestEnemy()
        {
            if (m_TestEnemy != null || !App.IsInitialized)
                return m_TestEnemy;

            var enemies = App.Services.ContentCatalog.Enemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                if (enemies[i] != null && enemies[i].Id == k_TestEnemyId)
                {
                    m_TestEnemy = enemies[i];
                    break;
                }
            }

            if (m_TestEnemy == null)
                Debug.LogWarning($"[DevTools] No enemy definition with ID '{k_TestEnemyId}' in the ContentCatalog.");

            return m_TestEnemy;
        }

        // A random point on the rectangle around the camera's visible area, expanded by the margin.
        private static Vector2 RandomPointOutsideView(Camera view, float margin)
        {
            float halfHeight = view.orthographicSize + margin;
            float halfWidth = view.orthographicSize * view.aspect + margin;
            float angle = Random.value * Mathf.PI * 2f;
            var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            float scaleX = Mathf.Abs(direction.x) > 1e-4f ? halfWidth / Mathf.Abs(direction.x) : float.MaxValue;
            float scaleY = Mathf.Abs(direction.y) > 1e-4f ? halfHeight / Mathf.Abs(direction.y) : float.MaxValue;
            return (Vector2)view.transform.position + direction * Mathf.Min(scaleX, scaleY);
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
            m_CenteredStyle = new GUIStyle(m_Style) { alignment = TextAnchor.MiddleCenter };

            m_BoxSize = m_Style.CalcSize(s_WidestReading);
            // Converted with the HUD's dp rule; the overlay draws in screen pixels (canvas scale 1).
            m_EdgeMargin = SafeAreaFitter.MarginInCanvasUnits(k_EdgeMarginDp, Screen.dpi, 1f);
            m_CloseSize = Mathf.Max(SafeAreaFitter.MarginInCanvasUnits(k_MinTouchDp, Screen.dpi, 1f), m_BoxSize.y);
            m_ShortWidth = Mathf.Max(m_Style.CalcSize(s_WidestShortReading).x, m_CloseSize);
            m_ButtonWidth = 0f;
            foreach (GUIContent label in s_OrientationLabels)
                m_ButtonWidth = Mathf.Max(m_ButtonWidth, m_Style.CalcSize(label).x);

            m_SpawnWidth = m_Style.CalcSize(s_SpawnLabel).x;
            m_ClearWidth = m_Style.CalcSize(s_ClearLabel).x;
            m_CountWidth = m_Style.CalcSize(s_WidestCount).x;
            m_HealthWidth = m_Style.CalcSize(s_WidestHealth).x;
            m_HurtWidth = m_Style.CalcSize(s_HurtLabel).x;
            m_HealWidth = m_Style.CalcSize(s_HealLabel).x;
            m_InvulnerableWidth = m_Style.CalcSize(s_InvulnerableLabel).x;
            m_RestartWidth = m_Style.CalcSize(s_RestartLabel).x;
            m_AttackWidth = m_Style.CalcSize(s_WidestAttack).x;
            m_AddXpWidth = m_Style.CalcSize(s_AddXpLabel).x;
            m_SpawnPickupsWidth = m_Style.CalcSize(s_SpawnPickupsLabel).x;
            m_ProgressWidth = m_Style.CalcSize(s_WidestProgress).x;
            m_PickupsWidth = m_Style.CalcSize(s_WidestPickups).x;

            // The panel is as wide as its widest row; it is right-aligned to the safe area.
            float readingRow = m_BoxSize.x + k_Margin + m_CloseSize;
            float orientationRow = s_OrientationLabels.Length * (m_ButtonWidth + k_Margin) - k_Margin;
            float enemyRow = m_SpawnWidth + m_ClearWidth + m_CountWidth + 2f * k_Margin;
            float playerRow = m_HealthWidth + m_HurtWidth + m_HealWidth + m_InvulnerableWidth + m_RestartWidth + 4f * k_Margin;
            float progressRow = m_ProgressWidth + k_Margin + m_AddXpWidth;
            float pickupRow = m_PickupsWidth + k_Margin + m_SpawnPickupsWidth;
            m_PanelWidth = Mathf.Max(Mathf.Max(Mathf.Max(readingRow, orientationRow), Mathf.Max(enemyRow, playerRow)),
                Mathf.Max(m_AttackWidth, Mathf.Max(progressRow, pickupRow)));

            m_StyledForShortSide = shortSide;
        }
    }
}
