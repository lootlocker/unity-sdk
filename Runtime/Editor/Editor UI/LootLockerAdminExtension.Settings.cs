using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEditor;
using LootLocker.Admin;

#if UNITY_EDITOR && UNITY_2021_3_OR_NEWER && !LOOTLOCKER_DISABLE_EDITOR_EXTENSION
using LootLocker.Extension.Responses;

namespace LootLocker.Extension
{
    public partial class LootLockerAdminExtension : EditorWindow
    {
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
            RefreshConfigFileSection();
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

            if (multiUserSessionModeField != null)
            {
                multiUserSessionModeField.Init(config.multiUserSessionMode);
                multiUserSessionModeField.SetValueWithoutNotify(config.multiUserSessionMode);
            }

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
            ApplyLockState(LootLockerConfigFields.LogErrorsAsWarnings, logErrorsAsWarningsToggle, logErrorsAsWarningsLockBtn);
            ApplyLockState(LootLockerConfigFields.LogInBuilds, logInBuildsToggle, logInBuildsLockBtn);
            ApplyLockState(LootLockerConfigFields.AllowTokenRefresh, allowTokenRefreshToggle, allowTokenRefreshLockBtn);

            ApplyLockState(LootLockerConfigFields.MultiUserSessionMode, multiUserSessionModeField, multiUserSessionModeLockBtn);
            ApplyLockState(LootLockerConfigFields.PrettifyJson, prettifyJsonToggle, prettifyJsonLockBtn);
            ApplyLockState(LootLockerConfigFields.EnablePresence, enablePresenceToggle, enablePresenceLockBtn);
            ApplyLockState(LootLockerConfigFields.EnablePresenceAutoConnect, enablePresenceAutoConnectToggle, enablePresenceAutoConnectLockBtn);
            ApplyLockState(LootLockerConfigFields.EnablePresenceAutoDisconnectOnFocusChange, enablePresenceAutoDisconnectToggle, enablePresenceAutoDisconnectLockBtn);
            ApplyLockState(LootLockerConfigFields.EnablePresenceInEditor, enablePresenceInEditorToggle, enablePresenceInEditorLockBtn);

            RefreshSaveToConfigState();
            RefreshConsoleConfigNotice();

            if (settingsFileConfigBanner != null)
            {
                if (LootLockerConfig.IsFileConfigActive)
                {
                    string id = LootLockerConfig.GetResolvedFileConfigId();
                    string name = string.IsNullOrEmpty(id) ? "LootLockerConfig.bytes" : $"LootLockerConfig-{id}.bytes";
                    settingsFileConfigBanner.text =
                        $"Settings are controlled by the config file '{name}'. Click the closed padlock next to a setting to override it for this machine only, or edit the config file to change it for everyone.";
                    settingsFileConfigBanner.style.display = DisplayStyle.Flex;
                }
                else
                {
                    settingsFileConfigBanner.style.display = DisplayStyle.None;
                }
            }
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
        /// Shows the save button only when there is a config file to write into.
        ///
        /// The button re-renders the selected file from the settings on screen. Without a selected
        /// file there is nothing to replace, and creating one is the API key flow's job.
        /// </summary>
        private void RefreshSaveToConfigState()
        {
            if (saveToConfigSection == null)
            {
                return;
            }

            bool hasSelectedConfig = LootLockerConfig.current != null
                && !string.IsNullOrEmpty(LootLockerConfig.current.selectedFileConfigId);

            saveToConfigSection.style.display = hasSelectedConfig ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>
        /// Points at the console when the settings are file-controlled.
        ///
        /// A developer who needs a config file that does not exist yet has no way to make one from
        /// here, so the notice says where to get one rather than leaving them to guess.
        /// </summary>
        private void RefreshConsoleConfigNotice()
        {
            if (consoleConfigNotice == null)
            {
                return;
            }

            if (!LootLockerConfig.IsFileConfigActive)
            {
                consoleConfigNotice.style.display = DisplayStyle.None;
                return;
            }

            consoleConfigNotice.text =
                "These settings come from a config file. To add another config file, download one from the LootLocker console: https://console.lootlocker.com";
            consoleConfigNotice.style.display = DisplayStyle.Flex;
        }

        /// <summary>
        /// Re-renders the selected config file from the settings currently in effect.
        ///
        /// The config download API accepts every setting, but the API key flow downloads immediately
        /// with whatever is in effect, so there was no way to change a setting and then produce a
        /// config containing it. This replaces the selected file in place rather than creating
        /// another one: the developer is updating the config they already chose.
        /// </summary>
        private void OnSaveToConfigClick()
        {
            string id = LootLockerConfig.current != null ? LootLockerConfig.current.selectedFileConfigId : null;
            if (string.IsNullOrEmpty(id))
            {
                ShowPopup("Cannot save", "No config file is selected. Select one in the Config File dropdown first.");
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
