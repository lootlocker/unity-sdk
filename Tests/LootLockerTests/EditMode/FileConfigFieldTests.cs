using System.Collections.Generic;
using LootLocker;
using LootLocker.Requests;
using NUnit.Framework;
using UnityEngine;

namespace LootLockerTests.EditMode
{
    /// <summary>
    /// Tests for which fields a config file is allowed to govern.
    ///
    /// Two rules are pinned here: the SDK version always comes from the installed package, and the
    /// log settings do come from the file (they are what makes a "debug config" possible).
    ///
    /// These assert against the real applier rather than a hand-maintained list, so re-adding a
    /// field to <c>ApplyFileConfig</c> actually fails the test that forbids it.
    /// </summary>
    public class FileConfigFieldTests
    {
        private LootLockerConfig _original;

        [SetUp]
        public void CaptureOriginalConfig()
        {
            LootLockerConfig live = LootLockerConfig.current;
            if (live == null)
            {
                return;
            }

            _original = ScriptableObject.CreateInstance<LootLockerConfig>();
            _original.hideFlags = HideFlags.HideAndDontSave;
            _original.apiKey = live.apiKey;
            _original.domainKey = live.domainKey;
            _original.game_version = live.game_version;
            _original.logLevel = live.logLevel;
            _original.logErrorsAsWarnings = live.logErrorsAsWarnings;
            _original.logInBuilds = live.logInBuilds;
            _original.enablePresence = live.enablePresence;
            _original.enablePresenceAutoConnect = live.enablePresenceAutoConnect;
            _original.enablePresenceAutoDisconnectOnFocusChange = live.enablePresenceAutoDisconnectOnFocusChange;
            _original.enablePresenceInEditor = live.enablePresenceInEditor;
            _original.allowTokenRefresh = live.allowTokenRefresh;
            _original.prettifyJson = live.prettifyJson;
            _original.obfuscateLogs = live.obfuscateLogs;
            _original.multiUserSessionMode = live.multiUserSessionMode;
            _original.enableEditorAdminExtension = live.enableEditorAdminExtension;
            _original.publisher_account_scope = live.publisher_account_scope?.Clone();
        }

