using System;
using System.Collections.Generic;
using System.Globalization;
using Game.Core;
using Game.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Game.DevTools
{
    /// <summary>
    /// Development-only overlay (TECHNICAL_DESIGN.md, Section 15): a frame-rate readout and, when expanded, tabs for
    /// General (orientation, restart), Player (health controls), Enemies (spawning, tanks), Progress (XP, levels, loadout,
    /// basic attack), Pickups (spawning, counts), Skills (granting, levelling and evolving skills) and Spawn (the schedule readout, "+1 min" and spawning on/off).
    /// </summary>
    /// <remarks>
    /// Compiled only when GAME_DEVTOOLS is defined (the Android – Dev build profile). It creates itself at startup,
    /// so Runtime code never references it. Drawn with IMGUI, so it needs no Canvas; taps on its buttons are read
    /// through the Input System's touchscreen and mouse, not IMGUI events.
    /// It starts collapsed to a small FPS box in the top-right corner of the safe area, so it never covers the HUD;
    /// tapping the box opens the panel there, and its close button collapses it again.
    /// The frame-rate reading is averaged over a short window of unscaled time and rebuilt once per window.
    /// Only the selected tab's rows are drawn, so the panel stays small. Run tabs appear only while a Stage scene with a
    /// running <see cref="RunSession"/> is loaded. Taps reach only the elements drawn in the last repaint.
    /// As a development tool root, it reads the content catalog from <see cref="App.Services"/>.
    /// </remarks>
    public sealed class DevToolsOverlay : MonoBehaviour
    {
        private const float k_SampleWindowSeconds = 0.5f;
        private const float k_TankHealthMultiplier = 10f;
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
        private const float k_PickupRadius = 0.25f;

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
        private static readonly GUIContent s_SpawnTankLabel = new GUIContent("Spawn Tank");
        private const int k_TypesPerRow = 3;
        private static readonly string[] s_TypeIds = { "runner", "heavy", "ranged", "charger", "exploder", "miniboss", "stageboss", "heavy", "charger" };
        private const int k_FirstEliteType = 7; // from here on the types spawn as elites
        private static readonly GUIContent[] s_TypeLabels =
        {
            new GUIContent("Runner"), new GUIContent("Heavy"), new GUIContent("Ranged"), new GUIContent("Charger"), new GUIContent("Exploder"),
            new GUIContent("Mini-boss"), new GUIContent("Stage boss"), new GUIContent("Elite Heavy"), new GUIContent("Elite Charger"),
        };
        private static readonly GUIContent s_WidestCount = new GUIContent("Enemies 0000");
        private static readonly GUIContent s_WidestHealth = new GUIContent("HP 0000/0000");
        private static readonly GUIContent s_HurtLabel = new GUIContent("Hurt 10");
        private static readonly GUIContent s_HealLabel = new GUIContent("Heal 25");
        private static readonly GUIContent s_InvulnerableLabel = new GUIContent("Invuln");
        private static readonly GUIContent s_RestartLabel = new GUIContent("Restart");
        private static readonly GUIContent s_WidestAttack = new GUIContent("Attack 000  0.00 s  reach 0.0  000°");
        private static readonly GUIContent s_AddXpLabel = new GUIContent("+XP 10");
        private static readonly GUIContent s_SpawnPickupsLabel = new GUIContent("Spawn 50 pickups");
        private static readonly GUIContent s_AddLevelLabel = new GUIContent("+1 Level");
        private static readonly GUIContent s_AddGoldLabel = new GUIContent("+100 Gold");
        private static readonly GUIContent s_ResetSaveLabel = new GUIContent("Reset save");
        private static readonly GUIContent s_MaxUpgradesLabel = new GUIContent("Max upgrades");
        private static readonly GUIContent s_WidestLoadout = new GUIContent("basic_attack 5 · swiftness 5 · vitality 5");
        private static readonly GUIContent[] s_TabLabels =
        {
            new GUIContent("General"),
            new GUIContent("Player"),
            new GUIContent("Enemies"),
            new GUIContent("Progress"),
            new GUIContent("Pickups"),
            new GUIContent("Skills"),
            new GUIContent("Spawn"),
        };
        private static readonly GUIContent s_WidestSpawnTime = new GUIContent("t 00:00  target 000/000  active 000");
        private static readonly GUIContent s_WidestSpawnNext = new GUIContent("next swarm 00:00  tier ×0.0/×0.00");
        private static readonly GUIContent s_SkipMinuteLabel = new GUIContent("+1 min");
        private static readonly GUIContent s_SpawningOnLabel = new GUIContent("Spawning: on");
        private static readonly GUIContent s_SpawningOffLabel = new GUIContent("Spawning: off");
        private static readonly GUIContent s_WidestSkill = new GUIContent("evolve orbiting_blades");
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
        private readonly GUIContent m_LoadoutReading = new GUIContent("--");
        private readonly List<Hit> m_Hits = new List<Hit>(24); // tappable elements drawn in the last repaint
        private readonly System.Text.StringBuilder m_LoadoutBuilder = new System.Text.StringBuilder(64);
        private GUIContent[] m_SkillLabels = new GUIContent[0];
        private Action[] m_GrantSkill = new Action[0];
        private GUIContent[] m_EvolveLabels = new GUIContent[0];
        private readonly GUIContent m_SpawnTimeReading = new GUIContent("t --");
        private readonly GUIContent m_SpawnNextReading = new GUIContent("next --");
        private int m_ShownSpawnSecond = -1, m_ShownTarget = -1, m_ShownActive = -1, m_ShownNextSwarm = -1;
        private float m_ShownTierHealth = -1f;
        private Action m_SkipMinute, m_ToggleSpawning;
        private Action[] m_PrepareEvolution = new Action[0];
        private Rect m_CollapsedRect;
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
        private int m_Tab; // index into s_TabLabels; kept across open and close
        private Loadout m_WatchedLoadout;
        private bool m_LoadoutDirty = true;
        private float m_RowHeight;
        private float m_TabWidth;

        private StageRoot m_StageRoot;
        private readonly System.Random m_SpawnRandom = new System.Random();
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
        public bool SpawnTestEnemy() => SpawnTestEnemy(1f);

        /// <summary>
        /// Spawns one test Chaser with its health scaled, just outside the camera's visible area; tanks make burn,
        /// explosions and stun visible.
        /// </summary>
        public bool SpawnTestEnemy(float healthMultiplier)
        {
            RunSession run = m_StageRoot != null ? m_StageRoot.Run : null;
            Camera view = Camera.main;
            EnemyDefinition definition = GetTestEnemy();
            if (run == null || view == null || definition == null)
                return false;

            return run.Enemies.Spawn(definition, SpawnPoint(run, view, definition.CollisionRadius), healthMultiplier) != null;
        }

        /// <summary>Spawns one enemy of the catalog type <paramref name="id"/> just outside the view. Called by the overlay's buttons.</summary>
        public bool SpawnTestEnemy(string id, float healthMultiplier, bool elite = false)
        {
            RunSession run = m_StageRoot != null ? m_StageRoot.Run : null;
            Camera view = Camera.main;
            if (run == null || view == null || !App.IsInitialized)
                return false;

            var enemies = App.Services.ContentCatalog.Enemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                if (enemies[i] == null || enemies[i].Id != id)
                    continue;

                // Through the director, so the boss is tracked and gets the minute's strength like a scheduled one.
                if (enemies[i].Role != EnemyRole.Ordinary && run.Spawner != null)
                    return run.Spawner.SpawnScheduledBoss(enemies[i], VisibleArea(view)) != null;

                return run.Enemies.Spawn(enemies[i], SpawnPoint(run, view, enemies[i].CollisionRadius), healthMultiplier, elite: elite) != null;
            }

            Debug.LogWarning($"[DevTools] No enemy definition with ID '{id}' in the ContentCatalog.");
            return false;
        }

        /// <summary>Despawns every active enemy, enemy shot and ground hazard and ends a stage boss fight. Called by the overlay's button.</summary>
        public void ClearEnemies()
        {
            RunSession run = m_StageRoot != null ? m_StageRoot.Run : null;
            run?.ClearEnemies();
        }

        /// <summary>Starts a fresh run by reloading the Stage scene (one run per Stage-scene load).</summary>
        public void RestartRun()
        {
            if (HasRun())
                SceneManager.LoadScene(m_StageRoot.gameObject.scene.buildIndex);
        }

        private readonly struct Hit
        {
            public Hit(Rect rect, Action action)
            {
                Rect = rect;
                Action = action;
            }

            public Rect Rect { get; }
            public Action Action { get; }
        }

        private Action m_SpawnTank;
        private Action[] m_SpawnType;
        private Action m_AddGold, m_ResetSave, m_MaxUpgrades;
        private Action m_Close, m_Restart, m_Spawn, m_Clear, m_Hurt, m_Heal, m_ToggleInvulnerable, m_AddXp, m_AddLevel, m_SpawnPickups;
        private Action[] m_SelectTab;
        private Action[] m_SelectOrientation;

        private void Awake()
        {
            m_Close = () => m_IsExpanded = false;
            m_Restart = RestartRun;
            m_AddGold = () => App.Services.Progression.AddGold(100);
            m_MaxUpgrades = () => App.Services.Progression.MaxUpgrades(); // counts from the next run
            m_ResetSave = () =>
            {
                App.Services.Progression.StartOver();
                App.Services.Settings.StartOver();
                App.Services.SceneFlow.Restart();
            };
            m_Spawn = () => SpawnTestEnemy();
            m_SpawnTank = () => SpawnTestEnemy(k_TankHealthMultiplier);
            m_SpawnType = new Action[s_TypeIds.Length];
            for (int i = 0; i < s_TypeIds.Length; i++)
            {
                string id = s_TypeIds[i];
                bool elite = i >= k_FirstEliteType;
                m_SpawnType[i] = () => SpawnTestEnemy(id, 1f, elite);
            }
            m_SkipMinute = () => m_StageRoot.Run.SkipTime(60f);
            m_ToggleSpawning = () =>
            {
                SpawnDirector spawner = m_StageRoot.Run.Spawner;
                if (spawner != null)
                    spawner.Enabled = !spawner.Enabled;
            };
            m_Clear = ClearEnemies;
            m_Hurt = () => m_StageRoot.Run.PlayerHealth.TakeDamage(k_HurtAmount);
            m_Heal = () => m_StageRoot.Run.PlayerHealth.Heal(k_HealAmount);
            m_ToggleInvulnerable = () => m_StageRoot.Run.PlayerHealth.IsInvulnerable = !m_StageRoot.Run.PlayerHealth.IsInvulnerable;
            m_AddXp = () => m_StageRoot.Run.AddXp(k_XpAmount);
            m_AddLevel = () => m_StageRoot.Run.AddXp(m_StageRoot.Run.Progress.XpToNextLevel - m_StageRoot.Run.Progress.Xp);
            m_SpawnPickups = SpawnTestPickups;
            m_SelectTab = new Action[s_TabLabels.Length];
            for (int i = 0; i < m_SelectTab.Length; i++)
            {
                int tab = i;
                m_SelectTab[i] = () => m_Tab = tab;
            }

            m_SelectOrientation = new Action[s_Orientations.Length];
            for (int i = 0; i < m_SelectOrientation.Length; i++)
            {
                ScreenOrientation orientation = s_Orientations[i];
                m_SelectOrientation[i] = () => RequestOrientation(orientation);
            }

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
            UpdateSpawnReadings();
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

            for (int i = 0; i < m_Hits.Count; i++)
            {
                if (m_Hits[i].Rect.Contains(guiPosition))
                {
                    m_Hits[i].Action();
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
                m_StageRoot.Run.Pickups.Spawn(1, SpawnPoint(m_StageRoot.Run, view, k_PickupRadius));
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

            UpdateLoadoutReading();
        }

        // The spawn readout changes at most a few times a second, so its text is rebuilt only then.
        private void UpdateSpawnReadings()
        {
            SpawnDirector spawner = HasRun() ? m_StageRoot.Run.Spawner : null;
            if (spawner == null)
                return;

            int second = Mathf.FloorToInt(m_StageRoot.Run.RunTime);
            int active = m_StageRoot.Run.Enemies.ActiveCount;
            if (second != m_ShownSpawnSecond || spawner.Target != m_ShownTarget || active != m_ShownActive)
            {
                m_ShownSpawnSecond = second;
                m_ShownTarget = spawner.Target;
                m_ShownActive = active;
                m_SpawnTimeReading.text = string.Format(CultureInfo.InvariantCulture, "t {0}:{1:00}  target {2}/{3}  active {4}",
                    second / 60, second % 60, spawner.Target, spawner.MaxAlive, active);
            }

            int next = float.IsInfinity(spawner.NextSwarmTime) ? -1 : Mathf.FloorToInt(spawner.NextSwarmTime);
            if (next != m_ShownNextSwarm || spawner.HealthMultiplier != m_ShownTierHealth)
            {
                m_ShownNextSwarm = next;
                m_ShownTierHealth = spawner.HealthMultiplier;
                string swarm = next < 0 ? "none" : string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}", next / 60, next % 60);
                m_SpawnNextReading.text = string.Format(CultureInfo.InvariantCulture, "next swarm {0}  tier ×{1:0.#}/×{2:0.##}",
                    swarm, spawner.HealthMultiplier, spawner.DamageMultiplier);
            }
        }

        private void UpdateLoadoutReading()
        {
            Loadout loadout = m_StageRoot.LevelUp != null ? m_StageRoot.LevelUp.Loadout : null;
            if (loadout != m_WatchedLoadout)
            {
                if (m_WatchedLoadout != null)
                    m_WatchedLoadout.Changed -= MarkLoadoutDirty;
                m_WatchedLoadout = loadout;
                if (loadout != null)
                    loadout.Changed += MarkLoadoutDirty;
                m_LoadoutDirty = true;
            }

            if (!m_LoadoutDirty || loadout == null)
                return;

            m_LoadoutDirty = false;
            m_LoadoutBuilder.Clear();
            for (int i = 0; i < loadout.Skills.Count; i++)
                AppendLoadoutItem(loadout.Skills[i].Id, loadout.SkillLevel(loadout.Skills[i]));
            for (int i = 0; i < loadout.Passives.Count; i++)
                AppendLoadoutItem(loadout.Passives[i].Id, loadout.PassiveLevel(loadout.Passives[i]));
            m_LoadoutReading.text = m_LoadoutBuilder.ToString();
            UpdateSkillButtons(loadout);
        }

        // One button per acquirable skill; labels change only with the loadout, so text is built only then.
        private void UpdateSkillButtons(Loadout loadout)
        {
            IReadOnlyList<SkillDefinition> pool = m_StageRoot.LevelUp.SkillPool;
            if (m_GrantSkill.Length != pool.Count)
            {
                m_GrantSkill = new Action[pool.Count];
                m_SkillLabels = new GUIContent[pool.Count];
                for (int i = 0; i < pool.Count; i++)
                {
                    int index = i;
                    m_GrantSkill[i] = () => m_StageRoot.LevelUp.GrantSkill(m_StageRoot.LevelUp.SkillPool[index]);
                    m_SkillLabels[i] = new GUIContent();
                }
            }

            for (int i = 0; i < pool.Count; i++)
                m_SkillLabels[i].text = pool[i].Id + " Lv " + loadout.SkillLevel(pool[i]);

            // Evolve-ready buttons: the skill to level 5 plus its paired passive, so the next level-up can offer it.
            IReadOnlyList<SkillDefinition> evolvable = m_StageRoot.LevelUp.EvolvableSkills;
            if (m_PrepareEvolution.Length != evolvable.Count)
            {
                m_PrepareEvolution = new Action[evolvable.Count];
                m_EvolveLabels = new GUIContent[evolvable.Count];
                for (int i = 0; i < evolvable.Count; i++)
                {
                    int index = i;
                    m_PrepareEvolution[i] = () => m_StageRoot.LevelUp.PrepareEvolution(m_StageRoot.LevelUp.EvolvableSkills[index]);
                    m_EvolveLabels[i] = new GUIContent("evolve " + evolvable[i].Id);
                }
            }
        }

        private void AppendLoadoutItem(string id, int level)
        {
            if (m_LoadoutBuilder.Length > 0)
                m_LoadoutBuilder.Append(" · ");
            m_LoadoutBuilder.Append(id).Append(' ').Append(level);
        }

        private void MarkLoadoutDirty() => m_LoadoutDirty = true;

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
            m_Hits.Clear();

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
            else
            {
                y += m_CloseSize + k_Margin; // below the menu's Gold
            }

            if (!m_IsExpanded)
            {
                m_CollapsedRect = new Rect(right - m_ShortWidth, y, m_ShortWidth, m_CloseSize);
                GUI.Label(m_CollapsedRect, m_ShortContent, m_CenteredStyle);
                return;
            }

            m_CollapsedRect = default;
            float x = right - m_PanelWidth;

            // Header: frame rate and the close button.
            GUI.Label(new Rect(x, y, m_BoxSize.x, m_BoxSize.y), m_Content, m_Style);
            Button(new Rect(right - m_CloseSize, y, m_CloseSize, m_CloseSize), s_CloseLabel, m_Close, m_CenteredStyle);
            y += m_CloseSize + k_Margin;

            // Tab strip. Run tabs need a running Stage; without one only General is shown.
            int tabCount = HasRun() ? s_TabLabels.Length : 1;
            if (!HasRun())
                m_Tab = 0;
            for (int i = 0; i < tabCount; i++)
            {
                var rect = new Rect(x + i * (m_TabWidth + k_Margin), y, m_TabWidth, m_CloseSize);
                Button(rect, s_TabLabels[i], m_SelectTab[i], i == m_Tab ? m_SelectedStyle : m_CenteredStyle);
            }

            y += m_CloseSize + k_Margin;
            float cursor = x;
            switch (m_Tab)
            {
                case 0:
                    for (int i = 0; i < s_OrientationLabels.Length; i++)
                        cursor = Button(Place(ref cursor, y, s_OrientationLabels[i]), s_OrientationLabels[i], m_SelectOrientation[i],
                            s_Orientations[i] == RequestedOrientation ? m_SelectedStyle : m_Style);
                    y += m_RowHeight + k_Margin;
                    cursor = x;
                    Button(Place(ref cursor, y, s_RestartLabel), s_RestartLabel, m_Restart, m_Style);
                    Button(Place(ref cursor, y, s_AddGoldLabel), s_AddGoldLabel, m_AddGold, m_Style);
                    y += m_RowHeight + k_Margin;
                    cursor = x;
                    Button(Place(ref cursor, y, s_MaxUpgradesLabel), s_MaxUpgradesLabel, m_MaxUpgrades, m_Style);
                    Button(Place(ref cursor, y, s_ResetSaveLabel), s_ResetSaveLabel, m_ResetSave, m_Style);
                    break;
                case 1:
                    Label(Place(ref cursor, y, s_WidestHealth), m_HealthReading);
                    Button(Place(ref cursor, y, s_HurtLabel), s_HurtLabel, m_Hurt, m_Style);
                    Button(Place(ref cursor, y, s_HealLabel), s_HealLabel, m_Heal, m_Style);
                    Button(Place(ref cursor, y, s_InvulnerableLabel), s_InvulnerableLabel, m_ToggleInvulnerable,
                        m_StageRoot.Run.PlayerHealth.IsInvulnerable ? m_SelectedStyle : m_Style);
                    break;
                case 2:
                    Button(Place(ref cursor, y, s_SpawnLabel), s_SpawnLabel, m_Spawn, m_Style);
                    Button(Place(ref cursor, y, s_SpawnTankLabel), s_SpawnTankLabel, m_SpawnTank, m_Style);
                    y += m_RowHeight + k_Margin;
                    cursor = x;
                    for (int i = 0; i < s_TypeLabels.Length; i++)
                    {
                        if (i > 0 && i % k_TypesPerRow == 0)
                        {
                            y += m_RowHeight + k_Margin;
                            cursor = x;
                        }

                        Button(Place(ref cursor, y, s_TypeLabels[8]), s_TypeLabels[i], m_SpawnType[i], m_Style);
                    }

                    y += m_RowHeight + k_Margin;
                    cursor = x;
                    Button(Place(ref cursor, y, s_ClearLabel), s_ClearLabel, m_Clear, m_Style);
                    Label(Place(ref cursor, y, s_WidestCount), m_EnemyCount);
                    break;
                case 3:
                    Label(Place(ref cursor, y, s_WidestProgress), m_ProgressReading);
                    // Buttons on their own row, so the tab fits a portrait screen.
                    y += m_RowHeight + k_Margin;
                    cursor = x;
                    Button(Place(ref cursor, y, s_AddXpLabel), s_AddXpLabel, m_AddXp, m_Style);
                    Button(Place(ref cursor, y, s_AddLevelLabel), s_AddLevelLabel, m_AddLevel, m_Style);
                    y += m_RowHeight + k_Margin;
                    cursor = x;
                    Label(Place(ref cursor, y, s_WidestLoadout), m_LoadoutReading);
                    y += m_RowHeight + k_Margin;
                    cursor = x;
                    Label(Place(ref cursor, y, s_WidestAttack), m_AttackReading);
                    break;
                case 4:
                    Label(Place(ref cursor, y, s_WidestPickups), m_PickupReading);
                    Button(Place(ref cursor, y, s_SpawnPickupsLabel), s_SpawnPickupsLabel, m_SpawnPickups, m_Style);
                    break;
                case 5:
                    for (int i = 0; i < m_SkillLabels.Length; i++)
                    {
                        // Three per row, matching the panel width computed below.
                        if (i > 0 && i % 3 == 0)
                        {
                            y += m_RowHeight + k_Margin;
                            cursor = x;
                        }

                        Button(Place(ref cursor, y, s_WidestSkill), m_SkillLabels[i], m_GrantSkill[i], m_Style);
                    }

                    for (int i = 0; i < m_EvolveLabels.Length; i++)
                    {
                        if (i % 3 == 0)
                        {
                            y += m_RowHeight + k_Margin;
                            cursor = x;
                        }

                        Button(Place(ref cursor, y, s_WidestSkill), m_EvolveLabels[i], m_PrepareEvolution[i], m_Style);
                    }
                    break;
                case 6:
                    Label(Place(ref cursor, y, s_WidestSpawnTime), m_SpawnTimeReading);
                    y += m_RowHeight + k_Margin;
                    cursor = x;
                    Label(Place(ref cursor, y, s_WidestSpawnNext), m_SpawnNextReading);
                    y += m_RowHeight + k_Margin;
                    cursor = x;
                    Button(Place(ref cursor, y, s_SkipMinuteLabel), s_SkipMinuteLabel, m_SkipMinute, m_Style);
                    bool spawning = m_StageRoot.Run.Spawner == null || m_StageRoot.Run.Spawner.Enabled;
                    GUIContent toggle = spawning ? s_SpawningOnLabel : s_SpawningOffLabel;
                    Button(Place(ref cursor, y, s_SpawningOffLabel), toggle, m_ToggleSpawning, spawning ? m_Style : m_SelectedStyle);
                    break;
            }
        }

        // The next element's rect in the current row, sized for the given (widest) content; advances the cursor.
        private Rect Place(ref float cursor, float y, GUIContent sizing)
        {
            var rect = new Rect(cursor, y, m_Style.CalcSize(sizing).x, m_RowHeight);
            cursor = rect.xMax + k_Margin;
            return rect;
        }

        private float Button(Rect rect, GUIContent label, Action action, GUIStyle style)
        {
            GUI.Label(rect, label, style);
            m_Hits.Add(new Hit(rect, action));
            return rect.xMax + k_Margin;
        }

        private void Label(Rect rect, GUIContent content)
        {
            GUI.Label(rect, content, m_Style);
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

        // Just outside the camera's view, inside the play area and clear of obstacles (the stage's spawn rule).
        private Vector2 SpawnPoint(RunSession run, Camera view, float radius)
        {
            return run.World.FindSpawnPoint(VisibleArea(view), k_SpawnMarginWorldUnits, radius, m_SpawnRandom);
        }

        private static Rect VisibleArea(Camera view)
        {
            float halfHeight = view.orthographicSize;
            float halfWidth = halfHeight * view.aspect;
            Vector2 centre = view.transform.position;
            return new Rect(centre.x - halfWidth, centre.y - halfHeight, halfWidth * 2f, halfHeight * 2f);
        }

        private float Widest(GUIContent[] contents)
        {
            float widest = 0f;
            foreach (GUIContent content in contents)
                widest = Mathf.Max(widest, m_Style.CalcSize(content).x);
            return widest;
        }

        private float RowWidth(params GUIContent[] contents)
        {
            float width = -k_Margin;
            foreach (GUIContent content in contents)
                width += m_Style.CalcSize(content).x + k_Margin;
            return width;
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
            m_RowHeight = m_BoxSize.y * k_RowHeightScale;
            m_TabWidth = Mathf.Max(m_CloseSize, Widest(s_TabLabels));

            // The panel is as wide as its widest row across all tabs; it is right-aligned to the safe area.
            float widest = Mathf.Max(m_BoxSize.x + k_Margin + m_CloseSize, s_TabLabels.Length * (m_TabWidth + k_Margin) - k_Margin);
            widest = Mathf.Max(widest, RowWidth(s_OrientationLabels));
            widest = Mathf.Max(widest, RowWidth(s_WidestHealth, s_HurtLabel, s_HealLabel, s_InvulnerableLabel));
            widest = Mathf.Max(widest, RowWidth(s_SpawnLabel, s_SpawnTankLabel));
            widest = Mathf.Max(widest, RowWidth(s_TypeLabels[8], s_TypeLabels[8], s_TypeLabels[8]));
            widest = Mathf.Max(widest, RowWidth(s_ClearLabel, s_WidestCount));
            widest = Mathf.Max(widest, RowWidth(s_WidestProgress));
            widest = Mathf.Max(widest, RowWidth(s_AddXpLabel, s_AddLevelLabel));
            widest = Mathf.Max(widest, RowWidth(s_WidestLoadout));
            widest = Mathf.Max(widest, RowWidth(s_WidestAttack));
            widest = Mathf.Max(widest, RowWidth(s_WidestPickups, s_SpawnPickupsLabel));
            widest = Mathf.Max(widest, RowWidth(s_WidestSkill, s_WidestSkill, s_WidestSkill));
            widest = Mathf.Max(widest, RowWidth(s_WidestSpawnTime));
            widest = Mathf.Max(widest, RowWidth(s_WidestSpawnNext));
            widest = Mathf.Max(widest, RowWidth(s_SkipMinuteLabel, s_SpawningOffLabel));
            m_PanelWidth = widest;

            m_StyledForShortSide = shortSide;
        }
    }
}
