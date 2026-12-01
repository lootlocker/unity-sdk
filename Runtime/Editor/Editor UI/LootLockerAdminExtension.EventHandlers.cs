using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEditor;
using LootLocker.Admin;

#if UNITY_EDITOR && UNITY_2021_3_OR_NEWER && !LOOTLOCKER_DISABLE_EDITOR_EXTENSION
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

                    // Under a file config the domain key belongs in the config file, not the asset:
                    // writing the asset would be overridden on the next refresh and the developer
                    // would see a value that is not in effect. It is kept here so the next config
                    // download carries the right game, and the developer is told what to do.
                    if (LootLockerConfig.IsFileConfigActive)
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

            string apiKey = target.name;

            // No file config: the asset is the single source of truth, so keep the existing
            // behaviour exactly.
            if (!LootLockerConfig.IsFileConfigActive)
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
            string keyName = FindKeyName(apiKey);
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

            // Keys belong to the game's development environment, not to the production game id the
            // selector stores. RefreshAPIKeys and CreateNewAPIKey already use development.id for the
            // same reason: the sdk_packages route validates that the key belongs to the game id in
            // the path, so the production id rejects every key with
            // "the selected API key does not belong to this game".
            if (!TryGetKeyGameId(out int keyGameId))
            {
                ShowPopup("Cannot create config", "No active Game found!");
                return;
            }

            ShowLoadingAndExecute(() =>
            {
                LootLockerAdminManager.GenerateSDKConfig(keyGameId, json, (response) =>
                {
                    HideLoading();

                    if (!response.success || string.IsNullOrEmpty(response.text))
                    {
                        string message = response.errorData != null && !string.IsNullOrEmpty(response.errorData.message)
                            ? response.errorData.message
                            : "The config file could not be generated.";
                        ShowPopup("Error", message);
                        return;
                    }

                    // The confirmation above already explained that overrides are baked into the new
                    // file, so selecting it must not ask the same question again.
                    if (!LootLockerAdminConfigDownload.WriteAndSelect(id, response.text, confirmOverrideReset: false))
                    {
                        ShowPopup("Error", $"The config file was downloaded but could not be written to 'LootLockerConfig-{id}.bytes'.");
                        return;
                    }

                    pendingDomainKey = null;
                    SwapNewSelectedKey();
                    ShowPopup("Config File Selected", $"Config file 'LootLockerConfig-{id}.bytes' was created for key '{keyName}' and is now active.", Color.green);
                });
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

        private string FindKeyName(string apiKey)
        {
            if (apiKeyList == null)
            {
                return null;
            }

            foreach (var element in apiKeyList.Children())
            {
                var button = element as Button;
                if (button == null || button.name != apiKey)
                {
                    continue;
                }

                // Prefer the raw name stashed on the button. Falling back to the label would return
                // the "Unnamed API Key" placeholder, which is not a name and would give every
                // unnamed key the same config file.
                string rawName = button.userData as string;
                if (!string.IsNullOrEmpty(rawName))
                {
                    return rawName;
                }

                return null;
            }

            return null;
        }
        /// <summary>
        /// The game id that owns API keys, which is the development environment id rather than the
        /// production game id the selector stores.
        ///
        /// Keys are listed and created under the development id
        /// (<see cref="RefreshAPIKeys"/> and <see cref="CreateNewAPIKey"/>), so a request that
        /// validates a key has to use the same id. The sdk_packages route checks that the supplied
        /// key belongs to the game id in its path, and the production id rejects every key with
        /// "the selected API key does not belong to this game".
        /// </summary>
        private bool TryGetKeyGameId(out int keyGameId)
        {
            keyGameId = 0;

            int selectedGameId = LootLockerEditorData.GetSelectedGame();
            if (selectedGameId == 0 || !gameData.TryGetValue(selectedGameId, out LootLocker.Extension.DataTypes.Game game) || game?.development == null)
            {
                return false;
            }

            keyGameId = game.development.id;
            return true;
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
            action?.Invoke();
        }

        private void HideLoading()
        {
            EditorApplication.update -= OnEditorUpdate;
            if (loadingPage != null) loadingPage.style.display = DisplayStyle.None;
        }
    }
}
#endif
