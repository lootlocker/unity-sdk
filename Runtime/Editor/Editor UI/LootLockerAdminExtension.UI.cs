using UnityEngine;
using UnityEngine.UIElements;
using UnityEditor;

#if UNITY_EDITOR && UNITY_2021_3_OR_NEWER && !LOOTLOCKER_DISABLE_EDITOR_EXTENSION
namespace LootLocker.Extension
{
    public partial class LootLockerAdminExtension : EditorWindow
    {
        private Button reloadButton;

        public void InitializeUIElements()
        {
            // Clear the root to remove all previous UI
            var root = rootVisualElement;
            root.Clear();
            reloadButton = null;
            loadingPage = null;
            loadingIcon = null;

            VisualTreeAsset visualTree = m_VisualTreeAsset;
            if (visualTree == null)
            {
                // Try to load from Assets/LootLockerSDK
                visualTree = EditorGUIUtility.Load("Assets/LootLockerSDK/Runtime/Editor UI/LootLockerAdminExtension.uxml") as VisualTreeAsset;
            }
            if (visualTree == null)
            {
                // Try to load from Assets/LootLocker
                visualTree = EditorGUIUtility.Load("Assets/LootLocker/Runtime/Editor UI/LootLockerAdminExtension.uxml") as VisualTreeAsset;
            }
            if (visualTree == null)
            {
                // Try to load from Packages
                visualTree = EditorGUIUtility.Load("Packages/com.lootlocker.lootlockersdk/Runtime/Editor/Editor UI/LootLockerAdminExtension.uxml") as VisualTreeAsset;
            }
            if (visualTree == null)
            {
                // Find by exact filename in the AssetDatabase — works for any install location
                string[] guids = AssetDatabase.FindAssets("LootLockerAdminExtension t:VisualTreeAsset");
                foreach (string guid in guids)
                {
                    string assetPath = AssetDatabase.GUIDToAssetPath(guid);
                    if (assetPath.EndsWith("/LootLockerAdminExtension.uxml", System.StringComparison.Ordinal))
                    {
                        visualTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(assetPath);
                        if (visualTree != null)
                            break;
                    }
                }
            }
            if (visualTree == null)
            {
                Debug.LogError("LootLockerAdminExtension: Could not find LootLockerAdminExtension.uxml in the AssetDatabase.");
                return;
            }

            VisualElement labelFromUXML = visualTree.Instantiate();

            var styleLength = new StyleLength();
            var current = styleLength.value;
            current.unit = LengthUnit.Percent;
            current.value = 100;
            labelFromUXML.style.height = current;
            root.Add(labelFromUXML);

            CreateSecurityWarning(root);
            InitializeStyleColors();
            InitializeUIReferences(root);
            InitializeEventHandlers();
            InitializeLoadingIcon(root);
            InitializeLicenseCountdownUI(root);
        }

        private void CreateSecurityWarning(VisualElement root)
        {
            securityWarning = new Label("Warning: Do not use on shared or insecure machines, data is stored in EditorPrefs");
            securityWarning.style.color = new StyleColor(Color.yellow);
            securityWarning.style.unityFontStyleAndWeight = FontStyle.Bold;
            securityWarning.style.display = DisplayStyle.None;
            root.Add(securityWarning);
        }

        private void InitializeStyleColors()
        {
            defaultButton.value = new Color(0.345f, 0.345f, 0.345f, 1);
        }

