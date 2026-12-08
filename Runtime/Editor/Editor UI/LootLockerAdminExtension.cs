using System;
using System.Collections.Generic;

#if UNITY_EDITOR && UNITY_2021_3_OR_NEWER && !LOOTLOCKER_DISABLE_EDITOR_EXTENSION
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using LootLocker.Extension.Responses;

namespace LootLocker.Extension
{
    public partial class LootLockerAdminExtension : EditorWindow
    {
        #region State Variables
        private Dictionary<int, LootLocker.Extension.DataTypes.Game> gameData = new Dictionary<int, LootLocker.Extension.DataTypes.Game>();
        private DateTime gameDataRefreshTime;
        private readonly int gameDataCacheExpirationTimeMinutes = 1;
        private VisualElement currentFlow = null;
        private VisualElement previousFlow = null;
        private string mfaKey;
        private int rotateIndex = 0;
        #endregion

        #region Serialized Fields
        [SerializeField]
        private VisualTreeAsset m_VisualTreeAsset = default;
        #endregion

        #region Style Colors
        [Header("Colors")]
        private StyleColor defaultButton;
        #endregion

        #region UI Element References
        // Basic UI elements
        private Label gameName;
        private Label securityWarning;

        // Flows
        private VisualElement activeFlow;
        private VisualElement loginFlow, mfaFlow, gameSelectorFlow, apiKeyFlow, settingsFlow;

        // Menu
        private VisualElement menu;
        private Button menuAPIKeyBtn;
        private Button menuChangeGameBtn;
        private Button menuLogoutBtn;

        // Popup
        private VisualElement popup;
        private Label popupTitle, popupMessage;
        private Button popupBtn;

        // API Key
        private Label newApiKeyCancel;
        private VisualElement newApiKeyWindow;
        private TextField newApiKeyName;
        private VisualElement createApiKeyWindow;
        private Button createNewApiKeyBtn;
        private Button createApiKeyBtn;
        private VisualElement apiKeyList;

        // Login UI
        private TextField emailField, passwordField;
        private Label signupLink, gettingStartedLink, forgotPasswordLink;
        private Button loginBtn;

        // MFA UI
        private TextField codeField;
        private Button signInBtn;

        // Game Selector UI
        private VisualElement gameSelectorList;

        // Loading Icon
        private VisualElement loadingPage;
        private VisualElement loadingIcon;

        // License Countdown UI
        private VisualElement licenseCountdownContainer;
        private Label licenseCountdownLabel;
        private Image licenseCountdownIcon;

        // Settings UI
        private Button settingsBtn;
        private Button settingsBackBtn;
        private TextField gameVersionField;
        private Label gameVersionWarning;
#if UNITY_2022_1_OR_NEWER
        private EnumField logLevelField;
#endif
        // The scope controls are deliberately outside the log-level guard: the extension is
        // supported on 2021.3, and DropdownField and TextField both exist there. EnumField does
        // not, which is why the kind is a DropdownField.
        private DropdownField publisherAccountScopeKindField;
        private TextField publisherAccountScopeIdField;
        private Toggle logErrorsAsWarningsToggle, logInBuildsToggle, allowTokenRefreshToggle;

        // File config UI
        private Button logLevelLockBtn, logErrorsAsWarningsLockBtn, logInBuildsLockBtn, allowTokenRefreshLockBtn;

        // Settings flow: fields that only exist in the extension's own settings view
        private Button menuSettingsBtn;
#if UNITY_2022_1_OR_NEWER
        private EnumField multiUserSessionModeField;
#endif
        private Toggle prettifyJsonToggle, enablePresenceToggle, enablePresenceAutoConnectToggle,
            enablePresenceAutoDisconnectToggle, enablePresenceInEditorToggle;
        private Button multiUserSessionModeLockBtn, prettifyJsonLockBtn, enablePresenceLockBtn,
            enablePresenceAutoConnectLockBtn, enablePresenceAutoDisconnectLockBtn, enablePresenceInEditorLockBtn;
        private Label presenceCostWarning;
        private VisualElement saveToConfigSection;
        private Button saveToConfigBtn;
        private Button manageKeysBtn;

