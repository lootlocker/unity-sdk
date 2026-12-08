#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using LootLocker.Requests;

namespace LootLocker.Admin
{
    /// <summary>
    /// Produces a config file for a chosen API key by asking the backend to render one.
    ///
    /// This is what makes the admin extension and file configs the same concept rather than two
    /// competing ones. When a file config governs the project, selecting a key cannot mean "write
    /// the asset" - the file would override it on the next refresh. Instead the extension asks the
    /// backend for a config file for that key, writes it next to the others, and selects it. The
    /// developer gets the key they clicked, and the file stays the single source of truth.
    ///
    /// The backend renders and encrypts the file with the same code path that builds a package, so
    /// the result is byte-identical to the config inside a generated package and needs no editing.
    /// </summary>
    internal static class LootLockerAdminConfigDownload
    {
        /// <summary>
        /// The SDK identifier the backend expects for Unity.
        /// </summary>
        internal const string UnitySdkIdentifier = "unity";

        /// <summary>
        /// Longest identifier the SDK accepts, matching
        /// <see cref="LootLockerConfigFileResolution.FileConfigIdPattern"/>.
        /// </summary>
        internal const int MaxConfigIdLength = 64;

        /// <summary>
        /// Builds the request body for the backend's config-only download.
        ///
        /// Pure: no Unity I/O, so it can be unit tested. Field names and value formats mirror the
        /// backend's <c>sdkPackageRequest</c>; in particular <c>log_level</c> is the lowercase enum
        /// name and <c>multi_user_session_mode</c> is the integer enum value.
        /// </summary>
        /// <param name="apiKey">The key the config should carry.</param>
        /// <param name="domainKey">The domain key for the game, or null.</param>
        /// <param name="sdkVersion">The installed SDK version. Required by the backend.</param>
        /// <param name="config">The settings to render into the file.</param>
        internal static string BuildRequestJson(string apiKey, string domainKey, string sdkVersion, LootLockerConfig config)
        {
            if (config == null)
            {
                return null;
            }

            var request = new Dictionary<string, object>
            {
                { "sdk", UnitySdkIdentifier },
                { "api_key", apiKey },
                { "config_only", true },
                { "sdk_version", sdkVersion },
                { "game_version", config.game_version },
                { "log_level", config.logLevel.ToString().ToLowerInvariant() },
                { "log_errors_as_warnings", config.logErrorsAsWarnings },
                { "log_in_builds", config.logInBuilds },
                { "prettify_json", config.prettifyJson },
                { "obfuscate_logs", config.obfuscateLogs },
                { "allow_token_refresh", config.allowTokenRefresh },
                { "enable_presence", config.enablePresence },
                { "enable_presence_auto_connect", config.enablePresenceAutoConnect },
                { "enable_presence_auto_disconnect_on_focus_change", config.enablePresenceAutoDisconnectOnFocusChange },
                { "enable_presence_in_editor", config.enablePresenceInEditor },
                { "enable_editor_admin_extension", config.enableEditorAdminExtension },
            };

            if (!string.IsNullOrEmpty(domainKey))
            {
                request["domain_key"] = domainKey;
            }

            // NotSet means "the SDK resolves it", which is not a value the backend should render.
            if (config.multiUserSessionMode != LootLockerMultiUserSessionMode.NotSet)
            {
                request["multi_user_session_mode"] = (int)config.multiUserSessionMode;
            }

            // An unset scope must render as nothing at all, not as a not_set value: the backend
            // writes what it is given, and a file carrying not_set would be indistinguishable from
            // one that names no login only by accident.
            if (config.publisher_account_scope != null
                && config.publisher_account_scope.kind != LootLockerPublisherAccountScopeKind.not_set)
            {
                var scope = new Dictionary<string, object>
                {
                    { "kind", config.publisher_account_scope.kind.ToString() },
                };

                // The scope id is only meaningful for a franchise login, and the backend refuses a
                // scope on the publisher login, so it is omitted rather than sent as zero.
                if (config.publisher_account_scope.kind == LootLockerPublisherAccountScopeKind.franchise)
                {
                    scope["scope_id"] = config.publisher_account_scope.scope_id;
                }

                request["publisher_account_scope"] = scope;
            }

            return LootLockerJson.SerializeObject(request);
        }

