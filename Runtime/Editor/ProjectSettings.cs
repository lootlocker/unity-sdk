#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using LootLocker.Requests;

namespace LootLocker.Admin
{
    public class ProjectSettings : SettingsProvider
    {
        private static LootLockerConfig gameSettings;
        private SerializedObject m_CustomSettings;

        public delegate void SendAttributionDelegate();
        public static event SendAttributionDelegate APIKeyEnteredEvent;

        public static bool logSettingsFoldout = true;
        public static bool presenceSettingsFoldout = true;

        internal static SerializedObject GetSerializedSettings()
        {
            if (gameSettings == null)
            {
                gameSettings = LootLockerConfig.Get();
            }
            return new SerializedObject(gameSettings);
        }
        
        public ProjectSettings(string path, SettingsScope scopes, IEnumerable<string> keywords = null) : base(path, scopes, keywords)
        {
        }

        public override void OnActivate(string searchContext, VisualElement rootElement)
        {
            gameSettings = LootLockerConfig.Get();
            LootLockerConfig.RefreshFileConfigState(force: true);
            LootLockerConfigEditorWriter.InvalidateDiscovery();

            // This function is called when the user clicks on the MyCustom element in the Settings window.
            m_CustomSettings = GetSerializedSettings();

        }

        public override void OnGUI(string searchContext)
        {
            gameSettings = LootLockerConfig.Get();
            LootLockerConfig.RefreshFileConfigState();

            m_CustomSettings.Update();

            // For Unity Attribution
            if (string.IsNullOrEmpty(gameSettings.apiKey) == false && gameSettings.apiKey.Length > 20)
            {
                if (EditorPrefs.GetBool("attributionChecked") == false)
                {
                    EditorPrefs.SetBool("attributionChecked", true);
                    APIKeyEnteredEvent?.Invoke();
                }
            }

            if (gameSettings == null)
            {
                gameSettings = LootLockerConfig.Get();
            }
            using (new GUILayout.HorizontalScope())
            {
                GUILayout.Space(6f);

                using (new GUILayout.VerticalScope())
                {
                    DrawGameSettings();
                }
            }
            m_CustomSettings.ApplyModifiedProperties();
        }