        private void InitializeUIReferences(VisualElement root)
        {
            // Basic UI elements
            gameName = root.Q<Label>("GameName");
            menu = root.Q<VisualElement>("MenuBar");

            // Menu buttons
            menuChangeGameBtn = root.Q<Button>("ChangeGameBtn");
            menuAPIKeyBtn = root.Q<Button>("APIKeyBtn");
            menuLogoutBtn = root.Q<Button>("LogoutBtn");

            // Popup elements
            popup = root.Q<VisualElement>("PopUp");
            popupTitle = root.Q<Label>("popupTitle");
            popupMessage = root.Q<Label>("popupMessage");
            popupBtn = root.Q<Button>("popupCloseBtn");

            // Flow containers
            loginFlow = root.Q<VisualElement>("LoginFlow");
            mfaFlow = root.Q<VisualElement>("MFAFlow");
            gameSelectorFlow = root.Q<VisualElement>("GameSelectorFlow");
            apiKeyFlow = root.Q<VisualElement>("APIKeyFlow");
            settingsFlow = root.Q<VisualElement>("SettingsFlow");

            // Login elements
            emailField = root.Q<TextField>("EmailField");
            passwordField = root.Q<TextField>("PasswordField");
            signupLink = root.Q<Label>("newUserLink");
            gettingStartedLink = root.Q<Label>("gettingStartedLink");
            forgotPasswordLink = root.Q<Label>("forgotPasswordLink");
            loginBtn = root.Q<Button>("LoginBtn");

            // MFA elements
            codeField = root.Q<TextField>("CodeField");
            signInBtn = root.Q<Button>("SignInBtn");

            // Game selector elements
            gameSelectorList = root.Q<VisualElement>("GamesList");

            // API Key elements
            createApiKeyWindow = root.Q<VisualElement>("InfoandCreate");
            apiKeyList = root.Q<VisualElement>("APIKeyList");
            newApiKeyWindow = root.Q<VisualElement>("CreateAPIKeyWindow");
            newApiKeyName = root.Q<TextField>("newApiKeyName");
            newApiKeyCancel = root.Q<Label>("APINewKeyCancel");
            createApiKeyBtn = root.Q<Button>("CreateNewKey");
            createNewApiKeyBtn = root.Q<Button>("CreateKeyBtn");

            // Settings elements
            settingsBtn = root.Q<Button>("SettingsBtn");
            settingsBackBtn = root.Q<Button>("SettingsBackBtn");
            gameVersionField = root.Q<TextField>("GameVersionField");
            gameVersionWarning = root.Q<Label>("GameVersionWarning");
#if UNITY_2022_1_OR_NEWER
            logLevelField = root.Q<EnumField>("LogLevelField");
            publisherAccountScopeKindField = root.Q<EnumField>("PublisherAccountScopeKindField");
#else
            Label logLevelTooltip = new Label("Log Level editing requires Unity 2022.1 or newer.");
            logLevelTooltip.tooltip = "Log Level editing requires Unity 2022.1 or newer.";
            logLevelTooltip.style.color = new StyleColor(Color.yellow);
            settingsFlow.Add(logLevelTooltip);
#endif
            publisherAccountScopeIdField = root.Q<IntegerField>("PublisherAccountScopeIdField");
            publisherAccountScopeLockBtn = root.Q<Button>("PublisherAccountScopeLockBtn");
            logErrorsAsWarningsToggle = root.Q<Toggle>("LogErrorsAsWarningsToggle");
            logInBuildsToggle = root.Q<Toggle>("LogInBuildsToggle");
            allowTokenRefreshToggle = root.Q<Toggle>("AllowTokenRefreshToggle");

            // File config elements
            logLevelLockBtn = root.Q<Button>("LogLevelLockBtn");
            logErrorsAsWarningsLockBtn = root.Q<Button>("LogErrorsAsWarningsLockBtn");
            logInBuildsLockBtn = root.Q<Button>("LogInBuildsLockBtn");
            allowTokenRefreshLockBtn = root.Q<Button>("AllowTokenRefreshLockBtn");

            // Settings flow: menu entry and the fields that only exist here
            menuSettingsBtn = root.Q<Button>("MenuSettingsBtn");
#if UNITY_2022_1_OR_NEWER
            multiUserSessionModeField = root.Q<EnumField>("MultiUserSessionModeField");
#endif
            prettifyJsonToggle = root.Q<Toggle>("PrettifyJsonToggle");
            enablePresenceToggle = root.Q<Toggle>("EnablePresenceToggle");
            enablePresenceAutoConnectToggle = root.Q<Toggle>("EnablePresenceAutoConnectToggle");
            enablePresenceAutoDisconnectToggle = root.Q<Toggle>("EnablePresenceAutoDisconnectToggle");
            enablePresenceInEditorToggle = root.Q<Toggle>("EnablePresenceInEditorToggle");
            multiUserSessionModeLockBtn = root.Q<Button>("MultiUserSessionModeLockBtn");
            prettifyJsonLockBtn = root.Q<Button>("PrettifyJsonLockBtn");
            enablePresenceLockBtn = root.Q<Button>("EnablePresenceLockBtn");
            enablePresenceAutoConnectLockBtn = root.Q<Button>("EnablePresenceAutoConnectLockBtn");
            enablePresenceAutoDisconnectLockBtn = root.Q<Button>("EnablePresenceAutoDisconnectLockBtn");
            enablePresenceInEditorLockBtn = root.Q<Button>("EnablePresenceInEditorLockBtn");
            presenceCostWarning = root.Q<Label>("PresenceCostWarning");
            saveToConfigSection = root.Q<VisualElement>("SaveToConfigSection");
            saveToConfigBtn = root.Q<Button>("SaveToConfigBtn");
            manageKeysBtn = root.Q<Button>("ManageKeysBtn");

            // Log Viewer button
            Button logViewerBtn = root.Q<Button>("LogViewerBtn");
            if (logViewerBtn != null)
                logViewerBtn.clickable.clicked += () => LootLocker.Extension.LootLockerLogViewerWindow.ShowWindow();

            // Set initial display states
            SetInitialDisplayStates();
        }

