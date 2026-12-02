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
            RefreshConsoleConfigSection();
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
        /// The button re-renders the selected file from the settings on screen, so it needs a selected
        /// file to write into and at least one local override to write. Without an override the file
        /// already matches what is in effect, and offering the button would invite a no-op that
        /// rewrites a committed file for nothing.
        /// </summary>
        private void RefreshSaveToConfigState()
        {
            if (saveToConfigSection == null)
            {
                return;
            }

            bool hasSelectedConfig = LootLockerConfig.current != null
                && !string.IsNullOrEmpty(LootLockerConfig.current.selectedFileConfigId);

            bool hasOverrides = LootLockerConfig.LocalOverrideFields != null
                && LootLockerConfig.LocalOverrideFields.Count > 0;

            saveToConfigSection.style.display = hasSelectedConfig && hasOverrides
                ? DisplayStyle.Flex
                : DisplayStyle.None;
        }

        /// <summary>
        /// Offers a way to get more config files when the settings are file-controlled.
        ///
        /// The extension can only re-render the config it already has. Creating another one is a
        /// console action, so the link goes there rather than leaving the developer to guess.
        /// </summary>
        private void RefreshConsoleConfigSection()
        {
            if (consoleConfigSection == null)
            {
                return;
            }

            consoleConfigSection.style.display = LootLockerConfig.IsFileConfigActive
                ? DisplayStyle.Flex
                : DisplayStyle.None;
        }

        /// <summary>
        /// Opens the console's SDK page for the current game, where config files are generated.
        ///
        /// The console has no game-agnostic SDK page - the route is always
        /// <c>/{gameId}/settings/sdk</c> - so the game id has to be resolved before the link can be
        /// built. When it cannot be, the console root is opened rather than a URL that would 404.
        /// </summary>
        private void OnOpenConsoleConfigClick()
        {
            OpenConsolePage("settings/sdk");
        }

        /// <summary>
        /// Opens the console's API key page for the current game, where keys can be rotated, renamed,
        /// revoked and deleted.
        ///
        /// The extension can only create and select keys; everything else is a console action.
        /// </summary>
        private void OnManageKeysClick()
        {
            OpenConsolePage("settings/api-keys");
        }

        /// <summary>
        /// Opens a game-scoped console page, resolving the game id first.
        ///
        /// The console routes on the development id (it selects <c>game.development?.id ?? game.id</c>),
        /// which is the same id API keys belong to, so the key's own game id is the right value.
        ///
        /// Resolution is layered because the links must work on a cold window, where neither the key
        /// list nor the game data has been loaded: the key in effect, then the selected game, then a
        /// game info request for the current key. When none of those produce an id the console root is
        /// opened - a game-scoped URL without an id would 404, and sending the developer somewhere
        /// broken is worse than sending them to the front door.
        /// </summary>
        private void OpenConsolePage(string path)
        {
            int known = ResolveConsoleGameId();
            if (known > 0)
            {
                Application.OpenURL($"{ConsoleBaseUrl}/{known}/{path}");
                return;
            }

            string apiKey = LootLockerConfig.current != null ? LootLockerConfig.current.apiKey : null;
            if (string.IsNullOrEmpty(apiKey))
            {
                OpenConsoleRoot(path, "no API key is in effect");
                return;
            }

            ShowLoadingAndExecute(() =>
            {
                LootLocker.Requests.LootLockerSDKManager.GetGameInfo(response =>
                {
                    HideLoading();

                    if (!response.success || response.info == null || response.info.game_id <= 0)
                    {
                        OpenConsoleRoot(path, "the game info request did not return a game id");
                        return;
                    }

                    Application.OpenURL($"{ConsoleBaseUrl}/{response.info.game_id}/{path}");
                });
            });
        }

        private static void OpenConsoleRoot(string path, string reason)
        {
            LootLockerLogger.Log(
                $"Could not determine the game id for the console link '{path}' ({reason}). Opening the console root instead.",
                LootLockerLogger.LogLevel.Warning);
            Application.OpenURL(ConsoleBaseUrl);
        }

        /// <summary>
        /// The game id the console uses in its URLs, from data already in memory.
        ///
        /// Prefers the key in effect, because its own game id is authoritative and needs no request.
        /// Falls back to the selected game's development id. Returns 0 when neither is known, which
        /// is the cold-window case <see cref="OpenConsolePage"/> handles with a request.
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
