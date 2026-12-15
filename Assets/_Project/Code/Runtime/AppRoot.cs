using Game.Core;
using UnityEngine;
using UnityEngine.Audio;

namespace Game.Runtime
{
    /// <summary>
    /// The application composition root (TECHNICAL_DESIGN.md, Section 4).
    /// </summary>
    /// <remarks>
    /// Instantiated once from Resources before the first scene loads, regardless of which scene starts.
    /// It creates the application context, assigns <see cref="App.Services"/> and persists across scene loads.
    /// Do not place AppRoot in a scene.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class AppRoot : MonoBehaviour
    {
        private const string k_PrefabResourcePath = "AppRoot";

        // The single frame-rate configuration value, applied at startup (TECHNICAL_DESIGN.md, Sections 2 and 13).
        // Initial development value; the final operating frame rate stays open until real-device testing.
        // Without it Android renders at 30 fps; Android ignores QualitySettings.vSyncCount.
        private const int k_TargetFrameRate = 60;

        [SerializeField]
        private ContentCatalog m_ContentCatalog;

        [SerializeField]
        [Tooltip("The tab-separated text table (key, English, Turkish).")]
        private TextAsset m_StringTable;

        [SerializeField]
        [Tooltip("Holds the Gold a new player starts with.")]
        private EconomyConfig m_Economy;

        [SerializeField]
        private SoundCatalog m_Sounds;

        [SerializeField]
        private AudioMixer m_AudioMixer;

        // The context this instance created; null for a duplicate or a failed initialization.
        private AppServices m_Services;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (FindAnyObjectByType<AppRoot>() != null)
                return;

            var prefab = Resources.Load<AppRoot>(k_PrefabResourcePath);
            if (prefab == null)
            {
                Debug.LogError(
                    $"[AppRoot] Bootstrap failed: no AppRoot prefab at Resources/{k_PrefabResourcePath} " +
                    "(expected Assets/_Project/Resources/AppRoot.prefab). The application is not initialized.");
                return;
            }

            // Awake runs during Instantiate, so the application is initialized before any scene object's Awake.
            var instance = Instantiate(prefab);
            instance.name = prefab.name;
        }

        private void Awake()
        {
            if (App.IsInitialized)
            {
                Debug.LogError(
                    "[AppRoot] The application is already initialized by another AppRoot; this duplicate is destroyed. " +
                    "AppRoot is created only by its bootstrap and must not be placed in a scene.", this);
                Destroy(gameObject);
                return;
            }

            if (m_ContentCatalog == null || m_StringTable == null || m_Economy == null || m_Sounds == null || m_AudioMixer == null)
            {
                Debug.LogError(
                    "[AppRoot] Initialization failed: the ContentCatalog, string table, EconomyConfig, SoundCatalog or Audio Mixer reference on the AppRoot prefab is not assigned. " +
                    "The application is not initialized.", this);
                Destroy(gameObject);
                return;
            }

            DontDestroyOnLoad(gameObject);
            Application.targetFrameRate = k_TargetFrameRate;

            // Application services are created here, in the agreed order, as they are implemented (Section 4).
            var save = new SaveService(Application.persistentDataPath);
            var localization = new LocalizationService(LocalizationTable.Parse(m_StringTable.text));
            var settings = new SettingsService(save, localization, Application.systemLanguage == SystemLanguage.Turkish ? Language.Turkish : Language.English);
            var progression = new ProgressionService(save, m_Economy.InitialGold, m_ContentCatalog.Upgrades);
            m_Services = new AppServices(m_ContentCatalog, localization, settings, progression, new AudioService(gameObject, m_Sounds, m_AudioMixer), new SceneFlow());
            App.Initialize(m_Services);
        }

        private void Start()
        {
            if (m_Services == null)
                return;

            // Not in Awake: the Audio Mixer ignores values set before the first Start.
            m_Services.Settings.VolumesChanged += ApplyVolumes;
            ApplyVolumes();
        }

        // Limited, because the first frame after a scene change counts the whole loading time and would skip the fade.
        private void Update() => m_Services?.Audio.Tick(Mathf.Min(Time.unscaledDeltaTime, 0.1f));

        private void ApplyVolumes()
        {
            for (AudioGroup group = AudioGroup.Master; group <= AudioGroup.Effects; group++)
                m_Services.Audio.SetVolume(group, m_Services.Settings.Volume(group));
        }

        // Every change is saved at once; this is the second chance for a save that failed: on leaving the app, and on
        // returning, when the player may have freed space.
        private void OnApplicationPause(bool paused)
        {
            m_Services?.Progression.SaveIfNeeded();
            m_Services?.Settings.SaveIfNeeded();
        }

        private void OnDestroy()
        {
            App.Shutdown(m_Services);
        }
    }
}