        private void SetInitialDisplayStates()
        {
            if (menuLogoutBtn != null) menuLogoutBtn.style.display = DisplayStyle.None;
            if (menu != null) menu.style.display = DisplayStyle.None;
            if (loginFlow != null) loginFlow.style.display = DisplayStyle.None;
            if (mfaFlow != null) mfaFlow.style.display = DisplayStyle.None;
            if (gameSelectorFlow != null) gameSelectorFlow.style.display = DisplayStyle.None;
            if (apiKeyFlow != null) apiKeyFlow.style.display = DisplayStyle.None;
            if (settingsFlow != null) settingsFlow.style.display = DisplayStyle.None;
            if (createApiKeyWindow != null) createApiKeyWindow.style.display = DisplayStyle.None;
        }

        private void InitializeEventHandlers()
        {

            // Menu buttons
            if (menuLogoutBtn != null) menuLogoutBtn.clickable.clicked += ConfirmLogout;
            if (menuChangeGameBtn != null) menuChangeGameBtn.clickable.clicked += () => SwapFlows(gameSelectorFlow);
            if (menuAPIKeyBtn != null) menuAPIKeyBtn.clickable.clicked += () => SwapFlows(apiKeyFlow);

            // Popup
            if (popupBtn != null) popupBtn.clickable.clickedWithEventInfo += ClosePopup;

            // Login
            if (passwordField != null) passwordField.RegisterCallback<KeyDownEvent>(OnPasswordKeyDown);
            if (signupLink != null) signupLink.RegisterCallback<MouseDownEvent>(_ => Application.OpenURL("https://lootlocker.com/sign-up"));
            if (forgotPasswordLink != null) forgotPasswordLink.RegisterCallback<MouseDownEvent>(_ => Application.OpenURL("https://console.lootlocker.com/forgot-password"));
            if (gettingStartedLink != null) gettingStartedLink.RegisterCallback<MouseDownEvent>(_ => Application.OpenURL("https://docs.lootlocker.com/"));
            if (loginBtn != null) loginBtn.clickable.clicked += Login;

            // MFA
            if (signInBtn != null) signInBtn.clickable.clickedWithEventInfo += SignIn;

            // API Key creation
            if (newApiKeyCancel != null) newApiKeyCancel.RegisterCallback<MouseDownEvent>(OnNewApiKeyCancelClick);
            if (createApiKeyBtn != null) createApiKeyBtn.clickable.clicked += OnCreateApiKeyClick;
            if (createNewApiKeyBtn != null) createNewApiKeyBtn.clickable.clicked += OnCreateNewApiKeyClick;

            // Settings
            if (settingsBtn != null) settingsBtn.clickable.clicked += OnSettingsClick;
            if (settingsBackBtn != null) settingsBackBtn.clickable.clicked += OnSettingsBackClick;
            if (menuSettingsBtn != null) menuSettingsBtn.clickable.clicked += OnSettingsClick;

            // Settings value change handlers
            InitializeSettingsEventHandlers();
        }