        /// <summary>
        /// Derives a config file identifier from a key's name, so the file is recognisable in the
        /// dropdown rather than an opaque hash.
        ///
        /// Pure: no Unity I/O, so it can be unit tested. The result always satisfies
        /// <see cref="LootLockerConfigFileResolution.FileConfigIdPattern"/>, or is null when the
        /// name has nothing usable in it.
        /// </summary>
        /// <param name="keyName">The API key's name, as shown in the console.</param>
        internal static string DeriveConfigId(string keyName)
        {
            if (string.IsNullOrEmpty(keyName))
            {
                return null;
            }

            var builder = new StringBuilder(keyName.Length);
            bool lastWasSeparator = false;

            foreach (char c in keyName)
            {
                bool allowed = (c >= 'a' && c <= 'z')
                    || (c >= 'A' && c <= 'Z')
                    || (c >= '0' && c <= '9')
                    || c == '.'
                    || c == '_'
                    || c == '-';

                if (allowed)
                {
                    builder.Append(c);
                    lastWasSeparator = false;
                }
                else if (!lastWasSeparator)
                {
                    // Collapse runs of unusable characters into one separator, so "dev key (eu)"
                    // becomes "dev-key-eu" rather than "dev-key--eu-".
                    builder.Append('-');
                    lastWasSeparator = true;
                }
            }

            string id = builder.ToString().Trim('-', '.');

            // The pattern requires the first character to be alphanumeric, so a name that starts
            // with punctuation has to lose it.
            int start = 0;
            while (start < id.Length && !IsAlphanumeric(id[start]))
            {
                start++;
            }

            id = id.Substring(start);

            if (id.Length > MaxConfigIdLength)
            {
                id = id.Substring(0, MaxConfigIdLength).TrimEnd('-', '.');
            }

            return LootLockerConfigFileResolution.IsValidFileConfigId(id) && id.Length > 0 ? id : null;
        }

