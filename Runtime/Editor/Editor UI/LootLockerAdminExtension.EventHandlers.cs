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
        // Event handlers for UI interactions
        private void OnPasswordKeyDown(KeyDownEvent evt)
        {
            if (evt.keyCode == KeyCode.Return)
            {
                Login();
            }
        }

        private void OnNewApiKeyCancelClick(MouseDownEvent evt)
        {
            if (newApiKeyName != null) newApiKeyName.value = "";
            if (newApiKeyWindow != null) newApiKeyWindow.style.display = DisplayStyle.None;
        }

        private void OnCreateApiKeyClick()
        {
            CreateNewAPIKey();
            if (newApiKeyWindow != null) newApiKeyWindow.style.display = DisplayStyle.None;
        }

        private void OnCreateNewApiKeyClick()
        {
            if (newApiKeyWindow != null) newApiKeyWindow.style.display = DisplayStyle.Flex;
        }

        private void OnSettingsClick()
        {
            previousFlow = currentFlow;
            RequestFlowSwitch(settingsFlow, LoadSettingsUI);
        }

        private void OnSettingsBackClick()
        {
            if (previousFlow != null)
            {
                RequestFlowSwitch(previousFlow);
                previousFlow = null;
            }
            else
            {
                RequestFlowSwitch(apiKeyFlow);
            }
        }

        private void OnGameSelected(EventBase e)
        {
            if (!AtTarget(e)) return;

            var target = e.target as Button;
            if (target == null) return;

            LootLockerEditorData.SetSelectedGame(target.name);
            var selectedGameData = gameData[int.Parse(target.name)];

            LootLockerEditorData.SetSelectedGameName(selectedGameData.name);
            LootLockerEditorData.SetSelectedOrganisation(selectedGameData.organisation_id);
            gameName.text = selectedGameData.name;
            UpdateLicenseCountdownUI();

            ShowLoadingAndExecute(() =>
            {
                LootLockerAdminManager.GetGameDomainKey(LootLockerEditorData.GetSelectedGame(), (onComplete) =>
                {
                    HideLoading();
                    if (!onComplete.success)
                    {
                        ShowPopup("Error", "Could not find Selected game!");
                        return;
                    }

                    // When this project uses config files the domain key belongs in the config file,
                    // not the asset: writing the asset would be overridden on the next refresh and
                    // the developer would see a value that is not in effect. It is kept here so the
                    // next config download carries the right game, and the developer is told what
                    // to do.
                    if (LootLockerConfigEditorWriter.UsesFileConfigs())
                    {
                        pendingDomainKey = onComplete.game.domain_key;
                        ShowPopup(
                            "Game changed",
                            "This project uses a config file, so the domain key was not written to the settings asset. Select an API key to create a config file for this game.",
                            Color.yellow);
                        return;
                    }

                    LootLockerConfig.current.domainKey = onComplete.game.domain_key;
                });
            });

            SwapFlows(apiKeyFlow);
        }

        private void OnAPIKeySelected(EventBase e)
        {
            if (!AtTarget(e)) return;

            var target = e.target as Button;
            if (target == null) return;

            // Keys that cannot configure a client are excluded from the list entirely, so reaching
            // here means the key is a candidate. A legacy key is shown for reference only and must
            // not be selectable, because the SDK cannot authenticate with it.
            if (!(target.name.StartsWith("prod_") || target.name.StartsWith("dev_")))
            {
                ShowPopup("Legacy key", "Legacy keys cannot be selected. Create a new key in the console and select that instead.");
                return;
            }

            string apiKey = target.name;

            // Branch on how the project is *configured* to use configs, not on whether one
            // currently resolved.
            //
            // `IsFileConfigActive` is false whenever no file config is in effect, which includes
            // the "None (use config asset)" selection. Gating on it meant selecting a key in that
            // state silently wrote the asset and downloaded nothing, so the developer could never
            // get out of the asset-only mode the extension is meant to replace.
            if (!LootLockerConfigEditorWriter.UsesFileConfigs())
            {
                LootLockerConfig.current.apiKey = apiKey;
                SwapNewSelectedKey();
                ShowPopup("API Key Selected", $"API Key {apiKey} is now active.", Color.green);
                return;
            }

            DownloadConfigForKey(apiKey);
        }

        /// <summary>
        /// Produces a config file for the selected key and selects it.
        ///
        /// This is the homogenisation the file-config work needs: when a file config governs the
        /// project, picking a key means "make a config for this key", not "write the asset". The
        /// backend renders the file with the same code path that builds a package, so the result is
        /// exactly what the SDK reads.
        /// </summary>
        private void DownloadConfigForKey(string apiKey)
        {
            // The key's own game id, not the selector's. The selector's id comes from the user
            // information payload and does not reliably match the game a key belongs to, which is
            // what made every selection fail with "the selected API key does not belong to this
            // game".
            AdminApiKeyInfo keyInfo = FindKeyInfo(apiKey);
            if (keyInfo == null || keyInfo.game_id <= 0)
            {
                ShowPopup("Cannot create config", "The selected key is no longer in the list. Refresh the API keys and try again.");
                return;
            }

            string keyName = keyInfo.name;
            string preferredId = LootLockerAdminConfigDownload.DeriveConfigId(keyName);

            if (string.IsNullOrEmpty(keyName) || string.IsNullOrEmpty(preferredId))
            {
                // Unnamed keys are common, and the console shows them all as "Unnamed API Key".
                // Falling back to the key itself keeps the file name unique and recognisable
                // instead of giving every unnamed key one shared config file.
                preferredId = LootLockerAdminConfigDownload.DeriveConfigIdFromKey(apiKey);
            }

            if (string.IsNullOrEmpty(preferredId))
            {
                ShowPopup("Cannot create config", "The selected key has no name and no usable characters to derive a config file name from.");
                return;
            }

            string sdkVersion = LootLockerAdminConfigDownload.ResolveSdkVersion();
            if (string.IsNullOrEmpty(sdkVersion))
            {
                ShowPopup("Cannot create config", "The installed SDK version could not be determined, and a config file without one makes the update checker report an update on every check.");
                return;
            }

            string id = LootLockerAdminConfigDownload.FindAvailableConfigId(preferredId, apiKey);
            if (string.IsNullOrEmpty(id))
            {
                ShowPopup("Cannot create config", $"Could not find a free config file name based on '{preferredId}'.");
                return;
            }

            string warning = BuildOverrideWarning();
            if (!EditorUtility.DisplayDialog(
                "Create config file?",
                $"This project uses a config file, so selecting a key creates a config file for it instead of changing the settings asset.\n\n" +
                $"A new file 'LootLockerConfig-{id}.bytes' will be written and selected.{warning}",
                "Create and select", "Cancel"))
            {
                return;
            }

            // The domain key comes from the game the developer just picked, falling back to whatever
            // is in effect. Without the pending value a game switch would silently keep the previous
            // game's domain key, because the asset is not written while a file config is active.
            string domainKey = !string.IsNullOrEmpty(pendingDomainKey)
                ? pendingDomainKey
                : LootLockerConfig.current.domainKey;

            string json = LootLockerAdminConfigDownload.BuildRequestJson(apiKey, domainKey, sdkVersion, LootLockerConfig.current);
            if (string.IsNullOrEmpty(json))
            {
                ShowPopup("Cannot create config", "The config request could not be built.");
                return;
            }

            // Keys belong to the game the key itself reports, not to the id the game selector
            // stores. RefreshAPIKeys and CreateNewAPIKey use development.id for the same reason,
            // but the key's own game_id is authoritative and needs no guessing.
            //
            // FinishLoading runs first in every path, including an exception: the loading overlay is
            // the only thing standing between the developer and the window, so leaving it up on a
            // failure locks the whole extension behind a spinner with no way back.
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
                    LootLockerAdminManager.GenerateSDKConfig(keyInfo.game_id, json, (response) =>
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

                        // The confirmation above already explained that overrides are baked into the
                        // new file, so selecting it must not ask the same question again.
                        if (!LootLockerAdminConfigDownload.WriteAndSelect(id, response.text, confirmOverrideReset: false))
                        {
                            ShowPopup("Error", $"The config file was downloaded but could not be written to 'LootLockerConfig-{id}.bytes'.");
                            return;
                        }

                        pendingDomainKey = null;
                        SwapNewSelectedKey();
                        ShowPopup("Config File Selected", $"Config file 'LootLockerConfig-{id}.bytes' was created for key '{keyName}' and is now active.", Color.green);
                    });
                }
                catch (Exception ex)
                {
                    // A throw here would escape before HideLoading and leave the overlay up for good.
                    finish();
                    LootLockerLogger.Log($"Config file download failed: {ex.Message}", LootLockerLogger.LogLevel.Error);
                    ShowPopup("Error", $"The config file could not be generated: {ex.Message}");
                }
            });
        }

        /// <summary>
        /// Warns when a locally overridden field would be baked into the new shared config.
        ///
        /// The request is built from the effective config, so an override is included. Silently
        /// promoting a per-machine tweak into a shared file is exactly the kind of surprise this
        /// work is meant to remove, so it is stated before the file is written.
        /// </summary>
        private static string BuildOverrideWarning()
        {
            if (LootLockerConfig.LocalOverrideFields == null || LootLockerConfig.LocalOverrideFields.Count == 0)
            {
                return string.Empty;
            }

            var names = new List<string>();
            foreach (string field in LootLockerConfig.LocalOverrideFields)
            {
                names.Add(field);
            }

            return $"\n\nNote: this machine has local overrides for {string.Join(", ", names.ToArray())}. Those values will be written into the new shared config file.";
        }

        /// <summary>
        /// Looks up what is known about a key.
        ///
        /// Prefers the rendered button, which is the freshest source, and falls back to the cache so
        /// the Settings flow works without the API Keys tab having been opened. Returns null when the
        /// key is unknown, which happens if it was created in another window after this one was
        /// drawn.
        /// </summary>
        private AdminApiKeyInfo FindKeyInfo(string apiKey)
        {
            if (string.IsNullOrEmpty(apiKey))
            {
                return null;
            }

            if (apiKeyList != null)
            {
                foreach (var element in apiKeyList.Children())
                {
                    var button = element as Button;
                    if (button == null || button.name != apiKey)
                    {
                        continue;
                    }

                    var fromButton = button.userData as AdminApiKeyInfo;
                    if (fromButton != null)
                    {
                        return fromButton;
                    }
                }
            }

            return apiKeyInfoCache.TryGetValue(apiKey, out AdminApiKeyInfo cached) ? cached : null;
        }

        private void LicenseCountdownIconClick(MouseDownEvent evt)
        {
            Application.OpenURL("https://console.lootlocker.com");
            evt.StopPropagation();
        }

        private void LicenseCountdownContainerClick(MouseDownEvent evt)
        {
            Application.OpenURL("https://console.lootlocker.com");
            evt.StopPropagation();
        }

        private bool AtTarget(EventBase eventBase)
        {
#if UNITY_2023_1_OR_NEWER
            return eventBase.propagationPhase == PropagationPhase.BubbleUp;
#else
            return eventBase.propagationPhase == PropagationPhase.AtTarget;
#endif
        }

        private void OnEditorUpdate()
        {
            EditorApplication.QueuePlayerLoopUpdate();
        }

        private void ShowPopup(string title, string message, Color? titleColor = null)
        {
            if (popupTitle != null) popupTitle.text = title;
            if (titleColor.HasValue && popupTitle != null) popupTitle.style.color = titleColor.Value;
            if (popupMessage != null) popupMessage.text = message;
            if (popup != null) popup.style.display = DisplayStyle.Flex;
        }

        private void ClosePopup(EventBase e)
        {
            if (popup != null) popup.style.display = DisplayStyle.None;
        }

        private void ShowLoadingAndExecute(Action action)
        {
            EditorApplication.update += OnEditorUpdate;
            if (loadingPage != null) loadingPage.style.display = DisplayStyle.Flex;

            try
            {
                action?.Invoke();
            }
            catch (Exception ex)
            {
                // The overlay must never outlive a failed action. Callers are responsible for their
                // own error reporting, but leaving the developer stuck behind a spinner is worse
                // than any error message, so the display is restored here whatever happens.
                HideLoading();
                LootLockerLogger.Log($"Admin extension action failed: {ex.Message}", LootLockerLogger.LogLevel.Error);
                ShowPopup("Error", ex.Message);
            }
        }

        private void HideLoading()
        {
            EditorApplication.update -= OnEditorUpdate;
            if (loadingPage != null) loadingPage.style.display = DisplayStyle.None;
        }
    }
}
#endif
