using Game.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Runtime
{
    /// <summary>
    /// The Stage scene's composition root (TECHNICAL_DESIGN.md, Sections 4 and 6).
    /// </summary>
    /// <remarks>
    /// Lives as long as the Stage scene. Reads the application context from <see cref="App.Services"/> in
    /// <c>Awake</c> and wires the scene: it passes services and the specific <see cref="Game.Core.ContentCatalog"/>
    /// definitions each system needs. It contains wiring only, no gameplay or UI logic. Other scene objects
    /// never access <see cref="App"/> themselves.
    /// It owns the only gameplay <c>Update()</c>, which ticks the <see cref="RunSession"/> while not paused, and it
    /// applies the <see cref="PauseController"/> to <c>Time.timeScale</c>. Losing focus is treated like going to the
    /// background (Section 6, Pause model).
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class StageRoot : MonoBehaviour
    {
        [SerializeField]
        private PlayerMovement m_Player;

        [SerializeField]
        [Tooltip("Played when the scene starts on its own in the Editor; otherwise the stage chosen in Stage Selection is.")]
        private StageDefinition m_Stage;

        [SerializeField]
        [Tooltip("The gameplay camera (orthographic); its visible area keeps on-screen pickups from merging.")]
        private Camera m_Camera;

        [SerializeField]
        private PlayerHealth m_PlayerHealth;

        [SerializeField]
        private Enemy m_EnemyPrefab;

        [SerializeField]
        [Tooltip("Parent for pooled enemy instances.")]
        private Transform m_EnemyContainer;

        [SerializeField]
        [Tooltip("The character's built-in basic attack (the prototype has one fixed character).")]
        private SkillDefinition m_BasicAttack;

        [Header("XP")]
        [SerializeField]
        private EconomyConfig m_Economy;

        [SerializeField]
        private Pickup m_PickupPrefab;

        [SerializeField]
        [Tooltip("Parent for pooled XP pickups.")]
        private Transform m_PickupContainer;

        [SerializeField]
        private PickupSettings m_PickupSettings = PickupSettings.Default;

        [Header("Feedback and HUD")]
        [SerializeField]
        private PlayerHitFeedback m_PlayerHitFeedback;

        [SerializeField]
        private HealthBar m_HealthBar;

        [SerializeField]
        private XpBar m_XpBar;

        [SerializeField]
        private LowHealthOverlay m_LowHealthOverlay;

        [SerializeField]
        private ResultsScreen m_ResultsScreen;

        [SerializeField]
        private MeleeArcView m_MeleeArcView;

        [Header("Projectiles")]
        [SerializeField]
        private Projectile m_ProjectilePrefab;

        [SerializeField]
        [Tooltip("The disc of ice pits and explosions.")]
        private SkillEffect m_SkillEffectPrefab;

        [SerializeField]
        [Tooltip("Parent for pooled projectiles.")]
        private Transform m_ProjectileContainer;

        [SerializeField]
        private EnemyShot m_EnemyShotPrefab;

        [SerializeField]
        private EliteSettings m_EliteSettings;

        [SerializeField]
        private Transform m_EliteMarkerPrefab;

        [SerializeField]
        private EnemyShot m_FlameWavePrefab;

        [SerializeField]
        [Tooltip("Parent for pooled enemy shots.")]
        private Transform m_EnemyShotContainer;

        [SerializeField]
        private EnemyHazard m_EnemyHazardPrefab;

        [SerializeField]
        [Tooltip("Parent for pooled ground hazards.")]
        private Transform m_EnemyHazardContainer;

        [Header("Play area")]
        [SerializeField]
        private ObstacleView m_ObstacleView;

        [SerializeField]
        private PlayAreaBorderView m_PlayAreaBorderView;

        [SerializeField]
        private ArenaRingView m_ArenaRingView;

        [Header("Pause and timer")]
        [SerializeField]
        private RunTimer m_RunTimer;

        [SerializeField]
        private PauseButton m_PauseButton;

        [SerializeField]
        private PauseScreen m_PauseScreen;

        [Header("Level-up")]
        [SerializeField]
        private LevelUpScreen m_LevelUpScreen;

        [SerializeField]
        private RunGoldCounter m_RunGoldCounter;

        [SerializeField]
        private SlotRowsView m_SlotRows;

        [Header("Bosses")]
        [SerializeField]
        private OffscreenBossArrows m_BossArrows;

        // Views this root created per skill instance, so an evolution can swap them.
        private readonly System.Collections.Generic.Dictionary<SkillInstance, GameObject> m_SkillViews =
            new System.Collections.Generic.Dictionary<SkillInstance, GameObject>();

        private SkillInstance m_BasicAttackInstance;
        private RunAudio m_Audio;

        /// <summary>The current run; null if the scene is not wired correctly.</summary>
        public RunSession Run { get; private set; }

        /// <summary>The run's pause reasons; null if the scene is not wired correctly.</summary>
        public PauseController Pause { get; private set; }

        /// <summary>The run's level-up flow; null if the scene is not wired correctly.</summary>
        public LevelUpFlow LevelUp { get; private set; }

        /// <summary>The player's stats, fed by the permanent upgrades and the run's passives.</summary>
        public PlayerStats Stats { get; private set; }

        private void Awake()
        {
            // Fails fast with App's error message if the application bootstrap did not complete.
            AppServices services = App.Services;
            if (services.SceneFlow.SelectedStage != null)
                m_Stage = services.SceneFlow.SelectedStage;

            if (m_Player == null || m_Camera == null || m_PlayerHealth == null || m_EnemyPrefab == null || m_EnemyContainer == null || m_BasicAttack == null ||
                m_Economy == null || m_PickupPrefab == null || m_PickupContainer == null ||
                m_PlayerHitFeedback == null || m_HealthBar == null || m_XpBar == null || m_LowHealthOverlay == null || m_ResultsScreen == null ||
                m_MeleeArcView == null || m_Stage == null || m_RunTimer == null || m_PauseButton == null || m_PauseScreen == null ||
                m_ObstacleView == null || m_PlayAreaBorderView == null || m_ArenaRingView == null || m_LevelUpScreen == null ||
                m_RunGoldCounter == null || m_SlotRows == null || m_ProjectilePrefab == null || m_ProjectileContainer == null || m_SkillEffectPrefab == null ||
                m_EliteSettings == null || m_EliteMarkerPrefab == null ||
                m_EnemyShotPrefab == null || m_FlameWavePrefab == null || m_EnemyShotContainer == null ||
                m_EnemyHazardPrefab == null || m_EnemyHazardContainer == null || m_BossArrows == null)
            {
                Debug.LogError("[StageRoot] A player, stage, obstacle or border view, enemy, skill, projectile, XP, feedback, HUD, level-up or pause reference is not assigned.", this);
                enabled = false;
                return;
            }

            var skills = new SkillSystem();
            skills.Added += CreateSkillView;
            skills.Replaced += OnSkillReplaced;
            skills.UpgradesFor = services.Progression.Totals;
            SkillInstance basicAttack = skills.Add(m_BasicAttack);
            m_BasicAttackInstance = basicAttack;
            if (basicAttack == null)
            {
                enabled = false;
                return;
            }

            var enemies = new EnemySystem(m_EnemyPrefab, m_EnemyContainer, m_EliteSettings,
                new EliteMarkerPool(m_EliteMarkerPrefab, m_EnemyContainer));
            var world = new StageWorld(m_Stage.PlayAreaSize, m_Stage.Obstacles);
            var spawner = new SpawnDirector(m_Stage.Spawning, enemies, world, new System.Random());
            var effects = new SkillEffectSystem(m_SkillEffectPrefab, m_ProjectileContainer);
            Run = new RunSession(m_Player, m_PlayerHealth, enemies, skills,
                new PickupSystem(m_PickupPrefab, m_PickupContainer, m_PickupSettings), new RunState(m_Economy), new RunEvents(),
                world,
                new ProjectileSystem(m_ProjectilePrefab, m_ProjectileContainer, new System.Random(), effects),
                spawner,
                new EnemyProjectileSystem(m_EnemyShotPrefab, m_EnemyShotContainer, m_FlameWavePrefab),
                new EnemyHazardSystem(m_EnemyHazardPrefab, m_EnemyHazardContainer),
                new StageBossEncounter(m_Stage.StageBoss, spawner, enemies, world, new System.Random())) { Effects = effects };

            m_ObstacleView.Initialize(m_Stage.Obstacles);
            m_PlayAreaBorderView.Initialize(m_Stage.PlayAreaSize);
            m_ArenaRingView.Initialize(world, m_ObstacleView);

            m_PlayerHitFeedback.Initialize(m_PlayerHealth);
            m_HealthBar.Initialize(m_PlayerHealth);
            m_XpBar.Initialize(Run.Progress);
            m_LowHealthOverlay.Initialize(m_PlayerHealth);
            LocalizationService localization = App.Services.Localization;
            m_MeleeArcView.Initialize(basicAttack);

            Pause = new PauseController();
            Pause.PausedChanged += paused => Time.timeScale = paused ? 0f : 1f;
            m_RunTimer.Initialize(Run, m_Stage.BossTime);
            m_BossArrows.Initialize(Run.Spawner.Bosses, m_Camera);
            m_PauseButton.Initialize(Pause, Run.Controller);
            m_PauseScreen.Initialize(Pause, localization, Run.Abandon, services.Settings, services.Audio);

            UpgradeTotals upgrades = services.Progression.Totals();
            m_PlayerHealth.ApplyUpgrades(upgrades);
            Run.Upgrades = upgrades;
            enemies.StrongEnemyDamageMultiplier = 1f + upgrades[UpgradeEffect.StrongEnemyDamagePercent];
            Stats = new PlayerStats(m_PlayerHealth.BaseMaximum, m_Player.BaseMoveSpeed, m_PickupSettings.PickupRadius, upgrades);
            Stats.Changed += ApplyStats;
            ApplyStats();
            LevelUp = new LevelUpFlow(Run, Pause, new Loadout(), Stats, App.Services.ContentCatalog.Skills, App.Services.ContentCatalog.Passives, m_Economy,
                System.Environment.TickCount);
            m_LevelUpScreen.Initialize(LevelUp, localization, m_Economy);
            m_RunGoldCounter.Initialize(Run.Progress);
            m_SlotRows.Initialize(LevelUp.Loadout);
            m_ResultsScreen.Initialize(LevelUp.Loadout, services.SceneFlow.ReturnToStageSelection, localization);
            Run.Controller.Ended += _ =>
            {
                Pause.Add(PauseReason.RunEnded);
                RunSummary summary = Run.Summarize(m_Stage.BossTime, m_Stage.VictoryReward);
                bool newBest = services.Progression.ApplySettlement(m_Stage.Id, summary); // saved before the player sees it
                m_ResultsScreen.Show(summary, newBest, services.Progression.HasUnsavedChanges, Run.Skills.DamageTable());
            };
            // After the handler above: it pauses the run, and the last sound must start after that.
            m_Audio = new RunAudio(services.Audio, Run, LevelUp, Pause);
            ButtonSounds.Attach(gameObject, services.Audio);
        }

        private void Update()
        {
            bool playing = Run.Controller.Phase == RunPhase.Playing;

            // The Android back action arrives as Escape; it is read while paused too, because input is not gameplay.
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                if (!playing)
                    m_ResultsScreen.HandleBack();
                else if (!m_PauseScreen.HandleBack())
                    Pause.HandleBack();
            }

            // RunSession stops simulating once the run has ended.
            if (!Pause.IsPaused)
                Run.Tick(Time.deltaTime, VisibleWorldArea(m_Camera));

            // After the run checks, so a run end takes precedence over a level-up earned in the same frame.
            LevelUp.Tick();
            m_Audio.Tick();
        }

        private void OnApplicationPause(bool paused)
        {
            LogApplicationEvent("OnApplicationPause", paused);
            OnAppAway(paused);
        }

        private void OnApplicationFocus(bool focused)
        {
            LogApplicationEvent("OnApplicationFocus", focused);
            OnAppAway(!focused);
        }

        private void OnAppAway(bool away)
        {
            if (Pause == null)
                return;

            if (!away)
                Pause.ReturnFromBackground();
            else if (Run.Controller.Phase == RunPhase.Playing)
                Pause.EnterBackground();
        }

        // Skills that join the run with a view prefab (Tremor, Orbiting Blades) get their visual under the player.
        private void CreateSkillView(SkillInstance skill)
        {
            GameObject prefab = skill.Definition.ViewPrefab;
            if (prefab == null)
                return;

            GameObject view = Instantiate(prefab, m_Player.transform);
            m_SkillViews[skill] = view;
            if (view.TryGetComponent(out ISkillView skillView))
                skillView.Initialize(skill);
            else
                Debug.LogError($"[StageRoot] The view prefab of skill '{skill.Definition.Id}' has no ISkillView.", prefab);
        }

        // An evolution retires the old skill's view (the basic attack's lives in the scene) and creates the new one's.
        private void OnSkillReplaced(SkillInstance old, SkillInstance evolved)
        {
            if (m_SkillViews.TryGetValue(old, out GameObject view))
            {
                Destroy(view);
                m_SkillViews.Remove(old);
            }
            else if (old == m_BasicAttackInstance)
            {
                m_MeleeArcView.gameObject.SetActive(false);
            }

            CreateSkillView(evolved);
        }

        private void ApplyStats()
        {
            m_PlayerHealth.SetMaximum(Stats.MaxHealth);
            m_Player.SetMoveSpeed(Stats.MoveSpeed);
            Run.Pickups.SetPickupRadius(Stats.PickupRadius);
            Run.DamageMultiplier = Stats.DamageMultiplier;
            Run.CooldownMultiplier = Stats.CooldownMultiplier;
            Run.AreaMultiplier = Stats.AreaMultiplier;
        }

        private void OnDestroy()
        {
            // A scene reload (developer Restart) must not inherit a paused time scale.
            Time.timeScale = 1f;
            m_Audio?.End();
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR"), System.Diagnostics.Conditional("GAME_DEVTOOLS")]
        private static void LogApplicationEvent(string callback, bool value)
        {
            Debug.Log($"[StageRoot] {callback}({value})");
        }

        private static Rect VisibleWorldArea(Camera view)
        {
            float halfHeight = view.orthographicSize;
            float halfWidth = halfHeight * view.aspect;
            Vector3 centre = view.transform.position;
            return new Rect(centre.x - halfWidth, centre.y - halfHeight, halfWidth * 2f, halfHeight * 2f);
        }
    }
}