        private static bool IsAlphanumeric(char c)
        {
            return (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9');
        }

        /// <summary>
        /// Derives a config identifier from the key value itself, for keys that have no name.
        ///
        /// Unnamed keys are common and all render as "Unnamed API Key", so naming the file after the
        /// label would give every one of them the same file. A short prefix of the key is still
        /// recognisable in the dropdown and is unique per key.
        /// </summary>
        internal static string DeriveConfigIdFromKey(string apiKey)
        {
            if (string.IsNullOrEmpty(apiKey))
            {
                return null;
            }

            // The environment prefix ("dev_" / "prod_") identifies nothing useful on its own, but it
            // is the readable part of the key, so keep it and take a short suffix for uniqueness.
            const int prefixLength = 8;
            string prefix = apiKey.Length > prefixLength ? apiKey.Substring(0, prefixLength) : apiKey;

            // The key is a credential. Only a short, non-secret prefix is used, and never the whole
            // value, so a config file name cannot become a way to read a key out of a repository.
            return DeriveConfigId($"key-{prefix}");
        }

        /// <summary>
        /// Absolute path of the config file for an identifier.
        /// </summary>
        internal static string ConfigFilePathForId(string id)
        {
            string fileName = LootLockerConfigFileResolution.GetConfigFileNameForId(id);
            return $"{LootLockerConfig.GetSdkRootAssetsPath(requireWritable: true)}/Resources/Config/{fileName}{LootLockerConfig.ConfigFileExtension}";
        }

        /// <summary>
        /// Picks an identifier that is not already taken by a config file with a different key.
        ///
        /// Reusing an existing file is only safe when it already holds the key being selected -
        /// otherwise the developer would silently lose the config they had. A collision appends
        /// <c>-2</c>, <c>-3</c>, and so on.
        /// </summary>
        /// <param name="preferredId">The identifier derived from the key name.</param>
        /// <param name="apiKey">The key the new config will carry.</param>
        internal static string FindAvailableConfigId(string preferredId, string apiKey)
        {
            if (string.IsNullOrEmpty(preferredId))
            {
                return null;
            }

            for (int suffix = 1; suffix < 1000; suffix++)
            {
                string candidate = suffix == 1
                    ? preferredId
                    : $"{TruncateForSuffix(preferredId, suffix)}-{suffix}";

                if (!LootLockerConfigFileResolution.IsValidFileConfigId(candidate) || candidate.Length == 0)
                {
                    continue;
                }

                string path = ConfigFilePathForId(candidate);
                if (!File.Exists(path))
                {
                    return candidate;
                }

                // The file exists. Reuse it only when it already carries this key, so selecting the
                // same key twice is idempotent instead of piling up numbered copies.
                if (ConfigFileHasKey(path, apiKey))
                {
                    return candidate;
                }
            }

            return null;
        }

        /// <summary>
        /// Shortens a base identifier so a numeric suffix still fits within the maximum length.
        ///
        /// Truncating the whole candidate instead would make every suffixed candidate identical to
        /// the base id once the base is already at the limit, so a collision could never be resolved
        /// and a long key name could never get a second config file.
        /// </summary>
        private static string TruncateForSuffix(string baseId, int suffix)
        {
            int room = MaxConfigIdLength - suffix.ToString(System.Globalization.CultureInfo.InvariantCulture).Length - 1;
            if (room <= 0)
            {
                return baseId;
            }

            return baseId.Length <= room
                ? baseId
                : baseId.Substring(0, room).TrimEnd('-', '.');
        }

        private static bool ConfigFileHasKey(string path, string apiKey)
        {
            try
            {
                string text = File.ReadAllText(path);
                return LootLockerConfigFileParsing.TryParseFileConfig(text, out ExternalFileConfig config, out _)
                    && config != null
                    && string.Equals(config.api_key, apiKey, StringComparison.Ordinal);
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// Writes a downloaded config payload to disk and selects it.
        /// </summary>
        /// <param name="id">The identifier to write.</param>
        /// <param name="payload">The base64-encrypted config, exactly as the backend returned it.</param>
        /// <param name="confirmOverrideReset">
        /// Whether selecting the new config should ask before deleting the local override file. The
        /// caller has already warned that overrides are baked into the new file, so it passes false.
        /// </param>
        /// <returns>True when the file was written and selected.</returns>
        internal static bool WriteAndSelect(string id, string payload, bool confirmOverrideReset = true)
        {
            if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(payload))
            {
                return false;
            }

            string path = ConfigFilePathForId(id);
            try
            {
                string directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                File.WriteAllText(path, payload);

                // Import synchronously: the selection below re-reads the file through
                // Resources.Load, which will not see it until the AssetDatabase has imported it.
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            }
            catch (Exception ex)
            {
                LootLockerLogger.Log($"Could not write the config file '{path}': {ex.Message}", LootLockerLogger.LogLevel.Error);
                return false;
            }

            return LootLockerConfigEditorWriter.SelectConfig(id, confirmOverrideReset);
        }

        /// <summary>
        /// The SDK version to stamp into a downloaded config.
        ///
        /// The backend rejects an empty version, and an empty version makes Unity's update checker
        /// report an update on every check, so this must resolve rather than fall back to "".
        /// </summary>
        /// <returns>The version, or null when it could not be determined.</returns>
        internal static string ResolveSdkVersion()
        {
            string version = LootLockerConfig.current != null ? LootLockerConfig.current.sdk_version : null;
            if (!string.IsNullOrEmpty(version) && version != "N/A")
            {
                return version;
            }

            // The Package Manager lookup is asynchronous, so on a cold editor start the version may
            // not be resolved yet. Read it straight from the package manifest instead of waiting.
            try
            {
                string manifestPath = $"{LootLockerConfig.GetSdkRootAssetsPath()}/package.json";
                if (File.Exists(manifestPath))
                {
                    var manifest = LootLockerJson.DeserializeObject<Dictionary<string, object>>(File.ReadAllText(manifestPath));
                    if (manifest != null && manifest.TryGetValue("version", out object value) && value != null)
                    {
                        string fromManifest = value.ToString();
                        if (!string.IsNullOrEmpty(fromManifest))
                        {
                            return fromManifest;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LootLockerLogger.Log($"Could not read the SDK version from package.json: {ex.Message}", LootLockerLogger.LogLevel.Warning);
            }

            return null;
        }
    }
}
#endif
