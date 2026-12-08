#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;

namespace LootLocker.Admin
{
    /// <summary>
    /// The one place that decides who owns a config setting, and the only place that writes the
    /// config asset.
    ///
    /// Both editor surfaces - Project Settings and the admin extension - go through this, because
    /// they used to implement the rules separately and drifted: the admin extension wrote straight
    /// to the asset and saved it, which silently committed values that an active file config then
    /// overrode. Keeping the rules here means a setting has exactly one owner no matter which
    /// window the developer is looking at.
    /// </summary>
    internal static class LootLockerConfigEditorWriter
    {
        #region Ownership

        /// <summary>
        /// True when a file config supplies this field's value and the developer has not overridden
        /// it locally, so the field is read-only in the editor.
        /// </summary>
        /// <param name="fieldName">JSON field name, see <see cref="LootLockerConfigFields"/>.</param>
        internal static bool IsGoverned(string fieldName)
        {
            return LootLockerConfig.IsFileConfigActive && !LootLockerConfig.IsLocallyOverridden(fieldName);
        }

        /// <summary>
        /// Whether a field may be overridden for this machine only.
        ///
        /// False for the API and domain keys: they identify which game the project talks to, so a
        /// silent per-machine override is a debugging trap rather than a convenience - the settings
        /// would say one game and the build would talk to another. Changing them is a deliberate
        /// act, done in the shared config or in Project Settings.
        /// </summary>
        internal static bool CanOverride(string fieldName)
        {
            return fieldName != LootLockerConfigFields.ApiKey
                && fieldName != LootLockerConfigFields.DomainKey
                && fieldName != LootLockerConfigFields.PublisherAccountScope;
        }

        /// <summary>
        /// True when the field's current value came from the local override file.
        /// </summary>
        internal static bool IsOverridden(string fieldName)
        {
            return LootLockerConfig.IsLocallyOverridden(fieldName);
        }

        /// <summary>
        /// Restores the admin session token if the config asset was reloaded from disk.
        ///
        /// <c>adminToken</c> is [NonSerialized], so any reload of the asset - an AssetDatabase.Refresh
        /// from a config import, a recompile, a domain reload - brings back a config with no token.
        /// The durable copy lives in editor prefs, so it is restored from there rather than lost.
        ///
        /// This is not a workaround for the config layering: it is the same restore the window already
        /// performs when it opens, applied wherever the in-memory copy can be dropped.
        /// </summary>
        internal static void RestoreAdminSession()
        {
            LootLockerConfig config = LootLockerConfig.current;
            if (config == null || !string.IsNullOrEmpty(config.adminToken))
            {
                return;
            }

            // LootLockerEditorData is compiled only for 2021.3+, because the admin extension it backs
            // does not exist before that. On older editors there is no session to restore, and
            // referencing the type would not compile.
#if UNITY_2021_3_OR_NEWER
            string token = LootLocker.Extension.LootLockerEditorData.GetAdminToken();
            if (!string.IsNullOrEmpty(token))
            {
                config.adminToken = token;
            }
#endif
        }

        /// <summary>
        /// Re-reads the config file state, restoring the admin session afterwards.
        ///
        /// A reload can drop the in-memory token, so editor-side callers use this rather than
        /// <see cref="LootLockerConfig.RefreshFileConfigState"/> directly.
        /// </summary>
        internal static void RefreshFileConfigState(bool force = true)
        {
            LootLockerConfig.RefreshFileConfigState(force);
            RestoreAdminSession();
        }

        /// <summary>
        /// True when this project is set up to use config files, whether or not one is resolved right
        /// now.
        ///
        /// Distinct from <see cref="LootLockerConfig.IsFileConfigActive"/>, which only says whether a
        /// file is in effect at this instant. That is false both for a project that never used configs
        /// and for one explicitly set to "None (use config asset)", and the two need opposite
        /// treatment: the first owns its settings in the asset, the second has opted into config files
        /// and must not have the asset written behind its back.
        ///
        /// Deliberately does not consult <see cref="DiscoveredConfigs"/>. Discovery reads every config
        /// file and, on its fallback path, calls AssetDatabase.Refresh - which reloads the config
        /// asset from disk and discards the in-memory admin token. Asking this question on a click
        /// would therefore sign the developer out, which is exactly the bug this method exists to
        /// avoid. The selection is the cheap, side-effect-free signal.
        /// </summary>
        internal static bool UsesFileConfigs()
        {
            return LootLockerConfig.IsFileConfigActive
                || LootLockerConfig.current == null
                || LootLockerConfig.current.selectedFileConfigId != null;
        }

        #endregion

        #region Editing