        private void DrawGameSettings()
        {
#pragma warning disable 0162
            if (LootLockerConfig.PackageName != "LootLocker")
            {
                EditorGUILayout.HelpBox(LootLockerConfig.PackageName + " SDK is powered by LootLocker. Settings here configure the underlying LootLocker integration.", MessageType.Info);
                EditorGUILayout.Space();
            }
#pragma warning restore 0162

            DrawFileConfigSection();

            if (LootLockerConfig.IsFileConfigActive)
            {
                EditorGUILayout.HelpBox("Settings are controlled by the external config file. Click the closed padlock next to a setting to override it for this machine only, or edit the config file to change it for everyone.", MessageType.Warning);
                EditorGUILayout.Space();
            }

            DrawValidation();

            DrawOverridableField("apiKey", "API Key", LootLockerConfigFields.ApiKey,
                () => gameSettings.apiKey = m_CustomSettings.FindProperty("apiKey").stringValue,
                allowOverride: false);

            var content = new GUIContent();
            content.text = "API key can be found in `Settings > API Keys` in the Web Console: https://console.lootlocker.com/settings/api-keys";
            EditorGUILayout.HelpBox(content, false);
            EditorGUILayout.Space();

            DrawOverridableField("domainKey", "Domain Key", LootLockerConfigFields.DomainKey, () =>
            {
                gameSettings.domainKey = m_CustomSettings.FindProperty("domainKey").stringValue;

                string domainkey = m_CustomSettings.FindProperty("domainKey").stringValue;

                string pattern = @"(?<=https://)\w+(?=\.api\.lootlocker\.io/)";
                Regex regex = new Regex(pattern);
                Match match = regex.Match(domainkey);

                if (match.Success)
                {
                    string regexKey = match.Value;
                    LootLockerLogger.Log("You accidentally used the domain url instead of the domain key,\nWe took the domain key from the url.: " + regexKey, LootLockerLogger.LogLevel.Info);
                    gameSettings.domainKey = regexKey;
                    m_CustomSettings.FindProperty("domainKey").stringValue = regexKey;
                }
                else
                {
                    gameSettings.domainKey = domainkey;
                    m_CustomSettings.FindProperty("domainKey").stringValue = domainkey;
                }
            }, allowOverride: false);
            var domainContent = new GUIContent();
            domainContent.text = "Domain key can be found in `Settings > API Keys` in the Web Console: https://console.lootlocker.com/settings/api-keys";
            EditorGUILayout.HelpBox(domainContent, false);
            EditorGUILayout.Space();

            // Game version is never governed by a file config, so it has no override affordance.
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.PropertyField(m_CustomSettings.FindProperty("game_version"), new GUIContent("Game Version"));
            if (EditorGUI.EndChangeCheck())
            {
                gameSettings.game_version = m_CustomSettings.FindProperty("game_version").stringValue;
            }
            EditorGUILayout.Space();

            if (!IsSemverString(m_CustomSettings.FindProperty("game_version").stringValue))
            {
                EditorGUILayout.HelpBox(
                    "Game version needs to follow a numeric Semantic Versioning pattern: X.Y.Z.B with the sections denoting MAJOR.MINOR.PATCH.BUILD and the last two being optional. Read more at https://docs.lootlocker.com/the-basics/core-concepts/glossary#game-version",
                    MessageType.Warning, false);
            }

            // The scope is not overridable locally: it decides which login page a remote session
            // QR code points at, so a per-machine override would make a build behave differently
            // from what is committed - the same trap the API and domain keys are protected from.
            // The two primitives are drawn as one row so the pair reads as a single setting.
            DrawPublisherAccountScope();
            EditorGUILayout.HelpBox(
                "Which login remote sessions are meant to use. Leave the kind as Not Set to name no login: any login may complete the session and the redirect stays on /connect, which is the behaviour every game had before publisher accounts existed.",
                MessageType.Info, false);
            EditorGUILayout.Space();

            DrawOverridableField("allowTokenRefresh", "Allow Token Refresh", LootLockerConfigFields.AllowTokenRefresh,
                () => gameSettings.allowTokenRefresh = m_CustomSettings.FindProperty("allowTokenRefresh").boolValue);
            EditorGUILayout.Space();

            DrawOverridableField("multiUserSessionMode", "Multi User Session Mode", LootLockerConfigFields.MultiUserSessionMode,
                () => gameSettings.multiUserSessionMode = (LootLockerMultiUserSessionMode)m_CustomSettings.FindProperty("multiUserSessionMode").enumValueIndex);
            EditorGUILayout.Space();

            DrawLogSettings();

            DrawPresenceSettings();
        }

        #region File config selection

        private const string NoneOption = "(None — use Project Settings)";

        private static GUIContent _lockedIcon;
        private static GUIContent _unlockedIcon;

        /// <summary>
        /// Builds a label for a setting, appending a marker when the current value came from the
        /// local override file (excluded from version control).
        ///
        /// Without this marker a developer cannot tell a shared value from one they changed
        /// locally, which is exactly the confusion the override file would otherwise introduce.
        /// </summary>
        private static GUIContent Label(string text, string fieldName)
        {
            if (!LootLockerConfig.IsLocallyOverridden(fieldName))
            {
                return new GUIContent(text);
            }

            return new GUIContent($"{text} (local override)",
                "This value comes from the local override file (excluded from version control), not from the shared config. Click the open padlock to reset it.");
        }

