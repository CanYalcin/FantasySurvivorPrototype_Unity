using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Runtime
{
    /// <summary>
    /// The Menu scene's composition root (TECHNICAL_DESIGN.md, Sections 4 and 11).
    /// </summary>
    /// <remarks>
    /// Reads the application context from <see cref="App.Services"/> in <c>Awake</c> and wires the scene:
    /// it passes services and the specific <see cref="Game.Core.ContentCatalog"/> definitions each object needs.
    /// It also routes the back action. Other scene objects never access <see cref="App"/> themselves.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class MenuRoot : MonoBehaviour
    {
        [SerializeField]
        private GameObject m_MainMenu;

        [SerializeField]
        private StageSelectionScreen m_StageSelection;

        [SerializeField]
        private UpgradesScreen m_Upgrades;

        [SerializeField]
        private SettingsScreen m_Settings;

        private ScreenNavigator m_Navigator;

        private void Awake()
        {
            // Fails fast with App's error message if the application bootstrap did not complete.
            AppServices services = App.Services;

            if (m_MainMenu == null || m_StageSelection == null || m_Upgrades == null || m_Settings == null)
            {
                Debug.LogError("[MenuRoot] A screen reference is not assigned.", this);
                enabled = false;
                return;
            }

            foreach (LocalizedText text in GetComponentsInChildren<LocalizedText>(true))
                text.Initialize(services.Localization);

            SceneFlow flow = services.SceneFlow;
            m_StageSelection.gameObject.SetActive(false);
            m_StageSelection.Initialize(services.ContentCatalog.Stages, services.Progression, services.Localization, flow.StartRun);
            m_Upgrades.gameObject.SetActive(false);
            m_Upgrades.Initialize(services.Progression, services.Localization);
            m_Settings.gameObject.SetActive(false);
            m_Settings.Initialize(services.Settings, services.Localization, Back, services.Audio);
            AudioService audio = services.Audio;
            audio.PlayMusic(audio.Sounds.MenuMusic);
            m_Upgrades.Bought += () => audio.Play(audio.Sounds.Purchase);
            ButtonSounds.Attach(gameObject, audio, m_Upgrades.BuyButton);
            m_Navigator = new ScreenNavigator(m_MainMenu);
            if (flow.OpensStageSelection)
                OpenStageSelection();
        }

        /// <summary>Called by the Main Menu's Play button.</summary>
        public void OpenStageSelection()
        {
            m_StageSelection.ClearSelection();
            m_Navigator.Open(m_StageSelection.gameObject);
        }

        /// <summary>Called by Stage Selection's Upgrades button; coming back keeps the selected stage.</summary>
        public void OpenUpgrades() => m_Navigator.Open(m_Upgrades.gameObject);

        /// <summary>Called by the Main Menu's Settings button.</summary>
        public void OpenSettings() => m_Navigator.Open(m_Settings.gameObject);

        /// <summary>Called by a screen's back button and the back action.</summary>
        public void Back()
        {
            if (!m_Navigator.Back())
                SendToBackground();
        }

        private void Update()
        {
            // The Android back action arrives as Escape.
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                Back();
        }

        // What Android users expect of back on an app's first screen. Nothing happens in the Editor.
        private static void SendToBackground()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                activity.Call<bool>("moveTaskToBack", true);
#endif
        }
    }
}
