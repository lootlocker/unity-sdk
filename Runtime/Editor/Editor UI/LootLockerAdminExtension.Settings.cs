using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEditor;

#if UNITY_EDITOR && UNITY_2021_3_OR_NEWER && !LOOTLOCKER_DISABLE_EDITOR_EXTENSION
using LootLocker.Admin;
using LootLocker.Extension.Responses;
using LootLocker.Requests;

namespace LootLocker.Extension
{
    public partial class LootLockerAdminExtension : EditorWindow
    {
        /// <summary>
        /// Base URL of the LootLocker console, used for the outbound links to key and config
        /// management. Those actions live in the console; the extension only links to them.
        /// </summary>
        private const string ConsoleBaseUrl = "https://console.lootlocker.com";

        // Settings save methods. Every write goes through LootLockerConfigEditorWriter so this
        // window obeys the same ownership rules as Project Settings: a setting governed by a file
        // config is never written into the committed asset.
        private void SaveGameVersion(string newVersion)
        {
            if (!IsSemverString(newVersion))
            {
                if (gameVersionWarning != null)
                {
                    gameVersionWarning.text = "Game version must be in format X.Y.Z.B (MAJOR.MINOR.PATCH.BUILD, last two optional)";
                    gameVersionWarning.style.display = DisplayStyle.Flex;
                }
                return;
            }
            
            if (gameVersionWarning != null) gameVersionWarning.style.display = DisplayStyle.None;

            // Game version is deliberately not governed by a file config, so this always writes the
            // asset. See FileConfigFieldTests.GameVersion_IsNotAppliedFromFileConfig.
            LootLockerConfig.current.game_version = newVersion;
            LootLockerConfigFileLayering.CommitAuthoredValue(LootLockerConfigFields.GameVersion);
            LootLockerConfigEditorWriter.SaveAuthored();
        }
        private void SaveLogLevel(LootLockerLogger.LogLevel newLogLevel)
        {
            SaveGovernedField(LootLockerConfigFields.LogLevel, LootLockerJson.SerializeObject(newLogLevel.ToString()));
        }

        /// <summary>
        /// The scope kinds the picker offers, in order. The index in this list is what the
        /// DropdownField stores, so the mapping to the enum is by index rather than by name.
        /// </summary>
        private static readonly LootLockerPublisherAccountScopeKind[] PublisherAccountScopeKinds =
        {
            LootLockerPublisherAccountScopeKind.not_set,
            LootLockerPublisherAccountScopeKind.publisher,
            LootLockerPublisherAccountScopeKind.franchise,
        };

        /// <summary>
        /// The labels for <see cref="PublisherAccountScopeKinds"/>, in the same order.
        /// </summary>
        private static readonly string[] PublisherAccountScopeKindLabels =
        {
            "Not Set",
            "Publisher",
            "Franchise",
        };

        /// <summary>
        /// The kind currently selected in the picker.
        ///
        /// DropdownField stores the label rather than an index, so the label is mapped back to the
        /// enum here. An unrecognised label falls back to not_set rather than guessing.
        /// </summary>
        private LootLockerPublisherAccountScopeKind SelectedPublisherAccountScopeKind()
        {
            if (publisherAccountScopeKindField == null)
            {
                return LootLockerPublisherAccountScopeKind.not_set;
            }

            int index = System.Array.IndexOf(PublisherAccountScopeKindLabels, publisherAccountScopeKindField.value);
            return index >= 0 ? PublisherAccountScopeKinds[index] : LootLockerPublisherAccountScopeKind.not_set;
        }

        /// <summary>
        /// Saves the publisher account scope from the two controls that make it up.
        ///
        /// The scope is one config value but two inputs, so it is written as a single JSON object
        /// rather than field by field: writing the kind and the id separately would leave the file
        /// briefly holding a pair that disagrees.
        /// </summary>
        private void SavePublisherAccountScope()
        {
            SaveGovernedField(LootLockerConfigFields.PublisherAccountScope, PublisherAccountScopeJson());

            // The id field is only usable for a franchise login, so its enabled state has to
            // follow the kind. Without this, starting from Not Set leaves the id input disabled
            // and the required franchise id cannot be entered until the window is reopened.
            RefreshPublisherAccountScopeControlState();
        }