        private void InitializeSettingsEventHandlers()
        {
            if (gameVersionField != null) gameVersionField.RegisterValueChangedCallback(evt => SaveGameVersion(evt.newValue));
#if UNITY_2022_1_OR_NEWER
            if (logLevelField != null) logLevelField.RegisterValueChangedCallback(evt => SaveLogLevel((LootLockerLogger.LogLevel)evt.newValue));
            if (publisherAccountScopeKindField != null) publisherAccountScopeKindField.RegisterValueChangedCallback(evt => SavePublisherAccountScope());
#endif
            if (publisherAccountScopeIdField != null) publisherAccountScopeIdField.RegisterValueChangedCallback(evt => SavePublisherAccountScope());
            if (logErrorsAsWarningsToggle != null) logErrorsAsWarningsToggle.RegisterValueChangedCallback(evt => SaveLogErrorsAsWarnings(evt.newValue));
            if (logInBuildsToggle != null) logInBuildsToggle.RegisterValueChangedCallback(evt => SaveLogInBuilds(evt.newValue));
            if (allowTokenRefreshToggle != null) allowTokenRefreshToggle.RegisterValueChangedCallback(evt => SaveAllowTokenRefresh(evt.newValue));

            // File config controls
#if UNITY_2022_1_OR_NEWER
            if (logLevelLockBtn != null) logLevelLockBtn.clickable.clicked += () =>
                ToggleOverride(LootLockerConfigFields.LogLevel, LootLockerJson.SerializeObject(LootLockerConfig.current.logLevel.ToString()));
#endif
            if (logErrorsAsWarningsLockBtn != null) logErrorsAsWarningsLockBtn.clickable.clicked += () =>
                ToggleOverride(LootLockerConfigFields.LogErrorsAsWarnings, LootLockerConfig.current.logErrorsAsWarnings ? "true" : "false");
            if (logInBuildsLockBtn != null) logInBuildsLockBtn.clickable.clicked += () =>
                ToggleOverride(LootLockerConfigFields.LogInBuilds, LootLockerConfig.current.logInBuilds ? "true" : "false");
            if (allowTokenRefreshLockBtn != null) allowTokenRefreshLockBtn.clickable.clicked += () =>
                ToggleOverride(LootLockerConfigFields.AllowTokenRefresh, LootLockerConfig.current.allowTokenRefresh ? "true" : "false");
            if (publisherAccountScopeLockBtn != null) publisherAccountScopeLockBtn.clickable.clicked += () =>
                ToggleOverride(LootLockerConfigFields.PublisherAccountScope, PublisherAccountScopeJson());

            // Settings flow: fields that only exist in the extension's own settings view
#if UNITY_2022_1_OR_NEWER
            if (multiUserSessionModeField != null) multiUserSessionModeField.RegisterValueChangedCallback(evt =>
                SaveGovernedField(LootLockerConfigFields.MultiUserSessionMode, LootLockerJson.SerializeObject(evt.newValue.ToString())));
#endif
            if (prettifyJsonToggle != null) prettifyJsonToggle.RegisterValueChangedCallback(evt => SavePrettifyJson(evt.newValue));
            if (enablePresenceToggle != null) enablePresenceToggle.RegisterValueChangedCallback(evt => SavePresenceField(LootLockerConfigFields.EnablePresence, evt.newValue));
            if (enablePresenceAutoConnectToggle != null) enablePresenceAutoConnectToggle.RegisterValueChangedCallback(evt => SavePresenceField(LootLockerConfigFields.EnablePresenceAutoConnect, evt.newValue));
            if (enablePresenceAutoDisconnectToggle != null) enablePresenceAutoDisconnectToggle.RegisterValueChangedCallback(evt => SavePresenceField(LootLockerConfigFields.EnablePresenceAutoDisconnectOnFocusChange, evt.newValue));
            if (enablePresenceInEditorToggle != null) enablePresenceInEditorToggle.RegisterValueChangedCallback(evt => SavePresenceField(LootLockerConfigFields.EnablePresenceInEditor, evt.newValue));

            if (multiUserSessionModeLockBtn != null) multiUserSessionModeLockBtn.clickable.clicked += () =>
                ToggleOverride(LootLockerConfigFields.MultiUserSessionMode, LootLockerJson.SerializeObject(LootLockerConfig.current.multiUserSessionMode.ToString()));
            if (prettifyJsonLockBtn != null) prettifyJsonLockBtn.clickable.clicked += () =>
                ToggleOverride(LootLockerConfigFields.PrettifyJson, LootLockerConfig.current.prettifyJson ? "true" : "false");
            if (enablePresenceLockBtn != null) enablePresenceLockBtn.clickable.clicked += () =>
                ToggleOverride(LootLockerConfigFields.EnablePresence, LootLockerConfig.current.enablePresence ? "true" : "false");
            if (enablePresenceAutoConnectLockBtn != null) enablePresenceAutoConnectLockBtn.clickable.clicked += () =>
                ToggleOverride(LootLockerConfigFields.EnablePresenceAutoConnect, LootLockerConfig.current.enablePresenceAutoConnect ? "true" : "false");
            if (enablePresenceAutoDisconnectLockBtn != null) enablePresenceAutoDisconnectLockBtn.clickable.clicked += () =>
                ToggleOverride(LootLockerConfigFields.EnablePresenceAutoDisconnectOnFocusChange, LootLockerConfig.current.enablePresenceAutoDisconnectOnFocusChange ? "true" : "false");
            if (enablePresenceInEditorLockBtn != null) enablePresenceInEditorLockBtn.clickable.clicked += () =>
                ToggleOverride(LootLockerConfigFields.EnablePresenceInEditor, LootLockerConfig.current.enablePresenceInEditor ? "true" : "false");

            if (saveToConfigBtn != null) saveToConfigBtn.clickable.clicked += OnSaveToConfigClick;
            if (manageKeysBtn != null) manageKeysBtn.clickable.clicked += OnManageKeysClick;
        }

