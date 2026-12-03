using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEditor;

#if UNITY_EDITOR && UNITY_2021_3_OR_NEWER && !LOOTLOCKER_DISABLE_EDITOR_EXTENSION
using LootLocker.Admin;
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

            RefreshConfigFileSection();
            RefreshSettingsLockState();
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
