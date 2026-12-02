using System;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEditor;

#if UNITY_EDITOR && UNITY_2021_3_OR_NEWER && !LOOTLOCKER_DISABLE_EDITOR_EXTENSION
using LootLocker.Extension.Responses;

namespace LootLocker.Extension
{
    public partial class LootLockerAdminExtension : EditorWindow
    {
        public void Login()
        {
            if (string.IsNullOrEmpty(emailField?.value) || string.IsNullOrEmpty(passwordField?.value))
            {
                ShowPopup("Error", "Email or Password is empty.");
                HideLoading();
                return;
            }

            ShowLoadingAndExecute(() =>
            {
                try
                {
                    LootLockerAdminManager.AdminLogin(emailField.value, passwordField.value, OnLoginComplete);
                }
                catch (Exception ex)
                {
                    ShowPopup("Error", $"Unexpected error: {ex.Message}");
                    HideLoading();
                }
            });
        }

        private void OnLoginComplete(LoginResponse response)
        {
            if (!response.success)
            {
                string errorMsg = !string.IsNullOrEmpty(response.errorData?.message) 
                    ? response.errorData.message 
                    : "We couldn't recognize your information or there is no user with this email, please check and try again!";
                ShowPopup("Error", errorMsg);
                HideLoading();
                return;
            }

            if (response.mfa_key != null)
            {
                mfaKey = response.mfa_key;
                if (menu != null) menu.style.display = DisplayStyle.Flex;
                HideLoading();
                SwapFlows(mfaFlow);
            }
            else
            {
                CompleteLogin(response.auth_token);
            }

            if (menuLogoutBtn != null) menuLogoutBtn.style.display = DisplayStyle.Flex;
        }

        private void CompleteLogin(string authToken)
        {
            if (menu != null) menu.style.display = DisplayStyle.Flex;
            LootLockerConfig.current.adminToken = authToken;
            LootLockerEditorData.SetAdminToken(authToken);
            HideLoading();
            SwapFlows(gameSelectorFlow);
        }

        public void SignIn(EventBase e)
        {
            ShowLoadingAndExecute(() =>
            {
                LootLockerAdminManager.MFAAuthenticate(mfaKey, codeField.value, (onComplete) =>
                {
                    if (!onComplete.success)
                    {
                        ShowPopup("Error", "Could not authenticate MFA!");
                        HideLoading();
                        return;
                    }

                    CompleteLogin(onComplete.auth_token);
                    SwapFlows(gameSelectorFlow);
                });
            });
        }

        public void RefreshUserInformation(Action onComplete)
        {
            ShowLoadingAndExecute(() =>
            {
                LootLockerAdminManager.GetUserInformation((response) =>
                {
                    if (!response.success)
                    {
                        ShowPopup("Error", "Your token has expired, will redirect you to Login page now!");
                        Debug.Log(response.errorData.message);
                        HideLoading();
                        Logout();
                        return;
                    }

                    ProcessUserInformation(response);
                    UpdateLicenseCountdownUI();
                    gameDataRefreshTime = DateTime.Now;
                    onComplete?.Invoke();
                    HideLoading();
                });
            });
        }

        private void ProcessUserInformation(LoginResponse response)
        {
            gameData.Clear();

            foreach (var org in response.user.organisations)
            {
                foreach (var game in org.games)
                {
                    if (game.id == LootLockerEditorData.GetSelectedGame() || game.development.id == LootLockerEditorData.GetSelectedGame())
                    {
                        LootLockerEditorData.SetSelectedGameName(game.name);

                        // The organisation has to be restored alongside the game. A reopened window
                        // with a persisted selected game - including a project upgraded from before
                        // organisations were tracked - would otherwise run its next admin request
                        // with organisation 0 and omit x-org-id entirely.
                        LootLockerEditorData.SetSelectedOrganisation(org.id);
                    }
                    game.organisation_name = org.name;
                    game.organisation_id = org.id;
                    gameData.Add(game.id, game);
                }
            }
        }

        void CreateNewAPIKey()
        {
            int gameId = LootLockerEditorData.GetSelectedGame();
            if (gameId == 0 || !gameData.ContainsKey(gameId))
            {
                ShowPopup("Error", "No active Game found!");
                return;
            }

            ShowLoadingAndExecute(() =>
            {
                LootLockerAdminManager.GenerateKey(gameData[gameId].development.id, newApiKeyName.value, "game", (onComplete) =>
                {
                    if (!onComplete.success)
                    {
                        ShowPopup("Error", "Could not create a new API Key!");
                        HideLoading();
                        return;
                    }

                    APIKeyTemplate(onComplete);
                    HideLoading();
                });
            });

            if (newApiKeyName != null) newApiKeyName.value = "";
        }

        public void RefreshAPIKeys()
        {
            if (apiKeyList != null) apiKeyList.Clear();

            // The cache is rebuilt from the same response that renders the list, so it can never
            // describe a different set of keys than the one on screen.
            apiKeyInfoCache.Clear();

            int gameID = LootLockerEditorData.GetSelectedGame();
            if (gameID == 0 || !gameData.ContainsKey(gameID))
            {
                ShowPopup("Error", "No active Game found!");
                return;
            }

            ShowLoadingAndExecute(() =>
            {
                LootLockerAdminManager.GetAllKeys(gameData[gameID].development.id, (onComplete) =>
                {
                    if (!onComplete.success)
                    {
                        ShowPopup("Error", "Could not find API Keys!");
                        HideLoading();
                        return;
                    }

                    foreach (var key in onComplete.api_keys)
                    {
                        APIKeyTemplate(key);
                    }
                    HideLoading();
                });
            });
        }

        void ConfirmLogout()
        {
            ShowPopup("Confirm Logout", "Are you sure you want to log out? This will clear your admin token and settings.");
            if (popupBtn != null)
            {
                popupBtn.clickable.clickedWithEventInfo -= ClosePopup;
                popupBtn.clickable.clickedWithEventInfo += (evt) =>
                {
                    Logout();
                    ClosePopup(evt);
                };
            }
        }

        void Logout()
        {
            if (loadingPage != null) loadingPage.style.display = DisplayStyle.Flex;
            LootLockerEditorData.ClearLootLockerPrefs();

            gameData.Clear();
            if (apiKeyList != null) apiKeyList.Clear();
            if (gameSelectorList != null) gameSelectorList.Clear();
            
            if (loadingPage != null) loadingPage.style.display = DisplayStyle.None;
            SwapFlows(loginFlow);
        }
    }
}
#endif