        /// <summary>
        /// Domain key of a game the developer just picked, held until a config file is created for
        /// it. While a file config is active the asset is not written, so without this a game switch
        /// would silently keep the previous game's domain key.
        /// </summary>
        private string pendingDomainKey;

        /// <summary>
        /// What is known about each API key, by key value.
        ///
        /// The rendered buttons carry the same information, but they only exist while the key list is
        /// on screen. The Settings flow can be opened without visiting the API Keys tab and still
        /// needs the game a key belongs to, so the data is kept here as well. Rebuilt from the same
        /// response that renders the list, so it cannot describe a different set of keys.
        ///
        /// Static because Project Settings needs the same lookup for its console link, and it has no
        /// access to this window's instance.
        /// </summary>
        private static readonly Dictionary<string, AdminApiKeyInfo> apiKeyInfoCache = new Dictionary<string, AdminApiKeyInfo>();

        /// <summary>
        /// Looks up what is known about a key, for callers outside this window.
        ///
        /// Returns null when the key is unknown, which is the case before the key list has ever been
        /// rendered in this editor session.
        /// </summary>
        internal static AdminApiKeyInfo FindKeyInfoForConsole(string apiKey)
        {
            if (string.IsNullOrEmpty(apiKey))
            {
                return null;
            }

            return apiKeyInfoCache.TryGetValue(apiKey, out AdminApiKeyInfo cached) ? cached : null;
        }
        #endregion

        #region SDK Tools
        [MenuItem("Window/" + LootLockerConfig.PackageName + "/Tools/Clear Local Player Data", true, 101)]
        public static bool ValidateClearLocalPlayerData()
        {
            return true;
        }

        [MenuItem("Window/" + LootLockerConfig.PackageName + "/Tools/Clear Local Player Data", false, 101)]
        public static void ClearLocalPlayerData()
        {
            if (!EditorUtility.DisplayDialog("Clear Local Player Data", "Are you sure you want to clear all local player data? This action cannot be undone.", "Yes", "No"))
            {
                return;
            }
            LootLockerStateData.ClearAllSavedStates();
        }
        #endregion

        #region Window Management
        [MenuItem("Window/" + LootLockerConfig.PackageName + "/Manage", true, 100)]
        public static bool ValidateRun()
        {
            return LootLockerConfig.current.enableEditorAdminExtension;
        }

        [MenuItem("Window/" + LootLockerConfig.PackageName + "/Manage", false, 100)]
        public static void Run()
        {
            LootLockerAdminExtension wnd = GetWindow<LootLockerAdminExtension>();
            wnd.titleContent = new GUIContent(LootLockerConfig.PackageName);

            if (!string.IsNullOrEmpty(LootLockerEditorData.GetAdminToken()))
            {
                LootLockerConfig.current.adminToken = LootLockerEditorData.GetAdminToken();
                wnd.RefreshUserInformation(() =>
                {
                    if (LootLockerEditorData.GetSelectedGame() != 0)
                    {
                        wnd.SwapFlows(wnd.apiKeyFlow);
                        return;
                    }
                    wnd.SwapFlows(wnd.gameSelectorFlow);
                });
                return;
            }

            wnd.SwapFlows(wnd.loginFlow);
        }

        [InitializeOnLoadMethod]
        public static void LoadFirstTime()
        {
            if (LootLockerEditorData.ShouldAutoShowWindow())
            {
                EditorApplication.delayCall = (EditorApplication.CallbackFunction)Delegate.Combine(
                    EditorApplication.delayCall, 
                    (EditorApplication.CallbackFunction)delegate
                    {
                        LootLockerAdminExtension wnd = GetWindow<LootLockerAdminExtension>();
                        wnd.titleContent = new GUIContent(LootLockerConfig.PackageName);
                        wnd.ShowUtility();
                    });
            }
        }

