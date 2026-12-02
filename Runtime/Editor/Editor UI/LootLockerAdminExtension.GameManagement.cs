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
        public void CreateGameButtons()
        {
            if (gameSelectorList != null) gameSelectorList.Clear();

            var action = new Action(() =>
            {
                foreach (var game in gameData.Values)
                {
                    GameButtonTemplate(game, game.organisation_name);
                }
            });

            if (gameDataRefreshTime == null || 
                DateTime.Now >= gameDataRefreshTime.AddMinutes(gameDataCacheExpirationTimeMinutes) || 
                LootLockerEditorData.IsNewSession())
            {
                RefreshUserInformation(action);
            }
            else
            {
                action();
            }
        }

        public void GameButtonTemplate(LootLocker.Extension.DataTypes.Game game, string orgName)
        {
            Button button = new Button();
            button.style.flexDirection = FlexDirection.Column;
            button.name = game.id.ToString();
            button.AddToClassList("gameButton");

            Label gameTitle = new Label();
            gameTitle.text = game.name;
            gameTitle.name = "GameTitle";
            gameTitle.AddToClassList("gameButtonTitle");
            button.Add(gameTitle);

            Label gameOrg = new Label();
            gameOrg.text = orgName;
            gameOrg.name = "OrgTitle";
            gameOrg.AddToClassList("gameButtonOrgTitle");
            button.Add(gameOrg);

            button.clickable.clickedWithEventInfo += OnGameSelected;
            
            if (gameSelectorList != null) gameSelectorList.Add(button);
        }

        void APIKeyTemplate(KeyResponse key)
        {
            // Keys that cannot configure a game client are excluded, not shown and greyed out: a
            // server key is not a degraded choice, it is simply not one. Leaving it visible invites
            // the developer to select it and then explains at some later step why it did not work.
            if (!string.Equals(key.api_type, "game", StringComparison.Ordinal)) return;
            Button button = new Button();
            bool isLegacyKey = !(key.api_key.StartsWith("prod_") || key.api_key.StartsWith("dev_"));
            button.name = key.api_key;

            // Everything the config-file flow needs about this key, kept on the button. Reading it
            // back from the label would return the "Unnamed API Key" placeholder, and guessing the
            // game id from the selector is what made selecting a key fail with "does not belong to
            // this game": keys belong to the game in key.game_id, which is authoritative.
            button.userData = new AdminApiKeyInfo
            {
                api_key = key.api_key,
                name = key.name,
                game_id = key.game_id,
            };

            // Also cached by key value, because the button is only a source of truth while the key
            // list is rendered. The Settings flow can be opened without ever visiting the API Keys
            // tab, and it still needs to know which game a key belongs to.
            apiKeyInfoCache[key.api_key] = (AdminApiKeyInfo)button.userData;
            
            Label keyName = new Label();
            keyName.text = string.IsNullOrEmpty(key.name) ? "Unnamed API Key" : key.name;
            keyName.name = "KeyName";
            
            if (button.name == LootLockerConfig.current.apiKey)
            {
                button.style.borderRightColor = button.style.borderLeftColor = 
                    button.style.borderTopColor = button.style.borderBottomColor = new Color(0.094f, 0.749f, 0.352f, 1);
                button.style.backgroundColor = new StyleColor(new Color(0.2f, 0.5f, 0.2f, 1f));
            }
            
            if (isLegacyKey)
            {
                keyName.text = "Legacy key: " + keyName.text;
                button.AddToClassList("legacyApikey");
            }
            else
            {
                button.AddToClassList("apikey");
                button.tooltip = "Click to select this API key.";
            }

            // Registered for every key, including legacy ones, and the handler refuses what it
            // cannot do. There is no native "disabled button" here, and a legacy key that keeps its
            // highlighted state can still receive a bubbled click from its own label. Deciding in
            // one place means the refused case explains itself instead of doing nothing.
            button.clickable.clickedWithEventInfo += OnAPIKeySelected;
            
            keyName.AddToClassList("apikeyName");
            button.Add(keyName);
            
            if (apiKeyList != null) apiKeyList.Add(button);
        }

        void SwapNewSelectedKey()
        {
            if (apiKeyList == null) return;
            
            foreach (var element in apiKeyList.Children())
            {
                var key = element as Button;
                if (key == null) continue;
                
                if (key.name == LootLockerConfig.current.apiKey)
                {
                    key.style.borderRightColor = key.style.borderLeftColor = 
                        key.style.borderTopColor = key.style.borderBottomColor = new Color(0.094f, 0.749f, 0.352f, 1);
                    key.style.backgroundColor = new StyleColor(new Color(0.2f, 0.5f, 0.2f, 1f));
                }
                else
                {
                    key.style.backgroundColor = defaultButton;
                    key.style.borderRightColor = key.style.borderLeftColor = 
                        key.style.borderTopColor = key.style.borderBottomColor = defaultButton;
                }
            }
        }

        public void UpdateLicenseCountdownUI()
        {
            if (licenseCountdownContainer == null || licenseCountdownLabel == null || licenseCountdownIcon == null)
                return;

            int selectedGameId = LootLockerEditorData.GetSelectedGame();
            if (!gameData.ContainsKey(selectedGameId))
            {
                licenseCountdownContainer.style.display = DisplayStyle.None;
                return;
            }

            var game = gameData[selectedGameId];
            string trialEndDate = game.trial_end_date;
            if (string.IsNullOrEmpty(trialEndDate))
            {
                licenseCountdownContainer.style.display = DisplayStyle.None;
                return;
            }

            if (!System.DateTime.TryParse(trialEndDate, out var endDate))
            {
                licenseCountdownContainer.style.display = DisplayStyle.None;
                return;
            }

            var now = System.DateTime.UtcNow;
            int daysLeft = (endDate.Date - now.Date).Days;

            UpdateLicenseCountdownDisplay(daysLeft, endDate < now);
        }

        private void UpdateLicenseCountdownDisplay(int daysLeft, bool isExpired)
        {
            if (isExpired || daysLeft == 0)
            {
                string labelText = isExpired ? "Trial Expired" : "Trial ends today";
                SetLicenseCountdownExpired(labelText);
            }
            else if (daysLeft > 0 && daysLeft <= 10)
            {
                SetLicenseCountdownWarning(daysLeft);
            }
            else
            {
                licenseCountdownContainer.style.display = DisplayStyle.None;
            }
        }

        private void SetLicenseCountdownExpired(string labelText)
        {
            licenseCountdownLabel.text = labelText;
            licenseCountdownLabel.RemoveFromClassList("licenseCountdownLabel");
            licenseCountdownLabel.RemoveFromClassList("expired");
            licenseCountdownLabel.AddToClassList("licenseCountdownLabel");
            licenseCountdownLabel.AddToClassList("expired");
            licenseCountdownLabel.style.color = new Color(1f, 0.31f, 0.31f);
            licenseCountdownLabel.style.display = DisplayStyle.Flex;
            licenseCountdownIcon.image = EditorGUIUtility.IconContent("console.warnicon").image as Texture2D;
            licenseCountdownIcon.style.display = DisplayStyle.Flex;
            licenseCountdownContainer.style.display = DisplayStyle.Flex;
            licenseCountdownContainer.tooltip = "Click to manage your license";
            licenseCountdownContainer.RegisterCallback<MouseDownEvent>(LicenseCountdownContainerClick);
        }

        private void SetLicenseCountdownWarning(int daysLeft)
        {
            licenseCountdownLabel.text = $"Trial ends in {daysLeft} days";
            licenseCountdownLabel.RemoveFromClassList("expired");
            licenseCountdownLabel.AddToClassList("licenseCountdownLabel");
            licenseCountdownLabel.style.display = DisplayStyle.Flex;
            licenseCountdownIcon.image = EditorGUIUtility.IconContent("_Help").image as Texture2D;
            licenseCountdownIcon.style.display = DisplayStyle.Flex;
            licenseCountdownContainer.style.display = DisplayStyle.Flex;
            licenseCountdownContainer.tooltip = "Learn more about your license";
            licenseCountdownContainer.UnregisterCallback<MouseDownEvent>(LicenseCountdownContainerClick);
            licenseCountdownIcon.RegisterCallback<MouseDownEvent>(LicenseCountdownIconClick);
        }
    }
}
#endif