        private void InitializeLoadingIcon(VisualElement root)
        {
            loadingPage = root.Q<VisualElement>("LoadingBackground");
            if (loadingPage != null) loadingPage.style.display = DisplayStyle.Flex;
            currentFlow = loadingPage;

            if (loadingPage != null)
            {
                reloadButton = new Button(() => CreateGUI()) { text = "Reload", tooltip = "Reload UI" };
                reloadButton.style.position = Position.Absolute;
                reloadButton.style.top = 8;
                reloadButton.style.right = 8;
                reloadButton.style.display = DisplayStyle.Flex;
                loadingPage.Add(reloadButton);
            }

            loadingIcon = root.Q<VisualElement>("LoadingIcon");
            if (loadingIcon != null)
            {
                loadingIcon.schedule.Execute(() =>
                {
                    if (rotateIndex >= 360) rotateIndex = 0;
                    rotateIndex += 1;
                    EditorApplication.update += OnEditorUpdate;
                    loadingIcon.style.rotate = new StyleRotate(new Rotate(new Angle(rotateIndex, AngleUnit.Degree)));
                    EditorApplication.update -= OnEditorUpdate;
                }).Every(16); // 60 FPS
            }
        }

        private void InitializeLicenseCountdownUI(VisualElement root)
        {
            licenseCountdownContainer = root.Q<VisualElement>("LicenseCountdownContainer");
            licenseCountdownLabel = root.Q<Label>("LicenseCountdownLabel");
            licenseCountdownIcon = root.Q<Image>("LicenseCountdownIcon");
            if (licenseCountdownContainer != null) licenseCountdownContainer.style.display = DisplayStyle.None;
        }

        public void SetupSettingsButton()
        {
            if (settingsBtn != null)
            {
                var settingsIcon = EditorGUIUtility.IconContent("SettingsIcon");
                if (settingsIcon?.image != null)
                {
                    settingsBtn.style.backgroundImage = new StyleBackground(settingsIcon.image as Texture2D);
                }
            }
        }        // Helper for menu visibility
        public void SetMenuVisibility(bool apiKey, bool changeGame, bool logout, bool settings = false)
        {
            if (menu != null) menu.style.display = DisplayStyle.Flex;
            if (menuAPIKeyBtn != null) menuAPIKeyBtn.style.display = apiKey ? DisplayStyle.Flex : DisplayStyle.None;
            if (menuChangeGameBtn != null) menuChangeGameBtn.style.display = changeGame ? DisplayStyle.Flex : DisplayStyle.None;
            if (menuLogoutBtn != null) menuLogoutBtn.style.display = logout ? DisplayStyle.Flex : DisplayStyle.None;
            if (menuSettingsBtn != null) menuSettingsBtn.style.display = settings ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
#endif
