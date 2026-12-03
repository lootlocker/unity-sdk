using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEditor;

#if UNITY_EDITOR && UNITY_2021_3_OR_NEWER && !LOOTLOCKER_DISABLE_EDITOR_EXTENSION
using LootLocker.Admin;

namespace LootLocker.Extension
{
    public partial class LootLockerAdminExtension : EditorWindow
    {
        private const string NoneConfigOption = "(None — use Project Settings)";

        /// <summary>
        /// Fills in the config-file section of the settings flow.
        ///
        /// The extension can now produce config files, so it also has to show which one is in
        /// effect and let the developer switch. Without this the two windows would still disagree
        /// about where configs are managed, which is the conflict this work exists to remove.
        /// </summary>
        private void RefreshConfigFileSection()
        {
            if (configFileDropdown == null)
            {
                return;
            }

            List<LootLockerConfigFileResolution.FileConfigDescriptor> discovered = LootLockerConfigEditorWriter.DiscoveredConfigs;

            // Nothing to manage: a project without config files should look exactly like one that
            // never had any.
            if (discovered.Count == 0)
            {
                if (configFileSection != null) configFileSection.style.display = DisplayStyle.None;
                return;
            }

            if (configFileSection != null) configFileSection.style.display = DisplayStyle.Flex;

            string selectedId = LootLockerConfig.current != null ? LootLockerConfig.current.selectedFileConfigId : null;
            configFileDropdown.choices = BuildConfigChoices(selectedId, discovered);
            configFileDropdown.SetValueWithoutNotify(DescribeConfigSelection(selectedId, discovered));

            bool selectionMissing = !string.IsNullOrEmpty(selectedId) && !discovered.Exists(d => d.Id == selectedId);
            if (configFileMissingWarning != null)
            {
                if (selectionMissing)
                {
                    configFileMissingWarning.text =
                        $"The selected config '{selectedId}' is no longer available, so the settings stored in the config asset are being used.";
                    configFileMissingWarning.style.display = DisplayStyle.Flex;
                }
                else
                {
                    configFileMissingWarning.style.display = DisplayStyle.None;
                }
            }
        }

        /// <summary>
        /// Builds the dropdown entries. Invalid configs are listed with their reason so a broken file
        /// is visible, but selecting one is refused rather than silently ignored.
        /// </summary>
        private static List<string> BuildConfigChoices(string selectedId, List<LootLockerConfigFileResolution.FileConfigDescriptor> discovered)
        {
            var choices = new List<string> { NoneConfigOption };

            foreach (LootLockerConfigFileResolution.FileConfigDescriptor descriptor in discovered)
            {
                choices.Add(DescribeConfigChoice(descriptor));
            }

            if (!string.IsNullOrEmpty(selectedId) && !discovered.Exists(d => d.Id == selectedId))
            {
                choices.Add($"Missing: {selectedId}");
            }

            return choices;
        }

        /// <summary>
        /// The label for one config entry.
        ///
        /// Shared by the choice list and the selection handler so the two cannot disagree: the
        /// handler maps a label back to a descriptor, and a label built differently in each place
        /// meant an invalid entry could never be matched and its explanation was never shown.
        /// </summary>
        private static string DescribeConfigChoice(LootLockerConfigFileResolution.FileConfigDescriptor descriptor)
        {
            string label = DescribeConfigId(descriptor.Id);
            if (descriptor.State != LootLockerConfigFileResolution.FileConfigState.Valid)
            {
                label += $" — {descriptor.Reason}";
            }

            return label;
        }

        private static string DescribeConfigSelection(string selectedId, List<LootLockerConfigFileResolution.FileConfigDescriptor> discovered)
        {
            // Only "" is explicit none. null means auto-detect, which may well have resolved to the
            // legacy file - showing "(None)" there would misdescribe what is in effect.
            if (selectedId == "")
            {
                return NoneConfigOption;
            }

            if (selectedId == null)
            {
                string resolved = LootLockerConfig.GetResolvedFileConfigId();
                return string.IsNullOrEmpty(resolved)
                    ? "Auto-detect (no config file)"
                    : $"Auto-detect ({DescribeConfigId(resolved)})";
            }

            foreach (LootLockerConfigFileResolution.FileConfigDescriptor descriptor in discovered)
            {
                if (descriptor.Id == selectedId)
                {
                    return DescribeConfigId(descriptor.Id);
                }
            }

            return $"Missing: {selectedId}";
        }

        private static string DescribeConfigId(string id)
        {
            return string.IsNullOrEmpty(id) ? "Default (LootLockerConfig.bytes)" : id;
        }

        /// <summary>
        /// Handles a config selection from the dropdown.
        ///
        /// The dropdown shows labels, not identifiers, so the label is mapped back to an id here.
        /// An invalid config is refused with an explanation instead of being selected and failing
        /// later.
        /// </summary>
        private void OnConfigFileSelected(ChangeEvent<string> evt)
        {
            List<LootLockerConfigFileResolution.FileConfigDescriptor> discovered = LootLockerConfigEditorWriter.DiscoveredConfigs;

            if (evt.newValue == NoneConfigOption)
            {
                LootLockerConfigEditorWriter.SelectConfig("");
                LoadSettingsUI();
                return;
            }

            foreach (LootLockerConfigFileResolution.FileConfigDescriptor descriptor in discovered)
            {
                if (DescribeConfigChoice(descriptor) != evt.newValue)
                {
                    continue;
                }

                if (descriptor.State != LootLockerConfigFileResolution.FileConfigState.Valid)
                {
                    ShowPopup("Config file unusable", $"'{DescribeConfigId(descriptor.Id)}' cannot be used: {descriptor.Reason}");
                    LoadSettingsUI();
                    return;
                }

                LootLockerConfigEditorWriter.SelectConfig(descriptor.Id);
                LoadSettingsUI();
                return;
            }

            // Auto-detect or a missing entry: nothing to change, so put the label back.
            LoadSettingsUI();
        }

        private void OnConfigFileRefreshClick()
        {
            LootLockerConfigEditorWriter.ClearValidation();
            LootLockerConfigEditorWriter.InvalidateDiscovery();
            LootLockerConfigEditorWriter.RefreshFileConfigState();
            LoadSettingsUI();
        }
    }
}
#endif