        /// <summary>
        /// Draws one setting together with its local override affordance.
        ///
        /// The control is editable when the value is not governed by a file config, or when the
        /// developer has explicitly overridden it. Editing an overridden field writes straight
        /// through to the local override file, so what is on screen is always what is in effect.
        /// </summary>
        /// <param name="propertyName">Serialized property name on the config asset.</param>
        /// <param name="label">Label text.</param>
        /// <param name="fieldName">JSON field name, see <see cref="LootLockerConfigFields"/>.</param>
        /// <param name="onChanged">Applies the edited value to the live config.</param>
        /// <param name="allowOverride">
        /// Whether this setting may be overridden locally. False for the API and domain keys: they
        /// identify which game the project talks to, so a silent per-machine override is a
        /// debugging trap rather than a convenience - the settings would say one game and the
        /// build would talk to another. Changing them is a deliberate act, done in the shared
        /// config or in Project Settings.
        /// </param>
        private void DrawOverridableField(string propertyName, string label, string fieldName, Action onChanged, bool allowOverride = true)
        {
            bool overridden = allowOverride && LootLockerConfigEditorWriter.IsOverridden(fieldName);
            bool locked = LootLockerConfigEditorWriter.IsGoverned(fieldName);

            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(locked))
                {
                    EditorGUI.BeginChangeCheck();
                    EditorGUILayout.PropertyField(m_CustomSettings.FindProperty(propertyName), Label(label, fieldName));
                    if (EditorGUI.EndChangeCheck())
                    {
                        onChanged?.Invoke();

                        // The effective configuration just changed, so any validation result on
                        // screen describes the previous key and is now misleading. This matters
                        // most for the API and domain keys, which have no override toggle and so
                        // would otherwise never invalidate a result.
                        LootLockerConfigEditorWriter.ClearValidation();

                        // An overridden field is written straight back to the override file, so the
                        // value survives a domain reload and stays in effect for this machine only.
                        if (overridden)
                        {
                            LootLockerConfigEditorWriter.PersistOverride(fieldName, SerializePropertyValue(m_CustomSettings.FindProperty(propertyName)));
                        }
                        else
                        {
                            // The developer just authored this value. Record it in the snapshot, or
                            // the next reload would write the old value back over it.
                            LootLockerConfigFileLayering.CommitAuthoredValue(fieldName);
                        }
                    }
                }