        /// <summary>
        /// Applies a value the developer just authored to the live config, and records it as
        /// authored so a later reload does not revert it.
        ///
        /// The value is applied through the same sparse-file path a config file uses rather than a
        /// second field-by-field switch, so there is only one mapping from JSON field name to
        /// config member and it cannot drift from the one the file loader uses.
        /// </summary>
        /// <param name="fieldName">JSON field name, see <see cref="LootLockerConfigFields"/>.</param>
        /// <param name="jsonValue">The value as JSON text, e.g. <c>"Verbose"</c> or <c>true</c>.</param>
        /// <returns>True when the value was applied.</returns>
        internal static bool SetAuthoredValue(string fieldName, string jsonValue)
        {
            if (string.IsNullOrEmpty(fieldName) || jsonValue == null || LootLockerConfig.current == null)
            {
                return false;
            }

            string json = "{\"" + fieldName + "\": " + jsonValue + "}";
            if (!LootLockerConfigFileParsing.TryParseSparseFileConfig(json, out ExternalFileConfig parsed, out _, out string error))
            {
                LootLockerLogger.Log($"Could not apply '{fieldName}' ({error}).", LootLockerLogger.LogLevel.Error);
                return false;
            }

            HashSet<string> applied = LootLockerConfigFileLayering.ApplyFileConfig(
                parsed,
                new HashSet<string>(StringComparer.OrdinalIgnoreCase) { fieldName });

            // The parser accepts any JSON object, so an unrecognised field name parses cleanly and
            // applies nothing. Reporting success there would let a typo look like it worked.
            if (!applied.Contains(fieldName))
            {
                LootLockerLogger.Log($"'{fieldName}' is not a config field this SDK can set.", LootLockerLogger.LogLevel.Error);
                return false;
            }

            // The developer just authored this value. Record it in the snapshot, or the next reload
            // would write the old value back over it.
            LootLockerConfigFileLayering.CommitAuthoredValue(fieldName);

            ClearValidation();
            return true;
        }

        /// <summary>
        /// Writes the current value of a field into the local override file, making it editable and
        /// pinning it to the value the developer is looking at.
        /// </summary>
        internal static bool OverrideField(string fieldName, string jsonValue)
        {
            if (!CanOverride(fieldName))
            {
                return false;
            }

            if (!LootLockerConfigFileLocalOverride.SetLocalOverrideField(fieldName, jsonValue))
            {
                return false;
            }

            ClearValidation();
            InvalidateDiscovery();
            RefreshFileConfigState();
            return true;
        }

        /// <summary>
        /// Removes one field from the local override file, restoring the shared value.
        /// </summary>
        internal static bool ResetOverride(string fieldName)
        {
            if (!LootLockerConfigFileLocalOverride.RemoveLocalOverrideField(fieldName))
            {
                return false;
            }

            ClearValidation();
            InvalidateDiscovery();
            RefreshFileConfigState();
            return true;
        }

        /// <summary>
        /// Persists an edited overridden field back to the override file.
        /// </summary>
        internal static bool PersistOverride(string fieldName, string jsonValue)
        {
            if (!LootLockerConfigFileLocalOverride.SetLocalOverrideField(fieldName, jsonValue))
            {
                return false;
            }

            RefreshFileConfigState();
            return true;
        }

        /// <summary>
        /// Saves the authored values of the config asset.
        ///
        /// The live asset holds whatever a file config applied, so saving it directly would copy a
        /// file config's api_key into the committed config. Restoring the authored values first is
        /// what makes this safe, and is why this is the only method allowed to call
        /// <see cref="AssetDatabase.SaveAssets"/> for the config.
        /// </summary>
        internal static void SaveAuthored()
        {
            LootLockerConfig config = LootLockerConfig.current;
            if (config == null)
            {
                return;
            }

            LootLockerConfigFileLayering.RestoreAssetValues();
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();

            // Restoring the authored values dropped whatever the file layers had applied, so put
            // them back. Without this the live config would silently lose the file config's values
            // until the next reload.
            RefreshFileConfigState();
        }

        #endregion

        #region Config selection

        /// <summary>
        /// Cached result of the last discovery. Discovery lists folders, reads and parses every
        /// config file, and may fall back to the AssetDatabase, so running it on every repaint is
        /// far too expensive. Invalidated explicitly whenever something could have changed.
        /// </summary>
        private static List<LootLockerConfigFileResolution.FileConfigDescriptor> _discoveredConfigs;

