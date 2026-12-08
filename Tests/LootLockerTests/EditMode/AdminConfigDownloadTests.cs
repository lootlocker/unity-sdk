using System.Collections.Generic;
using System.Text.RegularExpressions;
using LootLocker;
using LootLocker.Admin;
using LootLocker.Requests;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace LootLockerTests.EditMode
{
    /// <summary>
    /// Tests for the admin extension's config-file flow.
    ///
    /// The two pure pieces are pinned here: the request body the backend receives, and the config
    /// identifier derived from a key name. Both are easy to get subtly wrong (a wrong log-level
    /// casing or an identifier the SDK's own pattern rejects) and neither needs Unity I/O to test.
    /// </summary>
    public class AdminConfigDownloadTests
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
            LootLockerConfigFileLayering.CopyConfigValues(live, _original);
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

        #region DeriveConfigId

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void DeriveConfigId_KeepsSimpleNames()
        {
            Assert.AreEqual("prod", LootLockerAdminConfigDownload.DeriveConfigId("prod"));
            Assert.AreEqual("dev-ps5", LootLockerAdminConfigDownload.DeriveConfigId("dev-ps5"));
            Assert.AreEqual("v1.2.3", LootLockerAdminConfigDownload.DeriveConfigId("v1.2.3"));
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void DeriveConfigId_ReplacesUnusableCharacters()
        {
            Assert.AreEqual("dev-key-eu", LootLockerAdminConfigDownload.DeriveConfigId("dev key (eu)"));
            Assert.AreEqual("staging-eu-west", LootLockerAdminConfigDownload.DeriveConfigId("staging/eu west"));
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void DeriveConfigId_CollapsesRepeatedSeparators()
        {
            // A run of unusable characters must not become a run of dashes, or the name is ugly and
            // needlessly long.
            Assert.AreEqual("a-b", LootLockerAdminConfigDownload.DeriveConfigId("a   ///   b"));
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void DeriveConfigId_StripsLeadingPunctuation()
        {
            // The SDK's pattern requires an alphanumeric first character.
            Assert.AreEqual("prod", LootLockerAdminConfigDownload.DeriveConfigId("--prod"));
            Assert.AreEqual("prod", LootLockerAdminConfigDownload.DeriveConfigId("  prod"));
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void DeriveConfigId_ReturnsNullWhenNothingUsableRemains()
        {
            Assert.IsNull(LootLockerAdminConfigDownload.DeriveConfigId(""));
            Assert.IsNull(LootLockerAdminConfigDownload.DeriveConfigId(null));
            Assert.IsNull(LootLockerAdminConfigDownload.DeriveConfigId("///"));
            Assert.IsNull(LootLockerAdminConfigDownload.DeriveConfigId("   "));
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void DeriveConfigId_TruncatesToTheMaximumLength()
        {
            string longName = new string('a', 200);
            string id = LootLockerAdminConfigDownload.DeriveConfigId(longName);

            Assert.IsNotNull(id);
            Assert.LessOrEqual(id.Length, LootLockerAdminConfigDownload.MaxConfigIdLength);
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void DeriveConfigId_AlwaysProducesAnIdTheSdkAccepts()
        {
            // The identifier becomes part of a filename and is validated again on load, so a value
            // this method returns must never be rejected by the SDK's own pattern.
            string[] inputs =
            {
                "prod", "dev key (eu)", "  spaced  ", "a.b_c-d", "Ünïcödé", "123", "x",
                new string('z', 300), "a/b\\c:d*e?f\"g<h>i|j",
            };

            foreach (string input in inputs)
            {
                string id = LootLockerAdminConfigDownload.DeriveConfigId(input);
                if (id == null)
                {
                    continue;
                }

                Assert.IsTrue(LootLockerConfigFileResolution.IsValidFileConfigId(id),
                    $"'{input}' produced '{id}', which the SDK rejects.");
                Assert.IsNotEmpty(id);
            }
        }

        #endregion

        #region BuildRequestJson

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void BuildRequestJson_AsksForAConfigOnlyUnityDownload()
        {
            LootLockerConfig config = LootLockerConfig.current;

            string json = LootLockerAdminConfigDownload.BuildRequestJson("key_123", "domain", "8.4.0", config);
            Dictionary<string, object> parsed = LootLockerJson.DeserializeObject<Dictionary<string, object>>(json);

            Assert.IsNotNull(parsed);
            Assert.AreEqual("unity", parsed["sdk"]);
            Assert.AreEqual("key_123", parsed["api_key"]);
            Assert.AreEqual("domain", parsed["domain_key"]);
            Assert.AreEqual("8.4.0", parsed["sdk_version"]);
            Assert.AreEqual(true, parsed["config_only"]);
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void BuildRequestJson_WritesLogLevelAsTheLowercaseName()
        {
            // The backend's Unity vocabulary is lowercase ("verbose", "warning", ...). Sending the
            // C# enum name would be rejected, and the failure would only show up at download time.
            LootLockerConfig config = LootLockerConfig.current;
            config.logLevel = LootLockerLogger.LogLevel.Verbose;

            string json = LootLockerAdminConfigDownload.BuildRequestJson("key", null, "8.4.0", config);
            Dictionary<string, object> parsed = LootLockerJson.DeserializeObject<Dictionary<string, object>>(json);

            Assert.AreEqual("verbose", parsed["log_level"]);
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void BuildRequestJson_OmitsSessionModeWhenNotSet()
        {
            // NotSet means "the SDK resolves it", which is not a value the backend should render.
            LootLockerConfig config = LootLockerConfig.current;
            config.multiUserSessionMode = LootLockerMultiUserSessionMode.NotSet;

            string json = LootLockerAdminConfigDownload.BuildRequestJson("key", null, "8.4.0", config);
            Dictionary<string, object> parsed = LootLockerJson.DeserializeObject<Dictionary<string, object>>(json);

            Assert.IsFalse(parsed.ContainsKey("multi_user_session_mode"));
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void BuildRequestJson_WritesSessionModeAsAnInteger()
        {
            LootLockerConfig config = LootLockerConfig.current;
            config.multiUserSessionMode = LootLockerMultiUserSessionMode.ProfileSwitching;

            string json = LootLockerAdminConfigDownload.BuildRequestJson("key", null, "8.4.0", config);
            Dictionary<string, object> parsed = LootLockerJson.DeserializeObject<Dictionary<string, object>>(json);

            Assert.AreEqual(3L, System.Convert.ToInt64(parsed["multi_user_session_mode"]));
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void BuildRequestJson_OmitsDomainKeyWhenAbsent()
        {
            LootLockerConfig config = LootLockerConfig.current;

            string json = LootLockerAdminConfigDownload.BuildRequestJson("key", null, "8.4.0", config);
            Dictionary<string, object> parsed = LootLockerJson.DeserializeObject<Dictionary<string, object>>(json);

            Assert.IsFalse(parsed.ContainsKey("domain_key"));
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void BuildRequestJson_OmitsPublisherAccountScopeWhenNotSet()
        {
            // An unset scope must render as nothing at all, so the generated file is identical to
            // one produced before publisher accounts existed.
            LootLockerConfig config = LootLockerConfig.current;
            config.publisher_account_scope = new LootLockerPublisherAccountScope();

            string json = LootLockerAdminConfigDownload.BuildRequestJson("key", null, "8.4.0", config);
            Dictionary<string, object> parsed = LootLockerJson.DeserializeObject<Dictionary<string, object>>(json);

            Assert.IsFalse(parsed.ContainsKey("publisher_account_scope"));
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void BuildRequestJson_WritesPublisherScopeWithoutAScopeId()
        {
            // The backend refuses a scope id on the publisher login, so it must not be sent.
            LootLockerConfig config = LootLockerConfig.current;
            config.publisher_account_scope = new LootLockerPublisherAccountScope
            {
                kind = LootLockerPublisherAccountScopeKind.publisher,
                scope_id = 7,
            };

            string json = LootLockerAdminConfigDownload.BuildRequestJson("key", null, "8.4.0", config);
            Dictionary<string, object> parsed = LootLockerJson.DeserializeObject<Dictionary<string, object>>(json);

            var scope = (Dictionary<string, object>)parsed["publisher_account_scope"];
            Assert.AreEqual("publisher", scope["kind"]);
            Assert.IsFalse(scope.ContainsKey("scope_id"));
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void BuildRequestJson_WritesFranchiseScopeWithItsId()
        {
            LootLockerConfig config = LootLockerConfig.current;
            config.publisher_account_scope = new LootLockerPublisherAccountScope
            {
                kind = LootLockerPublisherAccountScopeKind.franchise,
                scope_id = 42,
            };

            string json = LootLockerAdminConfigDownload.BuildRequestJson("key", null, "8.4.0", config);
            Dictionary<string, object> parsed = LootLockerJson.DeserializeObject<Dictionary<string, object>>(json);

            var scope = (Dictionary<string, object>)parsed["publisher_account_scope"];
            Assert.AreEqual("franchise", scope["kind"]);
            Assert.AreEqual(42L, System.Convert.ToInt64(scope["scope_id"]));
        }

        #endregion

        #region Ownership

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void CanOverride_IsFalseForTheKeysThatIdentifyTheGame()
        {
            // A per-machine key override would mean the settings say one game and the build talks
            // to another, so these two are deliberately not overridable.
            Assert.IsFalse(LootLockerConfigEditorWriter.CanOverride(LootLockerConfigFields.ApiKey));
            Assert.IsFalse(LootLockerConfigEditorWriter.CanOverride(LootLockerConfigFields.DomainKey));
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void CanOverride_IsFalseForThePublisherAccountScope()
        {
            // The scope decides which login page a remote session QR code points at, so a
            // per-machine override would make a build behave differently from what is committed.
            Assert.IsFalse(LootLockerConfigEditorWriter.CanOverride(LootLockerConfigFields.PublisherAccountScope));
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void OverridableFieldsOnly_StripsThePublisherAccountScope()
        {
            // The override file is hand-editable, so the restriction has to be enforced where the
            // file is applied rather than only in the UI.
            var fields = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase)
            {
                LootLockerConfigFields.PublisherAccountScope,
                LootLockerConfigFields.LogLevel,
            };

            HashSet<string> allowed = LootLockerConfigFileLayering.OverridableFieldsOnly(fields);

            Assert.IsFalse(allowed.Contains(LootLockerConfigFields.PublisherAccountScope));
            Assert.IsTrue(allowed.Contains(LootLockerConfigFields.LogLevel));
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void CanOverride_IsTrueForOrdinarySettings()
        {
            Assert.IsTrue(LootLockerConfigEditorWriter.CanOverride(LootLockerConfigFields.LogLevel));
            Assert.IsTrue(LootLockerConfigEditorWriter.CanOverride(LootLockerConfigFields.LogInBuilds));
            Assert.IsTrue(LootLockerConfigEditorWriter.CanOverride(LootLockerConfigFields.AllowTokenRefresh));
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void IsGoverned_IsFalseWhenNoFileConfigIsActive()
        {
            // The no-conflict case: without a file config the asset owns everything, so nothing is
            // locked and the admin extension behaves exactly as it did before.
            Assert.IsFalse(LootLockerConfig.IsFileConfigActive);
            Assert.IsFalse(LootLockerConfigEditorWriter.IsGoverned(LootLockerConfigFields.LogLevel));
        }

        #endregion

        #region SetAuthoredValue

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void SetAuthoredValue_AppliesTheValueAndSurvivesAReload()
        {
            // This is the bug the admin extension had: it wrote the live config but not the authored
            // snapshot, so the next forced refresh reverted the edit.
            LootLockerConfig.current.logLevel = LootLockerLogger.LogLevel.Info;

            bool applied = LootLockerConfigEditorWriter.SetAuthoredValue(
                LootLockerConfigFields.LogLevel,
                LootLockerJson.SerializeObject(LootLockerLogger.LogLevel.Verbose.ToString()));

            Assert.IsTrue(applied);
            Assert.AreEqual(LootLockerLogger.LogLevel.Verbose, LootLockerConfig.current.logLevel);

            LootLockerConfig.RefreshFileConfigState(force: true);

            Assert.AreEqual(LootLockerLogger.LogLevel.Verbose, LootLockerConfig.current.logLevel,
                "A forced refresh must not revert a value the developer just authored.");
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void SetAuthoredValue_AppliesBooleans()
        {
            LootLockerConfig.current.logInBuilds = false;

            Assert.IsTrue(LootLockerConfigEditorWriter.SetAuthoredValue(LootLockerConfigFields.LogInBuilds, "true"));
            Assert.IsTrue(LootLockerConfig.current.logInBuilds);
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void SetAuthoredValue_RejectsAnUnknownField()
        {
            // The rejection is logged as an error, which Unity's test framework treats as a failure
            // unless the log is expected. Expecting it keeps the assertion meaningful: the test is
            // that the call reports failure, not that it stays quiet about it.
            LogAssert.Expect(LogType.Error, new Regex("'not_a_field' is not a config field"));

            Assert.IsFalse(LootLockerConfigEditorWriter.SetAuthoredValue("not_a_field", "true"));
        }

        #endregion
    }
}