                // Shown when a shared config governs the field (so it can be overridden) and when the
                // field is already overridden (so the override can be reset). Without the second
                // case, an override whose shared config has since disappeared would show
                // "(local override)" with no way to clear it.
                if (allowOverride && (LootLockerConfig.IsFileConfigActive || overridden))
                {
                    if (GUILayout.Button(LockToggleContent(overridden), GUILayout.Width(24), GUILayout.Height(EditorGUIUtility.singleLineHeight)))
                    {
                        if (overridden)
                        {
                            LootLockerConfigEditorWriter.ResetOverride(fieldName);
                        }
                        else
                        {
                            LootLockerConfigEditorWriter.OverrideField(fieldName, SerializePropertyValue(m_CustomSettings.FindProperty(propertyName)));
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Content for the per-field local override toggle.
        ///
        /// The padlock shows the state rather than the action - closed while the shared value is
        /// in effect, open once this machine has its own value - so a single compact button both
        /// explains why a field is read-only and toggles it. Text buttons were used before but
        /// they cost 56-70px on every governed setting, which is a lot of width for a rarely used
        /// affordance.
        /// </summary>
        private static GUIContent LockToggleContent(bool overridden)
        {
            if (overridden)
            {
                if (_unlockedIcon == null)
                {
                    _unlockedIcon = BuildIconContent("LockIcon", "Reset", "Reset to the shared value");
                }

                return _unlockedIcon;
            }

            if (_lockedIcon == null)
            {
                _lockedIcon = BuildIconContent("LockIcon-On", "Override", "Override this setting for this machine only");
            }

            return _lockedIcon;
        }

        /// <summary>
        /// Resolves a built-in editor icon, falling back to text when the icon is unavailable so
        /// the control never renders as an empty button.
        /// </summary>
        private static GUIContent BuildIconContent(string iconName, string fallbackText, string tooltip)
        {
            GUIContent icon = EditorGUIUtility.IconContent(iconName);
            if (icon == null || icon.image == null)
            {
                return new GUIContent(fallbackText, tooltip);
            }

            return new GUIContent(icon.image, tooltip);
        }

        /// <summary>
        /// Draws the publisher account scope as one row over its two serialized primitives.
        ///
        /// Not drawn through <see cref="DrawOverridableField"/> because the asset stores the pair as
        /// two fields rather than one property, and because the scope is deliberately not locally
        /// overridable - there is no padlock to offer.
        /// </summary>
        private void DrawPublisherAccountScope()
        {
            bool locked = LootLockerConfigEditorWriter.IsGoverned(LootLockerConfigFields.PublisherAccountScope);

            using (new EditorGUI.DisabledScope(locked))
            {
                EditorGUI.BeginChangeCheck();

                EditorGUILayout.PropertyField(m_CustomSettings.FindProperty("publisher_account_scope_kind"),
                    new GUIContent("Publisher Account Scope"));

                // The id is only meaningful for a franchise login, and the backend refuses a scope
                // on any other login, so it is only editable when the kind is franchise.
                var kindProperty = m_CustomSettings.FindProperty("publisher_account_scope_kind");
                bool isFranchise = kindProperty != null
                    && kindProperty.enumValueIndex == (int)LootLockerPublisherAccountScopeKind.franchise;

                using (new EditorGUI.DisabledScope(!isFranchise))
                {
                    EditorGUILayout.PropertyField(m_CustomSettings.FindProperty("publisher_account_scope_id"),
                        new GUIContent("Franchise Scope Id"));
                }

                if (EditorGUI.EndChangeCheck())
                {
                    gameSettings.publisher_account_scope = ReadPublisherAccountScope();
                    LootLockerConfigEditorWriter.ClearValidation();
                    LootLockerConfigFileLayering.CommitAuthoredValue(LootLockerConfigFields.PublisherAccountScope);
                }
            }
        }

        /// <summary>
        /// Reads the publisher account scope back out of the serialized properties.
        ///
        /// The asset stores the pair as two primitives, because Unity cannot serialize the scope
        /// type itself. Reading them here keeps the mapping in one place rather than duplicating it
        /// at the call site.
        ///
        /// The result is normalised, so switching the kind to publisher clears the id rather than
        /// leaving a franchise id behind for the lease serializer to send.
        /// </summary>
        private LootLockerPublisherAccountScope ReadPublisherAccountScope()
        {
            SerializedProperty kind = m_CustomSettings.FindProperty("publisher_account_scope_kind");
            SerializedProperty scopeId = m_CustomSettings.FindProperty("publisher_account_scope_id");

            return new LootLockerPublisherAccountScope
            {
                kind = kind != null
                    ? (LootLockerPublisherAccountScopeKind)kind.enumValueIndex
                    : LootLockerPublisherAccountScopeKind.not_set,
                scope_id = scopeId != null ? scopeId.longValue : 0,
            }.Normalized();
        }

        /// <summary>
        /// Renders a serialized property as JSON text for the override file.
        /// </summary>
        private static string SerializePropertyValue(SerializedProperty property)
        {
            switch (property.propertyType)
            {
                case SerializedPropertyType.Boolean:
                    return property.boolValue ? "true" : "false";
                case SerializedPropertyType.Enum:
                    // Enums are written by name: the file is meant to be readable and hand-editable.
                    return LootLockerJson.SerializeObject(property.enumNames[property.enumValueIndex]);
                case SerializedPropertyType.Integer:
                    return property.intValue.ToString(System.Globalization.CultureInfo.InvariantCulture);
                case SerializedPropertyType.Float:
                    return property.floatValue.ToString(System.Globalization.CultureInfo.InvariantCulture);
                default:
                    return LootLockerJson.SerializeObject(property.stringValue);
            }
        }

        /// <summary>
        /// Draws the config file selection and refresh controls.
        ///
        /// Nothing is drawn when there are no config files: a project without file configs should
        /// look exactly like one that never had any. The same applies when there is exactly one
        /// config and it is the one in effect - there is nothing to choose and nothing to report,
        /// so the row would be pure noise.
        /// </summary>
        private void DrawFileConfigSection()
        {
            List<LootLockerConfigFileResolution.FileConfigDescriptor> discovered = LootLockerConfigEditorWriter.DiscoveredConfigs;

            // Drawn before the early returns below. Those returns exist to keep the selection UI
            // quiet when there is nothing to choose, but the console link is not part of that UI: a
            // project with no config files is exactly the one that needs it.
            DrawConsoleConfigLink();

            if (discovered.Count == 0)
            {
                return;
            }

            string selectedId = gameSettings.selectedFileConfigId;
            bool selectionMissing = !string.IsNullOrEmpty(selectedId) && !discovered.Exists(d => d.Id == selectedId);

            // A dropdown is only needed when there is a real choice to make. That is the case when
            // several configs exist, when the selection is stale, or when the user explicitly
            // opted out ("") while configs are available - otherwise they could never opt back in.
            bool needsChoice = discovered.Count > 1 || selectionMissing || selectedId == "";

            if (!needsChoice)
            {
                // Exactly one config, and it is the one in effect. Nothing to show.
                return;
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("Config File", GUILayout.Width(EditorGUIUtility.labelWidth));

                // A Popup cannot disable individual entries, so use a menu: invalid configs
                // are shown greyed out and unclickable rather than selectable-but-broken.
                if (EditorGUILayout.DropdownButton(new GUIContent(DescribeSelection(selectedId, discovered)), FocusType.Keyboard))
                {
                    ShowFileConfigMenu(selectedId, discovered);
                }

                if (GUILayout.Button("Refresh", GUILayout.Width(70)))
                {
                    LootLockerConfigEditorWriter.ClearValidation();
                    LootLockerConfigEditorWriter.InvalidateDiscovery();
                    LootLockerConfig.RefreshFileConfigState(force: true);
                }
            }

            if (selectionMissing)
            {
                EditorGUILayout.HelpBox(
                    $"The selected config '{selectedId}' is no longer available, so the settings stored in the config asset are being used. Select another config or (None) to clear this.",
                    MessageType.Warning);
            }

            EditorGUILayout.Space();
        }

        /// <summary>
        /// Offers a way to get config files from the console.
        ///
        /// This window can only select and override the configs that already exist. Creating one is a
        /// console action, so the link goes there rather than leaving the developer to work out where
        /// config files come from.
        ///
        /// Shown whether or not a config file is in effect. The developer who has none yet is the one
        /// who most needs it, and hiding it until a config exists would only offer the link to people
        /// who no longer need it.
        ///
        /// The game id is embedded when it can be resolved, because a developer can have one game open
        /// in the console and another in Unity, and an unqualified link resolves to whichever the
        /// console last had selected. The game-agnostic route is the fallback for when it cannot be
        /// resolved, where the console's own resolution is better than a guess.
        /// </summary>
        private void DrawConsoleConfigLink()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(EditorGUIUtility.labelWidth);

                if (GUILayout.Button("Manage config files in the console", GUILayout.Width(240)))
                {
                    Application.OpenURL(BuildConsoleUrl("settings/sdk"));
                }
            }
        }

        /// <summary>
        /// Builds a console URL, embedding the game id when it is known.
        /// </summary>
        private static string BuildConsoleUrl(string path)
        {
            const string consoleBaseUrl = "https://console.lootlocker.com";

            int gameId = ResolveConsoleGameId();
            return gameId > 0
                ? $"{consoleBaseUrl}/{gameId}/{path}"
                : $"{consoleBaseUrl}/{path}";
        }

        /// <summary>
        /// The game id the console uses in its URLs, from data already in memory.
        ///
        /// The key in effect is preferred because its own game id is authoritative. The selected game
        /// is the fallback, using its development id, which is the id the console routes on.
        ///
        /// Guarded because the admin extension - and the key cache it owns - is compiled only for
        /// 2021.3+ and only when the extension is not disabled, while this file compiles for every
        /// editor. Without the guard, defining LOOTLOCKER_DISABLE_EDITOR_EXTENSION or using an older
        /// supported Unity version would fail to compile here.
        /// </summary>
        private static int ResolveConsoleGameId()
        {
#if UNITY_2021_3_OR_NEWER && !LOOTLOCKER_DISABLE_EDITOR_EXTENSION
            string apiKey = LootLockerConfig.current != null ? LootLockerConfig.current.apiKey : null;
            if (!string.IsNullOrEmpty(apiKey))
            {
                LootLocker.Extension.Responses.AdminApiKeyInfo keyInfo = LootLocker.Extension.LootLockerAdminExtension.FindKeyInfoForConsole(apiKey);
                if (keyInfo != null && keyInfo.game_id > 0)
                {
                    return keyInfo.game_id;
                }
            }
#endif

            return 0;
        }

        /// <summary>
        /// Builds the dropdown menu. Invalid entries are added disabled, with the reason appended,
        /// so a broken file is visible but cannot be selected.
        /// </summary>
        private void ShowFileConfigMenu(string selectedId, List<LootLockerConfigFileResolution.FileConfigDescriptor> discovered)
        {
            var menu = new GenericMenu();

            // null means auto-detect, "" means explicitly none. They are different states and must
            // not share a checkmark: comparing both against "" made None look selected whenever
            // Default was.
            menu.AddItem(new GUIContent(NoneOption), selectedId == "",
                () => LootLockerConfigEditorWriter.SelectConfig(""));

            foreach (LootLockerConfigFileResolution.FileConfigDescriptor descriptor in discovered)
            {
                bool isValid = descriptor.State == LootLockerConfigFileResolution.FileConfigState.Valid;
                string label = DescribeId(descriptor.Id);
                if (!isValid)
                {
                    label += $" — {descriptor.Reason}";
                }

                var content = new GUIContent(label);
                bool isSelected = descriptor.Id == selectedId;

                if (isValid)
                {
                    string id = descriptor.Id;
                    menu.AddItem(content, isSelected, () => LootLockerConfigEditorWriter.SelectConfig(id));
                }
                else
                {
                    menu.AddDisabledItem(content, isSelected);
                }
            }

            // A selection that is no longer on disk must be visible, not silently dropped.
            if (!string.IsNullOrEmpty(selectedId) && !discovered.Exists(d => d.Id == selectedId))
            {
                menu.AddDisabledItem(new GUIContent($"Missing: {selectedId}"), true);
            }

            menu.ShowAsContext();
        }

        private static string DescribeSelection(string selectedId, List<LootLockerConfigFileResolution.FileConfigDescriptor> discovered)
        {
            // Only "" is explicit none. null means auto-detect, which may well have resolved to the
            // legacy file - showing "(None)" there would misdescribe what is in effect.
            if (selectedId == "")
            {
                return NoneOption;
            }

            if (selectedId == null)
            {
                // Auto-detect. Report what it actually resolved to, so the label matches the
                // settings below it.
                string resolved = LootLockerConfig.GetResolvedFileConfigId();
                return string.IsNullOrEmpty(resolved)
                    ? "Auto-detect (no config file)"
                    : $"Auto-detect ({DescribeId(resolved)})";
            }

            foreach (LootLockerConfigFileResolution.FileConfigDescriptor descriptor in discovered)
            {
                if (descriptor.Id == selectedId)
                {
                    return DescribeId(descriptor.Id);
                }
            }

            return $"Missing: {selectedId}";
        }

        private static string DescribeId(string id)
        {
            return string.IsNullOrEmpty(id) ? "Default (LootLockerConfig.bytes)" : id;
        }

        #endregion

        private static bool IsSemverString(string str)
        {
            return Regex.IsMatch(str,
                @"^(0|[1-9]\d*)\.(0|[1-9]\d*)(?:\.(0|[1-9]\d*))?(?:\.(0|[1-9]\d*))?$");
        }

        #region Validation

        /// <summary>
        /// Draws the "Validate" affordance, which proves the currently effective API key works and
        /// shows which game it belongs to.
        ///
        /// This validates whatever is currently applied (LootLockerConfig.current.apiKey), not an
        /// arbitrary unselected config, so it is independent of file config selection.
        /// </summary>
        private void DrawValidation()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("Connection", GUILayout.Width(EditorGUIUtility.labelWidth));

                using (new EditorGUI.DisabledScope(LootLockerConfigEditorWriter.ValidationInProgress || string.IsNullOrEmpty(gameSettings?.apiKey)))
                {
                    if (GUILayout.Button(LootLockerConfigEditorWriter.ValidationInProgress ? "Validating..." : "Validate", GUILayout.Width(90)))
                    {
                        LootLockerConfigEditorWriter.ValidateCurrentConfig();
                    }
                }
            }