        /// <summary>
        /// The config files currently on disk, classified. Cached until <see cref="InvalidateDiscovery"/>.
        ///
        /// Discovery can fall through <c>ReadConfigFileText</c> to <c>AssetDatabase.Refresh()</c>,
        /// which reloads the config asset and drops the [NonSerialized] admin token. The session is
        /// restored afterwards so that merely listing config files cannot sign the developer out.
        /// </summary>
        internal static List<LootLockerConfigFileResolution.FileConfigDescriptor> DiscoveredConfigs
        {
            get
            {
                if (_discoveredConfigs == null)
                {
                    _discoveredConfigs = LootLockerConfig.DiscoverFileConfigsForEditor();
                    RestoreAdminSession();
                }

                return _discoveredConfigs;
            }
        }

        /// <summary>
        /// Drops the cached discovery so the next read re-reads the config folder.
        /// </summary>
        internal static void InvalidateDiscovery()
        {
            _discoveredConfigs = null;
        }

        /// <summary>
        /// Selects a config file, or <c>""</c> for none and <c>null</c> for auto-detect.
        /// </summary>
        /// <param name="id">The identifier to select.</param>
        /// <param name="confirmOverrideReset">
        /// Whether to ask before deleting the local override file. Callers that have already
        /// explained the consequence in their own confirmation pass false, so the developer is not
        /// asked the same question twice.
        /// </param>
        /// <returns>False when the developer cancelled.</returns>
        internal static bool SelectConfig(string id, bool confirmOverrideReset = true)
        {
            // An override written against one config is meaningless against another, so switching
            // configs clears it. Confirm first: silently deleting a developer's local tweaks would
            // be worse than the stale value.
            if (confirmOverrideReset
                && LootLockerConfig.LocalOverrideExists()
                && !EditorUtility.DisplayDialog(
                    "Switch config and reset local overrides?",
                    "Switching config file deletes the local override file (excluded from version control), because an override written for one config does not apply to another.",
                    "Switch and reset", "Cancel"))
            {
                return false;
            }

            if (LootLockerConfig.LocalOverrideExists())
            {
                LootLockerConfigFileLocalOverride.DeleteLocalOverride();
            }

            // Save only the selection. The live asset already holds the values applied from the
            // previous config, so marking it dirty here would write those values into the committed
            // config. Restore the authored values first, then persist the id.
            LootLockerConfigFileLayering.RestoreAssetValues();
            LootLockerConfig.current.selectedFileConfigId = id;
            EditorUtility.SetDirty(LootLockerConfig.current);
            AssetDatabase.SaveAssets();

            // The previous validation result described a different key, so it is now meaningless.
            ClearValidation();
            InvalidateDiscovery();

            RefreshFileConfigState();
            return true;
        }

        #endregion

        #region Validation

        private static LootLockerConfigValidationResult? _validationResult;
        private static bool _validationInProgress;

        /// <summary>
        /// Incremented whenever the effective configuration changes. A validation callback captures
        /// the value it started with and discards its result if the generation has moved on, so a
        /// slow request for the previous key cannot overwrite the result for the current one.
        /// </summary>
        private static int _validationGeneration;

        /// <summary>
        /// The last validation result, or null when nothing has been validated since the effective
        /// configuration last changed.
        /// </summary>
        internal static LootLockerConfigValidationResult? ValidationResult => _validationResult;

        /// <summary>
        /// True while a validation request is in flight.
        /// </summary>
        internal static bool ValidationInProgress => _validationInProgress;

        /// <summary>
        /// Discards the last validation result. Called whenever the effective configuration
        /// changes, because a result describing the previous key is misleading.
        /// </summary>
        internal static void ClearValidation()
        {
            _validationResult = null;
            _validationInProgress = false;
            _validationGeneration++;
        }

        /// <summary>
        /// Validates whatever is currently applied (<see cref="LootLockerConfig.current"/>), not an
        /// arbitrary unselected config, so it is independent of file config selection.
        /// </summary>
        internal static void ValidateCurrentConfig()
        {
            string apiKey = LootLockerConfig.current?.apiKey;
            if (string.IsNullOrEmpty(apiKey))
            {
                _validationResult = LootLockerConfigValidation.Classify(null, apiKey);
                return;
            }

            _validationInProgress = true;
            _validationResult = null;

            int generation = _validationGeneration;

            LootLocker.Requests.LootLockerSDKManager.GetGameInfo(response =>
            {
                // The user switched config or reset an override while this request was in flight.
                // Writing the result now would show a verdict for a key that is no longer in
                // effect, which is exactly what ClearValidation was meant to prevent.
                if (generation != _validationGeneration)
                {
                    return;
                }

                _validationResult = LootLockerConfigValidation.Classify(response, apiKey);
                _validationInProgress = false;
            });
        }

        #endregion
    }
}
#endif