        /// <summary>
        /// The scope currently shown in the settings view, as the JSON the config file carries.
        ///
        /// The scope id is only written for a franchise login. The backend refuses a scope on the
        /// publisher login, and a stale id left over from a previous franchise choice would
        /// otherwise be carried into the file.
        /// </summary>
        private string PublisherAccountScopeJson()
        {
            LootLockerPublisherAccountScopeKind kind = SelectedPublisherAccountScopeKind();

            var scope = new Dictionary<string, object> { { "kind", kind.ToString() } };
            if (kind == LootLockerPublisherAccountScopeKind.franchise)
            {
                scope["scope_id"] = ReadPublisherAccountScopeId();
            }

            return LootLockerJson.SerializeObject(scope);
        }

        /// <summary>
        /// The franchise scope id as typed, or 0 when the field is empty or not a number.
        ///
        /// A text field rather than a numeric one because IntegerField does not exist before Unity
        /// 2022.1 and the extension is supported on 2021.3. An unparseable value is treated as
        /// absent rather than written as a wrong id.
        /// </summary>
        private long ReadPublisherAccountScopeId()
        {
            if (publisherAccountScopeIdField == null)
            {
                return 0;
            }

            return long.TryParse(publisherAccountScopeIdField.value, out long parsed) ? parsed : 0;
        }

        private void SaveLogErrorsAsWarnings(bool newValue)
        {
            SaveGovernedField(LootLockerConfigFields.LogErrorsAsWarnings, newValue ? "true" : "false");
        }

        private void SaveLogInBuilds(bool newValue)
        {
            SaveGovernedField(LootLockerConfigFields.LogInBuilds, newValue ? "true" : "false");
        }

        private void SaveAllowTokenRefresh(bool newValue)
        {
            SaveGovernedField(LootLockerConfigFields.AllowTokenRefresh, newValue ? "true" : "false");
        }

        /// <summary>
        /// Applies an edit to a field that a file config may govern.
        ///
        /// When the field is locally overridden the edit belongs in the override file, so it stays
        /// in effect for this machine only. Otherwise it is an authored value and goes to the asset.
        /// A governed field is read-only in the UI, so this is only reached for the two editable
        /// cases.
        /// </summary>
        private void SaveGovernedField(string fieldName, string jsonValue)
        {
            if (LootLockerConfigEditorWriter.IsOverridden(fieldName))
            {
                LootLockerConfigEditorWriter.PersistOverride(fieldName, jsonValue);
                return;
            }

            if (LootLockerConfigEditorWriter.SetAuthoredValue(fieldName, jsonValue))
            {
                LootLockerConfigEditorWriter.SaveAuthored();
            }
        }

        // Loads current LootLockerConfig values into the settings UI
        public void LoadSettingsUI()
        {
            var config = LootLockerConfig.current;
            
            if (gameVersionField != null) 
                gameVersionField.SetValueWithoutNotify(config.game_version);

            LoadPublisherAccountScope(config);
            
#if UNITY_2022_1_OR_NEWER
            if (logLevelField != null) 
            {
                logLevelField.Init(config.logLevel);
                logLevelField.SetValueWithoutNotify(config.logLevel);
            }
#endif
            if (logErrorsAsWarningsToggle != null) 
                logErrorsAsWarningsToggle.SetValueWithoutNotify(config.logErrorsAsWarnings);
            
            if (logInBuildsToggle != null) 
                logInBuildsToggle.SetValueWithoutNotify(config.logInBuilds);
            
            if (allowTokenRefreshToggle != null) 
                allowTokenRefreshToggle.SetValueWithoutNotify(config.allowTokenRefresh);
            
            if (gameVersionWarning != null) 
                gameVersionWarning.style.display = DisplayStyle.None;

            LoadExtensionOnlySettings();
            RefreshSettingsLockState();
        }