        public void CreateGUI()
        {
            InitializeUIElements();
            SetupSettingsButton();
            Run();
        }
        #endregion

        #region Flow Management

        void SwapFlows(VisualElement newFlow)
        {
            if (currentFlow == newFlow) return;
            
            activeFlow = newFlow;
            
            if (currentFlow != null)
            {
                currentFlow.style.display = DisplayStyle.None;
                if (currentFlow == apiKeyFlow && apiKeyList != null)
                {
                    apiKeyList.Clear();
                }
            }

            newFlow.style.display = DisplayStyle.Flex;
            
            ConfigureFlowUI(newFlow);
            
            currentFlow = newFlow;
        }

        private void ConfigureFlowUI(VisualElement flow)
        {
            // Hide security warning by default
            if (securityWarning != null) securityWarning.style.display = DisplayStyle.None;

            if (flow == gameSelectorFlow)
            {
                ConfigureGameSelectorFlow();
            }
            else if (flow == apiKeyFlow)
            {
                ConfigureApiKeyFlow();
            }
            else if (flow == settingsFlow)
            {
                ConfigureSettingsFlow();
            }
            else if (flow == loginFlow)
            {
                ConfigureLoginFlow();
            }
            else if (flow == mfaFlow)
            {
                ConfigureMfaFlow();
            }
        }

        private void ConfigureGameSelectorFlow()
        {
            if (licenseCountdownContainer != null) licenseCountdownContainer.style.display = DisplayStyle.None;
            if (gameName != null) gameName.text = "LootLocker";
            if (settingsBtn != null) settingsBtn.style.display = DisplayStyle.None;
            if (emailField != null) emailField.value = "";
            if (passwordField != null) passwordField.value = "";
            SetMenuVisibility(apiKey: false, changeGame: false, logout: true, settings: false);
            if (createApiKeyWindow != null) createApiKeyWindow.style.display = DisplayStyle.None;
            CreateGameButtons();
        }

        private void ConfigureApiKeyFlow()
        {
            if (settingsBtn != null) settingsBtn.style.display = DisplayStyle.Flex;
            if (gameName != null) gameName.text = LootLockerEditorData.GetSelectedGameName();
            UpdateLicenseCountdownUI();
            SetMenuVisibility(apiKey: true, changeGame: true, logout: true, settings: true);
            if (createApiKeyWindow != null) createApiKeyWindow.style.display = DisplayStyle.Flex;

            RefreshAPIKeys();
        }

        private void ConfigureSettingsFlow()
        {
            if (settingsBtn != null) settingsBtn.style.display = DisplayStyle.Flex;
            if (licenseCountdownContainer != null) licenseCountdownContainer.style.display = DisplayStyle.None;
            SetMenuVisibility(apiKey: true, changeGame: true, logout: true, settings: true);
            if (createApiKeyWindow != null) createApiKeyWindow.style.display = DisplayStyle.None;
            LoadSettingsUI();
        }

        private void ConfigureLoginFlow()
        {
            if (licenseCountdownContainer != null) licenseCountdownContainer.style.display = DisplayStyle.None;
            if (settingsBtn != null) settingsBtn.style.display = DisplayStyle.None;
            if (menu != null) menu.style.display = DisplayStyle.None;
            if (createApiKeyWindow != null) createApiKeyWindow.style.display = DisplayStyle.None;
            if (securityWarning != null) securityWarning.style.display = DisplayStyle.Flex;
        }

        private void ConfigureMfaFlow()
        {
            if (settingsBtn != null) settingsBtn.style.display = DisplayStyle.None;
            SetMenuVisibility(apiKey: false, changeGame: false, logout: true, settings: false);
        }
        #endregion
    }
}
#endif
