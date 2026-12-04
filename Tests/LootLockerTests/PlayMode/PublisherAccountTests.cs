using LootLocker;
using LootLocker.Requests;
using NUnit.Framework;

namespace LootLockerTests.PlayMode
{
    /// <summary>
    /// The publisher-account surface is exercised against the wire shapes the backend answers with, so the
    /// tests pin the contract without needing a mailbox or a live publisher login.
    /// </summary>
    public class PublisherAccountTests
    {
        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void PublisherAccount_DeserializingSession_MapsTheLoginItWasMintedThrough()
        {
            // Given
            const string json = "{\"token\":\"pub-token\",\"publisher_id\":42,\"scope_kind\":\"franchise\",\"scope_id\":7}";

            // When
            var response = LootLockerJson.DeserializeObject<LootLockerPublisherAccountSessionResponse>(json);

            // Then
            Assert.IsNotNull(response);
            Assert.AreEqual("pub-token", response.token);
            Assert.AreEqual(42, response.publisher_id);
            Assert.AreEqual(LootLockerPublisherAccountScopeKind.franchise, response.scope_kind);
            Assert.AreEqual(7, response.scope_id);
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void PublisherAccount_DeserializingExchange_MapsTheGameSession()
        {
            // Given: the exchange answers "token", not "session_token", and carries no progression.
            const string json = "{\"token\":\"game-token\",\"game_id\":1234,\"player_id\":1001,\"player_ulid\":\"01K8Q3KH8N4R2V6W3Z0P5M9XDT\",\"identity_id\":\"01K8Q3V6ZC9S2W4G7K3M8X0BQR\",\"is_new\":true}";

            // When
            var response = LootLockerJson.DeserializeObject<LootLockerPublisherAccountExchangeSessionResponse>(json);

            // Then
            Assert.IsNotNull(response);
            Assert.AreEqual("game-token", response.token);
            Assert.AreEqual(1234, response.game_id);
            Assert.AreEqual(1001, response.player_id);
            Assert.AreEqual("01K8Q3KH8N4R2V6W3Z0P5M9XDT", response.player_ulid);
            Assert.AreEqual("01K8Q3V6ZC9S2W4G7K3M8X0BQR", response.identity_id);
            Assert.IsTrue(response.is_new);
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void PublisherAccount_DeserializingSessionList_MapsGameSessions()
        {
            // Given
            const string json = "{\"sessions\":[{\"publisher_id\":42,\"scope_kind\":\"publisher\",\"scope_id\":42,\"game_sessions\":[{\"game_id\":1234,\"player_id\":1001,\"started_at\":\"2026-12-02T10:00:00Z\",\"last_seen\":\"2026-12-02T10:05:00Z\"}]}]}";

            // When
            var response = LootLockerJson.DeserializeObject<LootLockerPublisherAccountListSessionsResponse>(json);

            // Then
            Assert.IsNotNull(response.sessions);
            Assert.AreEqual(1, response.sessions.Length);
            Assert.AreEqual(42, response.sessions[0].publisher_id);
            Assert.AreEqual(LootLockerPublisherAccountScopeKind.publisher, response.sessions[0].scope_kind);
            Assert.AreEqual(1, response.sessions[0].game_sessions.Length);
            Assert.AreEqual(1234, response.sessions[0].game_sessions[0].game_id);
            Assert.AreEqual(1001, response.sessions[0].game_sessions[0].player_id);
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void PublisherAccount_DeserializingSessionListWithNoSessions_LeavesEmptyArray()
        {
            // Given
            const string json = "{\"sessions\":[]}";

            // When
            var response = LootLockerJson.DeserializeObject<LootLockerPublisherAccountListSessionsResponse>(json);

            // Then
            Assert.IsNotNull(response.sessions);
            Assert.AreEqual(0, response.sessions.Length);
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void PublisherAccount_DeserializingCompleteLease_MapsTheGameToReturnTo()
        {
            // Given
            const string json = "{\"game_id\":1234,\"is_new\":false}";

            // When
            var response = LootLockerJson.DeserializeObject<LootLockerPublisherAccountCompleteLeaseResponse>(json);

            // Then
            Assert.AreEqual(1234, response.game_id);
            Assert.IsFalse(response.is_new);
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void PublisherAccount_ScopeKind_SerializesToTheWireValue()
        {
            // The enum's member names are the wire values, so the inherent serialization is enough.
            Assert.AreEqual("\"publisher\"", LootLockerJson.SerializeObject(LootLockerPublisherAccountScopeKind.publisher));
            Assert.AreEqual("\"franchise\"", LootLockerJson.SerializeObject(LootLockerPublisherAccountScopeKind.franchise));
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void PublisherAccount_UnsetScope_OmitsBothFields()
        {
            // Given: the publisher login sends neither field, so the server applies its own default.
            var request = new LootLockerPublisherAccountLoginRequest
            {
                game_id = 1234,
                email = "player@example.com",
                password = "long-enough-password",
            };

            // When
            string json = LootLockerJson.SerializeObject(request);

            // Then
            StringAssert.DoesNotContain("scope_kind", json);
            StringAssert.DoesNotContain("scope_id", json);
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void PublisherAccount_FranchiseScope_SendsBothFields()
        {
            // Given
            var request = new LootLockerPublisherAccountLoginRequest
            {
                game_id = 1234,
                email = "player@example.com",
                password = "long-enough-password",
                scope_kind = LootLockerPublisherAccountScopeKind.franchise,
                scope_id = 7,
            };

            // When
            string json = LootLockerJson.SerializeObject(request);

            // Then
            StringAssert.Contains("\"scope_kind\":\"franchise\"", json);
            StringAssert.Contains("\"scope_id\":7", json);
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void PublisherAccount_ExchangeWithoutVersion_OmitsTheField()
        {
            // Given: the server refuses a version it cannot parse, so an absent version must not be sent empty.
            var request = new LootLockerPublisherAccountExchangeSessionRequest
            {
                game_id = 1234,
                token = "pub-token",
            };

            // When
            string json = LootLockerJson.SerializeObject(request);

            // Then
            StringAssert.DoesNotContain("game_version", json);
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void PublisherAccount_CompleteLeaseWithoutNonce_OmitsTheField()
        {
            // Given
            var request = new LootLockerPublisherAccountCompleteLeaseRequest
            {
                lease_code = "code",
                token = "pub-token",
            };

            // When
            string json = LootLockerJson.SerializeObject(request);

            // Then
            StringAssert.DoesNotContain("nonce", json);
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void PublisherAccount_LeaseWithoutLogin_OmitsBothFields()
        {
            // Given: a lease that names no login is completed from either tier and keeps the /connect redirect.
            var request = new LootLockerLeaseRemoteSessionRequest("title", "environment");

            // When
            string json = LootLockerJson.SerializeObject(request);

            // Then
            StringAssert.DoesNotContain("login_kind", json);
            StringAssert.DoesNotContain("login_scope_id", json);
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void PublisherAccount_FranchiseLease_SendsBothFields()
        {
            // Given
            var request = new LootLockerLeaseRemoteSessionRequest("title", "environment", null, LootLockerPublisherAccountScopeKind.franchise, 7);

            // When
            string json = LootLockerJson.SerializeObject(request);

            // Then
            StringAssert.Contains("\"login_kind\":\"franchise\"", json);
            StringAssert.Contains("\"login_scope_id\":7", json);
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void PublisherAccount_LoginAndStartSessionResponse_TakesTheSessionWhenThereIsOne()
        {
            // Given
            var login = new LootLockerPublisherAccountSessionResponse { success = true, statusCode = 200, token = "pub-token" };
            var session = new LootLockerPublisherAccountExchangeSessionResponse { success = false, statusCode = 409, text = "in flight" };

            // When
            var response = LootLockerPublisherAccountLoginAndStartSessionResponse.MakePublisherAccountLoginAndStartSessionResponse(login, session);

            // Then: the exchange is the later call, so its failure is the composite's.
            Assert.IsFalse(response.success);
            Assert.AreEqual(409, response.statusCode);
            Assert.AreEqual("in flight", response.text);
            Assert.AreSame(login, response.LoginResponse);
            Assert.AreSame(session, response.SessionResponse);
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void PublisherAccount_LoginAndStartSessionResponse_FallsBackToTheLoginWhenTheExchangeNeverRan()
        {
            // Given
            var login = new LootLockerPublisherAccountSessionResponse { success = false, statusCode = 401, text = "user_not_verified" };

            // When
            var response = LootLockerPublisherAccountLoginAndStartSessionResponse.MakePublisherAccountLoginAndStartSessionResponse(login, null);

            // Then
            Assert.IsFalse(response.success);
            Assert.AreEqual(401, response.statusCode);
            Assert.AreEqual("user_not_verified", response.text);
            Assert.IsNull(response.SessionResponse);
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void PublisherAccount_Platform_IsRepresented()
        {
            // The platform arrays are index-paired with a length assert in a static constructor, so a missing
            // entry throws on first use rather than at compile time.
            var representation = LootLockerAuthPlatform.GetPlatformRepresentation(LL_AuthPlatforms.PublisherAccount);

            Assert.AreEqual(LL_AuthPlatforms.PublisherAccount, representation.Platform);
            Assert.AreEqual("publisher_account", representation.PlatformString);
            Assert.AreEqual("Publisher Account", representation.PlatformFriendlyString);
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void PublisherAccount_Redaction_RemovesEveryCredentialField()
        {
            // Given: a signup body and a session answer, the two shapes that carry a credential.
            const string requestBody = "{\"game_api_key\":\"dev_abc123\",\"development_mode\":true,\"email\":\"player@example.com\",\"password\":\"long-enough-password\"}";
            const string responseBody = "{\"token\":\"pub-token\",\"publisher_id\":42,\"scope_kind\":\"publisher\",\"scope_id\":42}";

            // When
            string redactedRequest = LootLockerObfuscator.RedactCredentialFieldsForLogging(requestBody);
            string redactedResponse = LootLockerObfuscator.RedactCredentialFieldsForLogging(responseBody);

            // Then: the values are gone, the shape is kept so a log still shows which fields were sent.
            StringAssert.DoesNotContain("dev_abc123", redactedRequest);
            StringAssert.DoesNotContain("player@example.com", redactedRequest);
            StringAssert.DoesNotContain("long-enough-password", redactedRequest);
            StringAssert.Contains("\"game_api_key\":\"[redacted]\"", redactedRequest);
            StringAssert.Contains("\"email\":\"[redacted]\"", redactedRequest);
            StringAssert.Contains("\"password\":\"[redacted]\"", redactedRequest);

            StringAssert.DoesNotContain("pub-token", redactedResponse);
            StringAssert.Contains("\"token\":\"[redacted]\"", redactedResponse);
            StringAssert.Contains("\"publisher_id\":42", redactedResponse);
        }

        [Test, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public void PublisherAccount_Redaction_LeavesABodyWithoutCredentialsAlone()
        {
            // Given: a body that carries no credential field.
            const string json = "{\"game_id\":1234,\"is_new\":true}";

            // When
            string redacted = LootLockerObfuscator.RedactCredentialFieldsForLogging(json);

            // Then
            Assert.AreEqual(json, redacted);
        }
    }
}