            DrawValidationResult();
            EditorGUILayout.Space();
        }

        /// <summary>
        /// Draws the outcome of the last validation on its own line, indented to line up with the
        /// controls above it.
        /// </summary>
        private static void DrawValidationResult()
        {
            LootLockerConfigValidationResult? validationResult = LootLockerConfigEditorWriter.ValidationResult;
            if (!validationResult.HasValue)
            {
                return;
            }

            LootLockerConfigValidationResult result = validationResult.Value;
            string text;
            switch (result.Outcome)
            {
                case LootLockerConfigValidationOutcome.Success:
                    text = $"\u2713 {result.GameName} (title {result.TitleId}, env {result.EnvironmentId})";
                    break;
                case LootLockerConfigValidationOutcome.KeyRejected:
                    text = $"\u2717 {result.Message}";
                    break;
                case LootLockerConfigValidationOutcome.Unreachable:
                    text = $"! {result.Message}";
                    break;
                case LootLockerConfigValidationOutcome.EmptyResponse:
                    text = $"! {result.Message}";
                    break;
                default:
                    text = result.Message;
                    break;
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(EditorGUIUtility.labelWidth);
                EditorGUILayout.LabelField(text, EditorStyles.miniLabel);
            }
        }

        #endregion

        private void DrawLogSettings()
        {
#if UNITY_2019_3_OR_NEWER
            logSettingsFoldout = EditorGUILayout.Foldout(logSettingsFoldout, "Log Settings", true, EditorStyles.foldoutHeader);
#else
            logSettingsFoldout = EditorGUILayout.Foldout(logSettingsFoldout, "Log Settings", true, EditorStyles.foldout);
#endif
            if (!logSettingsFoldout) return;
            EditorGUILayout.Space();

            DrawOverridableField("logLevel", "Log Level", LootLockerConfigFields.LogLevel,
                () => gameSettings.logLevel = (LootLockerLogger.LogLevel)m_CustomSettings.FindProperty("logLevel").enumValueIndex);
            EditorGUILayout.Space();

            DrawOverridableField("logErrorsAsWarnings", "Log Errors As Warnings", LootLockerConfigFields.LogErrorsAsWarnings,
                () => gameSettings.logErrorsAsWarnings = m_CustomSettings.FindProperty("logErrorsAsWarnings").boolValue);
            EditorGUILayout.Space();

            DrawOverridableField("logInBuilds", "Log In Builds", LootLockerConfigFields.LogInBuilds,
                () => gameSettings.logInBuilds = m_CustomSettings.FindProperty("logInBuilds").boolValue);
            EditorGUILayout.Space();

            DrawOverridableField("prettifyJson", "Log JSON Formatted", LootLockerConfigFields.PrettifyJson,
                () => gameSettings.prettifyJson = m_CustomSettings.FindProperty("prettifyJson").boolValue);

            EditorGUILayout.Space();
        }