        /// <summary>
        /// Loads the settings that only the extension's own settings view renders.
        ///
        /// These are the same values Project Settings shows; both read the live config and both write
        /// through LootLockerConfigEditorWriter, so the two views cannot disagree about what is in
        /// effect. This is a second way to reach a setting, not a second copy of it.
        /// </summary>
        private void LoadExtensionOnlySettings()
        {
            var config = LootLockerConfig.current;

#if UNITY_2022_1_OR_NEWER
            if (multiUserSessionModeField != null)
            {
                multiUserSessionModeField.Init(config.multiUserSessionMode);
                multiUserSessionModeField.SetValueWithoutNotify(config.multiUserSessionMode);
            }
#endif

            if (prettifyJsonToggle != null) prettifyJsonToggle.SetValueWithoutNotify(config.prettifyJson);
            if (enablePresenceToggle != null) enablePresenceToggle.SetValueWithoutNotify(config.enablePresence);
            if (enablePresenceAutoConnectToggle != null) enablePresenceAutoConnectToggle.SetValueWithoutNotify(config.enablePresenceAutoConnect);
            if (enablePresenceAutoDisconnectToggle != null) enablePresenceAutoDisconnectToggle.SetValueWithoutNotify(config.enablePresenceAutoDisconnectOnFocusChange);
            if (enablePresenceInEditorToggle != null) enablePresenceInEditorToggle.SetValueWithoutNotify(config.enablePresenceInEditor);

            if (presenceCostWarning != null)
            {
                presenceCostWarning.style.display = config.enablePresence ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        /// <summary>
        /// Loads the publisher account scope into its two controls.
        /// </summary>
        private void LoadPublisherAccountScope(LootLockerConfig config)
        {
            LootLockerPublisherAccountScope scope = config.publisher_account_scope ?? new LootLockerPublisherAccountScope();

            if (publisherAccountScopeKindField != null)
            {
                publisherAccountScopeKindField.choices = new List<string>(PublisherAccountScopeKindLabels);
                int index = System.Array.IndexOf(PublisherAccountScopeKinds, scope.kind);
                publisherAccountScopeKindField.SetValueWithoutNotify(
                    PublisherAccountScopeKindLabels[index >= 0 ? index : 0]);
            }

            if (publisherAccountScopeIdField != null)
            {
                publisherAccountScopeIdField.SetValueWithoutNotify(scope.scope_id.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }

            RefreshPublisherAccountScopeControlState();
        }

        /// <summary>
        /// Enables the scope id field only for a franchise login, and locks both controls when a
        /// file config governs the scope.
        ///
        /// The scope is not locally overridable, so there is no padlock: a governed scope is
        /// simply read-only, the same as the API and domain keys.
        /// </summary>
        private void RefreshPublisherAccountScopeControlState()
        {
            bool governed = LootLockerConfigEditorWriter.IsGoverned(LootLockerConfigFields.PublisherAccountScope);

            LootLockerPublisherAccountScopeKind kind = SelectedPublisherAccountScopeKind();

            if (publisherAccountScopeKindField != null)
            {
                publisherAccountScopeKindField.SetEnabled(!governed);
            }

            if (publisherAccountScopeIdField != null)
            {
                publisherAccountScopeIdField.SetEnabled(!governed && kind == LootLockerPublisherAccountScopeKind.franchise);
            }
        }

        private void SavePrettifyJson(bool newValue)
        {
            SaveGovernedField(LootLockerConfigFields.PrettifyJson, newValue ? "true" : "false");
        }

        /// <summary>
        /// Saves a presence toggle and refreshes the cost warning, which depends on Enable Presence.
        /// </summary>
        private void SavePresenceField(string fieldName, bool newValue)
        {
            SaveGovernedField(fieldName, newValue ? "true" : "false");

            if (presenceCostWarning != null)
            {
                presenceCostWarning.style.display = LootLockerConfig.current.enablePresence
                    ? DisplayStyle.Flex
                    : DisplayStyle.None;
            }
        }

        /// <summary>
        /// Applies the file-config lock state to the settings controls.
        ///
        /// A governed field is disabled and shows a closed padlock; an overridden field is editable
        /// and shows an open padlock that resets it. This mirrors Project Settings exactly, because
        /// both read the same ownership rules.
        /// </summary>
        private void RefreshSettingsLockState()
        {
#if UNITY_2022_1_OR_NEWER
            ApplyLockState(LootLockerConfigFields.LogLevel, logLevelField, logLevelLockBtn);
#endif
            // The scope has no padlock: it is not locally overridable, so a governed scope is
            // simply read-only. Its control state is refreshed separately.
            RefreshPublisherAccountScopeControlState();
            ApplyLockState(LootLockerConfigFields.LogErrorsAsWarnings, logErrorsAsWarningsToggle, logErrorsAsWarningsLockBtn);
            ApplyLockState(LootLockerConfigFields.LogInBuilds, logInBuildsToggle, logInBuildsLockBtn);
            ApplyLockState(LootLockerConfigFields.AllowTokenRefresh, allowTokenRefreshToggle, allowTokenRefreshLockBtn);

#if UNITY_2022_1_OR_NEWER
            ApplyLockState(LootLockerConfigFields.MultiUserSessionMode, multiUserSessionModeField, multiUserSessionModeLockBtn);
#endif
            ApplyLockState(LootLockerConfigFields.PrettifyJson, prettifyJsonToggle, prettifyJsonLockBtn);
            ApplyLockState(LootLockerConfigFields.EnablePresence, enablePresenceToggle, enablePresenceLockBtn);
            ApplyLockState(LootLockerConfigFields.EnablePresenceAutoConnect, enablePresenceAutoConnectToggle, enablePresenceAutoConnectLockBtn);
            ApplyLockState(LootLockerConfigFields.EnablePresenceAutoDisconnectOnFocusChange, enablePresenceAutoDisconnectToggle, enablePresenceAutoDisconnectLockBtn);
            ApplyLockState(LootLockerConfigFields.EnablePresenceInEditor, enablePresenceInEditorToggle, enablePresenceInEditorLockBtn);

            RefreshSaveToConfigState();
        }

        private static void ApplyLockState(string fieldName, VisualElement field, Button lockButton)
        {
            bool overridden = LootLockerConfigEditorWriter.IsOverridden(fieldName);
            bool governed = LootLockerConfigEditorWriter.IsGoverned(fieldName);

            if (field != null)
            {
                field.SetEnabled(!governed);
            }

            if (lockButton == null)
            {
                return;
            }

            // Only shown when there is something to toggle: a shared config that governs the field,
            // or an override that can be reset.
            bool visible = LootLockerConfig.IsFileConfigActive || overridden;
            lockButton.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            lockButton.text = overridden ? "Reset" : "Override";
            lockButton.tooltip = overridden
                ? "Reset to the shared value"
                : "Override this setting for this machine only";
        }

        /// <summary>
        /// Toggles the local override for a field, then re-reads the settings so the UI matches what
        /// is actually in effect.
        /// </summary>
        private void ToggleOverride(string fieldName, string currentJsonValue)
        {
            if (LootLockerConfigEditorWriter.IsOverridden(fieldName))
            {
                LootLockerConfigEditorWriter.ResetOverride(fieldName);
            }
            else
            {
                LootLockerConfigEditorWriter.OverrideField(fieldName, currentJsonValue);
            }

            LoadSettingsUI();
        }

        /// <summary>
        /// Shows the save button only when there is something to save.
        ///
        /// The button re-renders the file in effect from the settings on screen, so it needs a config
        /// file to write into and at least one local override to write. Without an override the file
        /// already matches what is in effect, and offering the button would invite a no-op that
        /// rewrites a committed file for nothing.
        ///
        /// The file in effect is resolved rather than read from the selection, because a null
        /// selection means auto-detect and can still resolve to a config file - including the legacy
        /// unsuffixed one. Requiring an explicit id would hide the button for those projects even
        /// though they have overrides to promote.
        /// </summary>
        private void RefreshSaveToConfigState()
        {
            if (saveToConfigSection == null)
            {
                return;
            }

            bool hasConfigFile = LootLockerConfig.IsFileConfigActive;

            bool hasOverrides = LootLockerConfig.LocalOverrideFields != null
                && LootLockerConfig.LocalOverrideFields.Count > 0;

            saveToConfigSection.style.display = hasConfigFile && hasOverrides
                ? DisplayStyle.Flex
                : DisplayStyle.None;
        }

        /// <summary>
        /// Opens the console's API key page, where keys can be rotated, renamed, revoked and deleted.
        ///
        /// The extension can only create and select keys; everything else is a console action.
        /// </summary>
        private void OnManageKeysClick()
        {
            OpenConsolePage("settings/api-keys");
        }

        /// <summary>
        /// Opens a console page, embedding the game id when it is known.
        ///
        /// The id is embedded deliberately. A developer can have one game open in the console and
        /// another in Unity, and the console would resolve the link to whichever it last had selected
        /// - so an unqualified link can land on the wrong game, and from there on the wrong game's
        /// keys and configs. Naming the game removes that ambiguity.
        ///
        /// When the id cannot be resolved the game-agnostic route is used instead. The console
        /// resolves it itself in that case, which is the right fallback: a link that may need the
        /// developer to confirm the game is better than one that silently picks the wrong one.
        /// </summary>
        private void OpenConsolePage(string path)
        {
            int gameId = ResolveConsoleGameId();
            Application.OpenURL(gameId > 0
                ? $"{ConsoleBaseUrl}/{gameId}/{path}"
                : $"{ConsoleBaseUrl}/{path}");
        }

        /// <summary>
        /// The game id the console uses in its URLs, from data already in memory.
        ///
        /// Prefers the key in effect, because its own game id is authoritative and needs no request.
        /// Falls back to the selected game's development id, which is the id the console routes on
        /// (it selects <c>game.development?.id ?? game.id</c>). Returns 0 when neither is known.
        /// </summary>
        private int ResolveConsoleGameId()
        {
            string apiKey = LootLockerConfig.current != null ? LootLockerConfig.current.apiKey : null;
            AdminApiKeyInfo keyInfo = FindKeyInfo(apiKey);
            if (keyInfo != null && keyInfo.game_id > 0)
            {
                return keyInfo.game_id;
            }

            int selectedGameId = LootLockerEditorData.GetSelectedGame();
            if (selectedGameId != 0 && gameData.TryGetValue(selectedGameId, out LootLocker.Extension.DataTypes.Game game) && game?.development != null)
            {
                return game.development.id;
            }

            return 0;
        }

        /// <summary>
        /// Re-renders the config file in effect from the settings currently in effect.
        ///
        /// The config download API accepts every setting, but the API key flow downloads immediately
        /// with whatever is in effect, so there was no way to change a setting and then produce a
        /// config containing it. This replaces the file in place rather than creating another one:
        /// the developer is updating the config they already have.
        ///
        /// The id is resolved rather than read from the selection, because a null selection means
        /// auto-detect and can still resolve to a config file.
        /// </summary>
        private void OnSaveToConfigClick()
        {
            string id = LootLockerConfig.GetResolvedFileConfigId();
            if (string.IsNullOrEmpty(id))
            {
                ShowPopup("Cannot save", "No config file is in effect, so there is nothing to replace. Select one in Project Settings first.");
                return;
            }

            string apiKey = LootLockerConfig.current.apiKey;
            if (string.IsNullOrEmpty(apiKey))
            {
                ShowPopup("Cannot save", "No API key is in effect, so there is nothing to render a config for.");
                return;
            }

            string sdkVersion = LootLockerAdminConfigDownload.ResolveSdkVersion();
            if (string.IsNullOrEmpty(sdkVersion))
            {
                ShowPopup("Cannot save", "The installed SDK version could not be determined, and a config file without one makes the update checker report an update on every check.");
                return;
            }

            if (!EditorUtility.DisplayDialog(
                "Replace config file?",
                $"This overwrites 'LootLockerConfig-{id}.bytes' with the settings currently in effect. If that file is committed, the change will show up in version control.",
                "Replace", "Cancel"))
            {
                return;
            }

            string json = LootLockerAdminConfigDownload.BuildRequestJson(
                apiKey,
                LootLockerConfig.current.domainKey,
                sdkVersion,
                LootLockerConfig.current);

            if (string.IsNullOrEmpty(json))
            {
                ShowPopup("Cannot save", "The config request could not be built.");
                return;
            }

            if (!TryGetKeyGameIdForConfig(out int gameId))
            {
                ShowPopup("Cannot save", "The game for the current API key could not be determined. Re-select the key from the API Keys tab.");
                return;
            }

            ShowLoadingAndExecute(() =>
            {
                bool finished = false;
                Action finish = () =>
                {
                    if (finished)
                    {
                        return;
                    }

                    finished = true;
                    HideLoading();
                };

                try
                {
                    LootLockerAdminManager.GenerateSDKConfig(gameId, json, (response) =>
                    {
                        finish();

                        if (!response.success || string.IsNullOrEmpty(response.text))
                        {
                            string message = response.errorData != null && !string.IsNullOrEmpty(response.errorData.message)
                                ? response.errorData.message
                                : "The config file could not be generated.";
                            ShowPopup("Error", message);
                            return;
                        }

                        if (!LootLockerAdminConfigDownload.WriteAndSelect(id, response.text, confirmOverrideReset: false))
                        {
                            ShowPopup("Error", $"The config file was downloaded but could not be written to 'LootLockerConfig-{id}.bytes'.");
                            return;
                        }

                        LoadSettingsUI();
                        ShowPopup("Config File Updated", $"Config file 'LootLockerConfig-{id}.bytes' was replaced with the current settings.", Color.green);
                    });
                }
                catch (Exception ex)
                {
                    finish();
                    LootLockerLogger.Log($"Config file save failed: {ex.Message}", LootLockerLogger.LogLevel.Error);
                    ShowPopup("Error", $"The config file could not be generated: {ex.Message}");
                }
            });
        }

        /// <summary>
        /// The game id to render a config for, taken from the key currently in effect.
        ///
        /// The key's own game id is authoritative; the selector's id is not reliably the same one.
        /// </summary>
        private bool TryGetKeyGameIdForConfig(out int gameId)
        {
            gameId = 0;

            string apiKey = LootLockerConfig.current != null ? LootLockerConfig.current.apiKey : null;
            if (string.IsNullOrEmpty(apiKey))
            {
                return false;
            }

            AdminApiKeyInfo keyInfo = FindKeyInfo(apiKey);
            if (keyInfo == null || keyInfo.game_id <= 0)
            {
                return false;
            }

            gameId = keyInfo.game_id;
            return true;
        }

        private static bool IsSemverString(string str)
        {
            return System.Text.RegularExpressions.Regex.IsMatch(str,
                @"^(0|[1-9]\d*)\.(0|[1-9]\d*)(?:\.(0|[1-9]\d*))?(?:\.(0|[1-9]\d*))?$");
        }

        // Simple flow switching
        void RequestFlowSwitch(VisualElement targetFlow, System.Action onSuccess = null)
        {
            SwapFlows(targetFlow);
            onSuccess?.Invoke();
        }
    }
}
#endif