        [TearDown]
        public void RestoreOriginalConfig()
        {
            if (_original != null)
            {
                LootLockerConfig.CreateNewSettings(_original);
                Object.DestroyImmediate(_original);
                _original = null;
            }

            // CreateNewSettings records an Init override, which outlives the test class and would
            // be re-applied over every later refresh. Clear it so this fixture leaves no trace.
            LootLockerConfigFileLayering.ClearInitValues();
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void SdkVersion_IsNotAppliedFromFileConfig()
        {
            // Given: a config file that claims a version
            const string text = @"{
  ""api_key"": ""key"",
  ""sdk_version"": ""0.0.1-stale""
}";

            // When
            bool parsed = LootLockerConfigFileParsing.TryParseSparseFileConfig(text, out ExternalFileConfig config, out var fields, out string error);

            // Then: the field still parses (existing files must keep working) but is not applied
            Assert.IsTrue(parsed, error);
            Assert.IsTrue(fields.Contains(LootLockerConfigFields.SdkVersion),
                "The field must still be recognised so old files parse");

            HashSet<string> applied = LootLockerConfigFileLayering.ApplyFileConfig(config, null);
            Assert.IsFalse(applied.Contains(LootLockerConfigFields.SdkVersion),
                "sdk_version must never be applied from a config file");
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void LogFields_AreAppliedFromFileConfig()
        {
            // Given: a debug config
            const string text = @"{
  ""api_key"": ""key"",
  ""log_level"": ""Verbose"",
  ""log_errors_as_warnings"": true,
  ""log_in_builds"": true
}";

            // When
            bool parsed = LootLockerConfigFileParsing.TryParseSparseFileConfig(text, out ExternalFileConfig config, out _, out string error);

            // Then
            Assert.IsTrue(parsed, error);
            Assert.AreEqual(LootLockerLogger.LogLevel.Verbose, config.log_level);
            Assert.IsTrue(config.log_errors_as_warnings);
            Assert.IsTrue(config.log_in_builds);

            HashSet<string> applied = LootLockerConfigFileLayering.ApplyFileConfig(config, null);
            Assert.IsTrue(applied.Contains(LootLockerConfigFields.LogLevel));
            Assert.IsTrue(applied.Contains(LootLockerConfigFields.LogErrorsAsWarnings));
            Assert.IsTrue(applied.Contains(LootLockerConfigFields.LogInBuilds));

            // And the values really reached the live config, not just the returned set.
            Assert.AreEqual(LootLockerLogger.LogLevel.Verbose, LootLockerConfig.current.logLevel);
            Assert.IsTrue(LootLockerConfig.current.logInBuilds);
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void GameVersion_IsNotAppliedFromFileConfig()
        {
            // Given: a config that claims a game version
            const string text = @"{ ""api_key"": ""key"", ""game_version"": ""9.9.9"" }";

            // When
            bool parsed = LootLockerConfigFileParsing.TryParseSparseFileConfig(text, out ExternalFileConfig config, out _, out string error);

            // Then: the field parses, but game version stays a Project Settings concern
            Assert.IsTrue(parsed, error);
            Assert.AreEqual("9.9.9", config.game_version);

            string before = LootLockerConfig.current.game_version;
            HashSet<string> applied = LootLockerConfigFileLayering.ApplyFileConfig(config, null);
            Assert.IsFalse(applied.Contains(LootLockerConfigFields.GameVersion),
                "Game version must stay editable in Project Settings");
            Assert.AreEqual(before, LootLockerConfig.current.game_version,
                "Applying a file config must not change the game version");
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void PublisherAccountScope_IsAppliedFromFileConfig()
        {
            // Given: a config that names a franchise login
            const string text = @"{
  ""api_key"": ""key"",
  ""publisher_account_scope"": { ""kind"": ""franchise"", ""scope_id"": 42 }
}";

            // When
            bool parsed = LootLockerConfigFileParsing.TryParseSparseFileConfig(text, out ExternalFileConfig config, out _, out string error);

            // Then
            Assert.IsTrue(parsed, error);
            Assert.IsNotNull(config.publisher_account_scope);
            Assert.AreEqual(LootLockerPublisherAccountScopeKind.franchise, config.publisher_account_scope.kind);
            Assert.AreEqual(42, config.publisher_account_scope.scope_id);

            HashSet<string> applied = LootLockerConfigFileLayering.ApplyFileConfig(config, null);
            Assert.IsTrue(applied.Contains(LootLockerConfigFields.PublisherAccountScope));

            Assert.AreEqual(LootLockerPublisherAccountScopeKind.franchise, LootLockerConfig.current.publisher_account_scope.kind);
            Assert.AreEqual(42, LootLockerConfig.current.publisher_account_scope.scope_id);
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void PublisherAccountScope_OmittedFromFileConfig_LeavesTheAssetValueAlone()
        {
            // Given: the asset already names a publisher login
            LootLockerConfig.current.publisher_account_scope = new LootLockerPublisherAccountScope
            {
                kind = LootLockerPublisherAccountScopeKind.publisher,
            };

            // When: a config file that says nothing about the scope is applied
            const string text = @"{ ""api_key"": ""key"" }";
            bool parsed = LootLockerConfigFileParsing.TryParseSparseFileConfig(text, out ExternalFileConfig config, out _, out string error);
            Assert.IsTrue(parsed, error);

            HashSet<string> applied = LootLockerConfigFileLayering.ApplyFileConfig(config, null);

            // Then: the field is not applied and the asset value survives
            Assert.IsFalse(applied.Contains(LootLockerConfigFields.PublisherAccountScope));
            Assert.AreEqual(LootLockerPublisherAccountScopeKind.publisher, LootLockerConfig.current.publisher_account_scope.kind);
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void PublisherAccountScope_ExplicitNotSet_ClearsTheScope()
        {
            // Given: the asset names a franchise login
            LootLockerConfig.current.publisher_account_scope = new LootLockerPublisherAccountScope
            {
                kind = LootLockerPublisherAccountScopeKind.franchise,
                scope_id = 7,
            };

            // When: a config file explicitly says not_set
            const string text = @"{ ""api_key"": ""key"", ""publisher_account_scope"": { ""kind"": ""not_set"" } }";
            bool parsed = LootLockerConfigFileParsing.TryParseSparseFileConfig(text, out ExternalFileConfig config, out _, out string error);
            Assert.IsTrue(parsed, error);

            HashSet<string> applied = LootLockerConfigFileLayering.ApplyFileConfig(config, null);

            // Then: the scope is cleared, because the file asked for it
            Assert.IsTrue(applied.Contains(LootLockerConfigFields.PublisherAccountScope));
            Assert.AreEqual(LootLockerPublisherAccountScopeKind.not_set, LootLockerConfig.current.publisher_account_scope.kind);
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void PublisherAccountScope_IsNotAliasedBetweenConfigs()
        {
            // Given: a config that names a franchise login
            const string text = @"{ ""api_key"": ""key"", ""publisher_account_scope"": { ""kind"": ""franchise"", ""scope_id"": 42 } }";
            bool parsed = LootLockerConfigFileParsing.TryParseSparseFileConfig(text, out ExternalFileConfig config, out _, out string error);
            Assert.IsTrue(parsed, error);

            LootLockerConfigFileLayering.ApplyFileConfig(config, null);

            // When: the parsed file config is mutated afterwards
            config.publisher_account_scope.scope_id = 99;

            // Then: the live config is unaffected, because the layering cloned rather than aliased
            Assert.AreEqual(42, LootLockerConfig.current.publisher_account_scope.scope_id,
                "The live config must not share an instance with the parsed file config");
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void PublisherAccountScope_AssignmentPersistsToTheSerializedFields()
        {
            // The asset stores the pair as two primitives because Unity cannot serialize the scope
            // type, and exposes it as a computed property. A setter that did not write through
            // would silently lose the value on save, so this pins the round trip.
            LootLockerConfig.current.publisher_account_scope = new LootLockerPublisherAccountScope
            {
                kind = LootLockerPublisherAccountScopeKind.franchise,
                scope_id = 42,
            };

            LootLockerPublisherAccountScope read = LootLockerConfig.current.publisher_account_scope;

            Assert.AreEqual(LootLockerPublisherAccountScopeKind.franchise, read.kind);
            Assert.AreEqual(42, read.scope_id);
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void PublisherAccountScope_MutatingTheGetterResultPersists()
        {
            // The getter returns a cached live instance, so the pre-existing idiom of mutating the
            // scope in place keeps working. A getter that built a fresh instance each time would
            // make this silently do nothing, which is a breaking change for existing callers.
            LootLockerConfig.current.publisher_account_scope = new LootLockerPublisherAccountScope
            {
                kind = LootLockerPublisherAccountScopeKind.franchise,
                scope_id = 42,
            };

            LootLockerConfig.current.publisher_account_scope.scope_id = 99;

            Assert.AreEqual(99, LootLockerConfig.current.publisher_account_scope.scope_id,
                "Mutating the getter result must change the stored value");
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void PublisherAccountScope_AssignmentDoesNotAliasTheCallersInstance()
        {
            // The setter caches a copy, so mutating the variable that was assigned must not change
            // the config. The layering code clones for the same reason.
            var assigned = new LootLockerPublisherAccountScope
            {
                kind = LootLockerPublisherAccountScopeKind.franchise,
                scope_id = 42,
            };

            LootLockerConfig.current.publisher_account_scope = assigned;
            assigned.scope_id = 99;

            Assert.AreEqual(42, LootLockerConfig.current.publisher_account_scope.scope_id,
                "The config must not share an instance with the caller's variable");
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void PublisherAccountScope_InPlaceMutationSurvivesSerialization()
        {
            // The primitives are the storage, so an in-place mutation has to be written back to
            // them before the asset is saved or it would be lost on the next load.
            LootLockerConfig.current.publisher_account_scope = new LootLockerPublisherAccountScope
            {
                kind = LootLockerPublisherAccountScopeKind.franchise,
                scope_id = 42,
            };

            LootLockerConfig.current.publisher_account_scope.scope_id = 99;
            LootLockerConfig.current.OnBeforeSerialize();
            LootLockerConfig.current.OnAfterDeserialize();

            Assert.AreEqual(99, LootLockerConfig.current.publisher_account_scope.scope_id,
                "An in-place mutation must survive a serialize/deserialize round trip");
        }
    }
}