        private void DrawPresenceSettings()
        {
#if UNITY_2019_3_OR_NEWER
            presenceSettingsFoldout = EditorGUILayout.Foldout(presenceSettingsFoldout, "Presence Settings", true, EditorStyles.foldoutHeader);
#else
            presenceSettingsFoldout = EditorGUILayout.Foldout(presenceSettingsFoldout, "Presence Settings", true, EditorStyles.foldout);
#endif
            if (!presenceSettingsFoldout) return;
            EditorGUILayout.Space();

            if(gameSettings.enablePresence) 
            {
                EditorGUILayout.HelpBox("This may incur additional costs and needs to be enabled for your game. \nContact us to enable presence features.", MessageType.Info);
                EditorGUILayout.Space();
            }

            // Enable presence toggle
            DrawOverridableField("enablePresence", "Enable Presence", LootLockerConfigFields.EnablePresence,
                () => gameSettings.enablePresence = m_CustomSettings.FindProperty("enablePresence").boolValue);
            EditorGUILayout.Space();

            // Auto-connect toggle
            DrawOverridableField("enablePresenceAutoConnect", "Auto Connect", LootLockerConfigFields.EnablePresenceAutoConnect,
                () => gameSettings.enablePresenceAutoConnect = m_CustomSettings.FindProperty("enablePresenceAutoConnect").boolValue);

            // Auto-disconnect on focus change toggle
            DrawOverridableField("enablePresenceAutoDisconnectOnFocusChange", "Auto Pause Presence", LootLockerConfigFields.EnablePresenceAutoDisconnectOnFocusChange,
                () => gameSettings.enablePresenceAutoDisconnectOnFocusChange = m_CustomSettings.FindProperty("enablePresenceAutoDisconnectOnFocusChange").boolValue);

            EditorGUILayout.Space();

            // Enable presence in editor toggle
            DrawOverridableField("enablePresenceInEditor", "Enable Presence in Editor", LootLockerConfigFields.EnablePresenceInEditor,
                () => gameSettings.enablePresenceInEditor = m_CustomSettings.FindProperty("enablePresenceInEditor").boolValue);

            EditorGUILayout.Space();
        }

        [SettingsProvider]
        public static SettingsProvider CreateProvider()
        {
            return new ProjectSettings("Project/" + LootLockerConfig.PackageName + " SDK", SettingsScope.Project)
            {
                label = LootLockerConfig.PackageName + " SDK"
            };
        }
    }
}
#endif
