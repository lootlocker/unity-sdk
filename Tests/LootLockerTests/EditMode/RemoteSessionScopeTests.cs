using LootLocker;
using LootLocker.Requests;
using NUnit.Framework;

namespace LootLockerTests.EditMode
{
    /// <summary>
    /// Pins the wire shape of the publisher account scope on a remote session lease.
    ///
    /// The acceptance criterion for lootlocker/index#1955 is that an unset scope is byte-identical
    /// to the pre-publisher-account request: neither <c>login_kind</c> nor <c>login_scope_id</c> may
    /// appear. These assert on the serialized body rather than on the properties, because the
    /// omission is what the server sees.
    /// </summary>
    public class RemoteSessionScopeTests
    {
        private static string Serialize(LootLockerLeaseRemoteSessionRequest request)
        {
            return LootLockerJson.SerializeObject(request);
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void UnsetScope_SendsNeitherField()
        {
            // Given: a lease that names no login
            var request = new LootLockerLeaseRemoteSessionRequest("title", "environment");

            // When
            string json = Serialize(request);

            // Then: the body is the pre-publisher-account body
            StringAssert.DoesNotContain("login_kind", json);
            StringAssert.DoesNotContain("login_scope_id", json);
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void PublisherScope_SendsKindOnly()
        {
            // Given: a lease that names the publisher login
            var request = new LootLockerLeaseRemoteSessionRequest(
                "title", "environment", null, LootLockerPublisherAccountScopeKind.publisher, 0);

            // When
            string json = Serialize(request);

            // Then
            StringAssert.Contains("\"login_kind\":\"publisher\"", json);
            StringAssert.DoesNotContain("login_scope_id", json);
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void FranchiseScope_SendsKindAndScopeId()
        {
            // Given: a lease that names a franchise login
            var request = new LootLockerLeaseRemoteSessionRequest(
                "title", "environment", null, LootLockerPublisherAccountScopeKind.franchise, 42);

            // When
            string json = Serialize(request);

            // Then
            StringAssert.Contains("\"login_kind\":\"franchise\"", json);
            StringAssert.Contains("\"login_scope_id\":42", json);
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void ScopeClone_IsIndependent()
        {
            // Given
            var original = new LootLockerPublisherAccountScope
            {
                kind = LootLockerPublisherAccountScopeKind.franchise,
                scope_id = 42,
            };

            // When
            LootLockerPublisherAccountScope copy = original.Clone();
            copy.scope_id = 99;

            // Then
            Assert.AreEqual(42, original.scope_id);
            Assert.AreEqual(LootLockerPublisherAccountScopeKind.franchise, copy.kind);
        }
    }
}
