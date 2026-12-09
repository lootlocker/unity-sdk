using System;
using System.Collections.Generic;
using LootLocker.Requests;

namespace LootLocker.Requests
{
    /// <summary>
    /// The login a publisher-account request is made through, and the login a remote-session
    /// lease names.
    ///
    /// A publisher account spans every game of a publisher. The player signs up or signs in
    /// once, receives a publisher session, and exchanges it for a normal game session in
    /// whichever of the publisher's games they are playing. A publisher can also run named
    /// franchise logins beneath its own, each covering a subset of its games.
    ///
    /// <see cref="not_set"/> names no login. That is the behaviour every game had before
    /// publisher accounts existed: a lease that names no login may be completed by any login and
    /// its redirect stays on /connect.
    ///
    /// The member names are the wire values, so the enum serializes as-is and an unset value is
    /// omitted by the <c>ShouldSerialize</c> helpers rather than sent as a name.
    /// </summary>
    public enum LootLockerPublisherAccountScopeKind
    {
        /// <summary>Name no login. Any login may complete a lease that names none.</summary>
        not_set = 0,
        /// <summary>The publisher's own login. Takes no scope id.</summary>
        publisher = 1,
        /// <summary>One franchise login of the publisher. Requires a scope id.</summary>
        franchise = 2,
    }

    /// <summary>
    /// The optional pair that names the login a publisher-account request is made through.
    /// Omit it for the publisher login.
    ///
    /// Properties rather than fields: this type is deserialized from the config file by
    /// ZeroDepJson, which enumerates members through TypeDescriptor and therefore only sees
    /// properties. The config asset stores the same pair as two primitives instead, because Unity
    /// only serializes fields - one type cannot satisfy both, so the asset keeps the primitives
    /// and exposes this type as a computed property.
    /// </summary>
    [Serializable]
    public class LootLockerPublisherAccountScope
    {
        /// <summary>Which login the request is for.</summary>
        public LootLockerPublisherAccountScopeKind kind { get; set; } = LootLockerPublisherAccountScopeKind.not_set;

        /// <summary>
        /// The account scope id of a franchise login. Required when <see cref="kind"/> is
        /// <see cref="LootLockerPublisherAccountScopeKind.franchise"/>, rejected otherwise.
        /// </summary>
        public long scope_id { get; set; }

        /// <summary>
        /// A copy of this scope.
        ///
        /// The type is a mutable class, so the config layering has to clone rather than assign:
        /// the authored snapshot and the live config would otherwise share one instance, and an
        /// edit to either would silently change the other.
        /// </summary>
        public LootLockerPublisherAccountScope Clone()
        {
            return new LootLockerPublisherAccountScope { kind = kind, scope_id = scope_id };
        }

        /// <summary>
        /// The scope with its id cleared unless the kind is a franchise login.
        ///
        /// The lease serializer omits <c>login_scope_id</c> only when it is zero, so a stale id
        /// left over from a previous franchise choice would be sent alongside a publisher login -
        /// which the backend refuses. Normalising here keeps that invariant in one place rather
        /// than at every assignment.
        /// </summary>
        public LootLockerPublisherAccountScope Normalized()
        {
            return new LootLockerPublisherAccountScope
            {
                kind = kind,
                scope_id = kind == LootLockerPublisherAccountScopeKind.franchise ? scope_id : 0,
            };
        }
    }

    //==================================================
    // Request Definitions
    //==================================================

    /// <summary>
    /// The fields every publisher-account sign-in body carries to name its login.
    /// </summary>
    public abstract class LootLockerPublisherAccountScopedRequest
    {
        /// <summary>
        /// Which login the request is for. <see cref="LootLockerPublisherAccountScopeKind.not_set"/>
        /// omits the field, which names the publisher login.
        /// </summary>
        public LootLockerPublisherAccountScopeKind scope_kind { get; set; } = LootLockerPublisherAccountScopeKind.not_set;

        /// <summary>The account scope id of a franchise login. Omitted when zero.</summary>
        public long scope_id { get; set; }

        /// <summary>Whether to send <see cref="scope_kind"/>.</summary>
        public bool ShouldSerializescope_kind() => scope_kind != LootLockerPublisherAccountScopeKind.not_set;

        /// <summary>
        /// Whether to send <see cref="scope_id"/>.
        ///
        /// The id is only meaningful for a franchise login, and the backend refuses a scope on any
        /// other login. Gating on the kind as well as the value means a stale id left over from a
        /// previous franchise choice can never be sent alongside a publisher login, whatever the
        /// caller did to the scope it passed in.
        /// </summary>
        public bool ShouldSerializescope_id() =>
            scope_id != 0 && scope_kind == LootLockerPublisherAccountScopeKind.franchise;
    }

    /// <summary>
    /// Registers a publisher account for the publisher that owns the configured game.
    /// </summary>
    public class LootLockerPublisherAccountSignUpRequest : LootLockerPublisherAccountScopedRequest
    {
        /// <summary>The game API key, taken from the configured game. The publisher is resolved from it.</summary>
        public string game_api_key => LootLockerConfig.current?.apiKey;

        /// <summary>The prod environment is effectively dead, so this is always the development game.</summary>
        public bool development_mode => true;

        /// <summary>The account email address. Trimmed and lowercased by the server.</summary>
        public string email { get; set; }

        /// <summary>The account password. 8 to 72 bytes.</summary>
        public string password { get; set; }
    }

    /// <summary>
    /// Signs in to a publisher account and issues a publisher session.
    /// </summary>
    public class LootLockerPublisherAccountLoginRequest : LootLockerPublisherAccountScopedRequest
    {
        /// <summary>The legacy id of any game owned by the publisher.</summary>
        public long game_id { get; set; }

        /// <summary>The account email address.</summary>
        public string email { get; set; }

        /// <summary>The account password. 8 to 72 bytes.</summary>
        public string password { get; set; }
    }

    /// <summary>
    /// Mails a verification link to a publisher account.
    /// </summary>
    public class LootLockerPublisherAccountRequestVerificationRequest : LootLockerPublisherAccountScopedRequest
    {
        /// <summary>The legacy id of any game owned by the publisher.</summary>
        public long game_id { get; set; }

        /// <summary>The account email address.</summary>
        public string email { get; set; }
    }

    /// <summary>
    /// Spends the token from a verification link.
    /// </summary>
    public class LootLockerPublisherAccountConfirmVerificationRequest
    {
        /// <summary>The single-use token from the emailed link.</summary>
        public string token { get; set; }
    }

    /// <summary>
    /// Mails a password reset link to a publisher account.
    /// </summary>
    public class LootLockerPublisherAccountRequestPasswordResetRequest : LootLockerPublisherAccountScopedRequest
    {
        /// <summary>The legacy id of any game owned by the publisher.</summary>
        public long game_id { get; set; }

        /// <summary>The account email address.</summary>
        public string email { get; set; }
    }

    /// <summary>
    /// Spends the token from a password reset link and replaces the password.
    /// </summary>
    public class LootLockerPublisherAccountConfirmPasswordResetRequest
    {
        /// <summary>The single-use token from the emailed link.</summary>
        public string token { get; set; }

        /// <summary>The new password. 8 to 72 bytes.</summary>
        public string password { get; set; }
    }

    /// <summary>
    /// Mails a sign-in link, creating the account when the mailbox has none.
    /// </summary>
    public class LootLockerPublisherAccountRequestMagicLinkRequest : LootLockerPublisherAccountScopedRequest
    {
        /// <summary>The game API key, taken from the configured game. The publisher is resolved from it.</summary>
        public string game_api_key => LootLockerConfig.current?.apiKey;

        /// <summary>The prod environment is effectively dead, so this is always the development game.</summary>
        public bool development_mode => true;

        /// <summary>The account email address.</summary>
        public string email { get; set; }
    }

    /// <summary>
    /// Spends the token from a magic link and answers a publisher session.
    /// </summary>
    public class LootLockerPublisherAccountConfirmMagicLinkRequest
    {
        /// <summary>The single-use token from the emailed link.</summary>
        public string token { get; set; }
    }

    /// <summary>
    /// Exchanges a publisher session for a game session.
    /// </summary>
    public class LootLockerPublisherAccountExchangeSessionRequest
    {
        /// <summary>The legacy id of the game to open a player session in.</summary>
        public long game_id { get; set; }

        /// <summary>The publisher session token from login.</summary>
        public string token { get; set; }

        /// <summary>
        /// The game version recorded on the player session. Optional: the server refuses a version it
        /// cannot parse, so an unset version is omitted rather than sent empty.
        /// </summary>
        public string game_version { get; set; }

        /// <summary>Whether to send <see cref="game_version"/>.</summary>
        public bool ShouldSerializegame_version() => !string.IsNullOrEmpty(game_version);
    }

    /// <summary>
    /// Revokes a publisher session and every game session it minted.
    /// </summary>
    public class LootLockerPublisherAccountRevokeSessionRequest
    {
        /// <summary>The publisher session token from login.</summary>
        public string token { get; set; }
    }

    /// <summary>
    /// Lists the caller's live publisher sessions.
    /// </summary>
    public class LootLockerPublisherAccountListSessionsRequest
    {
        /// <summary>The publisher session token from login.</summary>
        public string token { get; set; }
    }

    /// <summary>
    /// Deletes the account that owns the publisher session.
    /// </summary>
    public class LootLockerPublisherAccountDeleteAccountRequest
    {
        /// <summary>The publisher session token from login.</summary>
        public string token { get; set; }
    }

    /// <summary>
    /// Completes a remote-login lease with a signed-in publisher session.
    /// </summary>
    public class LootLockerPublisherAccountCompleteLeaseRequest
    {
        /// <summary>The lease code the redirect URL carried.</summary>
        public string lease_code { get; set; }

        /// <summary>The publisher session token from login.</summary>
        public string token { get; set; }

        /// <summary>
        /// Optional cross-check. When present it must be the lease's nonce. Omitted when null
        /// or empty.
        /// </summary>
        public string nonce { get; set; }

        /// <summary>Whether to send <see cref="nonce"/>.</summary>
        public bool ShouldSerializenonce() => !string.IsNullOrEmpty(nonce);
    }

    //==================================================
    // Response Definitions
    //==================================================

    /// <summary>
    /// The answer to a successful signup. The body does not vary, so it says nothing about
    /// whether the address was already registered.
    /// </summary>
    public class LootLockerPublisherAccountSignUpResponse : LootLockerResponse
    {
    }

    /// <summary>
    /// A publisher session: the token, the publisher it acts for, and the login it was minted
    /// through.
    /// </summary>
    public class LootLockerPublisherAccountSessionResponse : LootLockerResponse
    {
        /// <summary>
        /// The opaque publisher session token. Send it on exchange, revoke, list, delete and
        /// lease. Never log it.
        /// </summary>
        public string token { get; set; }

        /// <summary>The organisation id the session acts for.</summary>
        public long publisher_id { get; set; }

        /// <summary>The login the session acts for.</summary>
        public LootLockerPublisherAccountScopeKind scope_kind { get; set; }

        /// <summary>
        /// The organisation id for a publisher session, the account scope id for a franchise
        /// session.
        /// </summary>
        public long scope_id { get; set; }
    }

    /// <summary>
    /// The game session a publisher session was exchanged for.
    /// </summary>
    public class LootLockerPublisherAccountExchangeSessionResponse : LootLockerResponse
    {
        /// <summary>The game session token.</summary>
        public string token { get; set; }

        /// <summary>The game the session belongs to.</summary>
        public long game_id { get; set; }

        /// <summary>The legacy player id.</summary>
        public long player_id { get; set; }

        /// <summary>The player's ULID.</summary>
        public string player_ulid { get; set; }

        /// <summary>The identity ULID that joins this player to the publisher account.</summary>
        public string identity_id { get; set; }

        /// <summary>True when the player was created by this exchange.</summary>
        public bool is_new { get; set; }
    }

    /// <summary>
    /// One game session a publisher session minted.
    /// </summary>
    public class LootLockerPublisherAccountGameSession
    {
        /// <summary>The game the session belongs to.</summary>
        public long game_id { get; set; }

        /// <summary>The legacy player id.</summary>
        public long player_id { get; set; }

        /// <summary>The game session's start time, as the session store wrote it.</summary>
        public DateTime started_at { get; set; }

        /// <summary>The last time the game session was touched.</summary>
        public DateTime last_seen { get; set; }
    }

    /// <summary>
    /// One live publisher session of the caller.
    /// </summary>
    public class LootLockerPublisherAccountSession
    {
        /// <summary>The publisher the session belongs to.</summary>
        public long publisher_id { get; set; }

        /// <summary>The scope kind stamped on the session at login.</summary>
        public LootLockerPublisherAccountScopeKind scope_kind { get; set; }

        /// <summary>The publisher id for a publisher scope, the franchise scope id otherwise.</summary>
        public long scope_id { get; set; }

        /// <summary>The live game sessions this publisher session minted.</summary>
        public LootLockerPublisherAccountGameSession[] game_sessions { get; set; }
    }

    /// <summary>
    /// The caller's live publisher sessions.
    /// </summary>
    public class LootLockerPublisherAccountListSessionsResponse : LootLockerResponse
    {
        /// <summary>One entry per live publisher session of the caller's identity.</summary>
        public LootLockerPublisherAccountSession[] sessions { get; set; }
    }

    /// <summary>
    /// The answer to completing a remote-login lease.
    /// </summary>
    public class LootLockerPublisherAccountCompleteLeaseResponse : LootLockerResponse
    {
        /// <summary>The game the lease belongs to: the game to return to.</summary>
        public long game_id { get; set; }

        /// <summary>True when completing the lease created this player.</summary>
        public bool is_new { get; set; }
    }

    /// <summary>
    /// The nested answer to logging in to a publisher account and starting a game session.
    /// The top properties give the complete success condition and eventual error data. Nested
    /// inside are the specific responses of the two composite calls.
    /// </summary>
    [Serializable]
    public class LootLockerPublisherAccountLoginAndStartSessionResponse : LootLockerResponse
    {
        /// <summary>The publisher session, or null when the login failed.</summary>
        public LootLockerPublisherAccountSessionResponse LoginResponse { get; set; }

        /// <summary>The game session, or null when the login or the exchange failed.</summary>
        public LootLockerPublisherAccountExchangeSessionResponse SessionResponse { get; set; }

        /// <summary>
        /// Builds the nested answer from the two composite responses, taking the top-level
        /// success and error data from the session when there is one and from the login otherwise.
        /// </summary>
        public static LootLockerPublisherAccountLoginAndStartSessionResponse MakePublisherAccountLoginAndStartSessionResponse(
            LootLockerPublisherAccountSessionResponse loginResponse, LootLockerPublisherAccountExchangeSessionResponse sessionResponse)
        {
            if (loginResponse == null && sessionResponse == null)
            {
                return new LootLockerPublisherAccountLoginAndStartSessionResponse();
            }

            return new LootLockerPublisherAccountLoginAndStartSessionResponse
            {
                statusCode = sessionResponse?.statusCode ?? loginResponse.statusCode,
                success = sessionResponse?.success ?? loginResponse.success,
                errorData = sessionResponse?.errorData ?? loginResponse?.errorData,
                EventId = sessionResponse?.EventId ?? loginResponse?.EventId,
                text = sessionResponse?.text ?? loginResponse?.text,
                LoginResponse = loginResponse,
                SessionResponse = sessionResponse,
            };
        }
    }
}

namespace LootLocker
{
    public partial class LootLockerAPIManager
    {
        /// <summary>
        /// The legacy game id of the configured game, resolved once per API key.
        /// The publisher-account doors that read an account name their game by legacy id, and
        /// the SDK has never exposed that concept. It is resolved from the configured API key
        /// through <c>POST /game/info/v1</c> and cached, so no publisher-account method has to
        /// ask the caller for it.
        /// </summary>
        private static long _publisherAccountGameId;
        private static string _publisherAccountGameIdApiKey;

        /// <summary>
        /// Resolves the legacy game id for the configured API key, or invokes
        /// <paramref name="onComplete"/> with a failure when it cannot be resolved.
        /// Goes through <see cref="LootLockerSDKManager.GetGameInfo"/> so the initialization
        /// check is the SDK's own rather than a second one here.
        /// </summary>
        internal static void ResolvePublisherAccountGameId(Action<long, LootLockerResponse> onComplete)
        {
            string apiKey = LootLockerConfig.current?.apiKey;
            if (_publisherAccountGameId != 0 && _publisherAccountGameIdApiKey == apiKey)
            {
                onComplete?.Invoke(_publisherAccountGameId, null);
                return;
            }

            LootLockerSDKManager.GetGameInfo(gameInfoResponse =>
            {
                if (!gameInfoResponse.success || gameInfoResponse.info == null || gameInfoResponse.info.game_id == 0)
                {
                    onComplete?.Invoke(0, gameInfoResponse);
                    return;
                }

                _publisherAccountGameId = gameInfoResponse.info.game_id;
                _publisherAccountGameIdApiKey = apiKey;
                onComplete?.Invoke(_publisherAccountGameId, null);
            });
        }

        /// <summary>
        /// Clears the cached game id. Called when the configured API key changes.
        /// </summary>
        internal static void ClearPublisherAccountGameIdCache()
        {
            _publisherAccountGameId = 0;
            _publisherAccountGameIdApiKey = null;
        }

        /// <summary>
        /// Registers a publisher account for the publisher that owns the configured game.
        /// </summary>
        public static void PublisherAccountSignUp(string email, string password, LootLockerPublisherAccountScope scope, Action<LootLockerPublisherAccountSignUpResponse> onComplete)
        {
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                onComplete?.Invoke(LootLockerResponseFactory.InputUnserializableError<LootLockerPublisherAccountSignUpResponse>(null));
                return;
            }

            LootLockerPublisherAccountScope normalizedScope = scope?.Normalized();
            var request = new LootLockerPublisherAccountSignUpRequest
            {
                email = email,
                password = password,
                scope_kind = normalizedScope?.kind ?? LootLockerPublisherAccountScopeKind.not_set,
                scope_id = normalizedScope?.scope_id ?? 0,
            };

            EndPointClass endPoint = LootLockerEndPoints.publisherAccountSignUp;
            LootLockerServerRequest.CallAPI(null, endPoint.endPoint, endPoint.httpMethod, LootLockerJson.SerializeObject(request),
                (serverResponse) => { LootLockerResponse.Deserialize(onComplete, serverResponse); },
                useAuthToken: false, callerRole: endPoint.callerRole);
        }

        /// <summary>
        /// Signs in to a publisher account and issues a publisher session.
        /// </summary>
        public static void PublisherAccountLogin(string email, string password, LootLockerPublisherAccountScope scope, Action<LootLockerPublisherAccountSessionResponse> onComplete)
        {
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                onComplete?.Invoke(LootLockerResponseFactory.InputUnserializableError<LootLockerPublisherAccountSessionResponse>(null));
                return;
            }

            ResolvePublisherAccountGameId((gameId, resolveError) =>
            {
                if (resolveError != null)
                {
                    onComplete?.Invoke(LootLockerResponseFactory.ClientError<LootLockerPublisherAccountSessionResponse>(
                        resolveError.errorData?.message ?? "Could not resolve the game id for the configured API key.", null));
                    return;
                }

                LootLockerPublisherAccountScope normalizedScope = scope?.Normalized();
                var request = new LootLockerPublisherAccountLoginRequest
                {
                    game_id = gameId,
                    email = email,
                    password = password,
                    scope_kind = normalizedScope?.kind ?? LootLockerPublisherAccountScopeKind.not_set,
                    scope_id = normalizedScope?.scope_id ?? 0,
                };

                EndPointClass endPoint = LootLockerEndPoints.publisherAccountLogin;
                LootLockerServerRequest.CallAPI(null, endPoint.endPoint, endPoint.httpMethod, LootLockerJson.SerializeObject(request),
                    (serverResponse) => { LootLockerResponse.Deserialize(onComplete, serverResponse); },
                    useAuthToken: false, callerRole: endPoint.callerRole);
            });
        }

        /// <summary>
        /// Mails a verification link to a publisher account.
        /// </summary>
        public static void PublisherAccountRequestVerification(string email, LootLockerPublisherAccountScope scope, Action<LootLockerResponse> onComplete)
        {
            if (string.IsNullOrEmpty(email))
            {
                onComplete?.Invoke(LootLockerResponseFactory.InputUnserializableError<LootLockerResponse>(null));
                return;
            }

            ResolvePublisherAccountGameId((gameId, resolveError) =>
            {
                if (resolveError != null)
                {
                    onComplete?.Invoke(LootLockerResponseFactory.ClientError<LootLockerResponse>(
                        resolveError.errorData?.message ?? "Could not resolve the game id for the configured API key.", null));
                    return;
                }

                LootLockerPublisherAccountScope normalizedScope = scope?.Normalized();
                var request = new LootLockerPublisherAccountRequestVerificationRequest
                {
                    game_id = gameId,
                    email = email,
                    scope_kind = normalizedScope?.kind ?? LootLockerPublisherAccountScopeKind.not_set,
                    scope_id = normalizedScope?.scope_id ?? 0,
                };

                EndPointClass endPoint = LootLockerEndPoints.publisherAccountRequestVerification;
                LootLockerServerRequest.CallAPI(null, endPoint.endPoint, endPoint.httpMethod, LootLockerJson.SerializeObject(request),
                    (serverResponse) => { LootLockerResponse.Deserialize(onComplete, serverResponse); },
                    useAuthToken: false, callerRole: endPoint.callerRole);
            });
        }

        /// <summary>
        /// Spends the token from a verification link.
        /// </summary>
        public static void PublisherAccountConfirmVerification(string token, Action<LootLockerResponse> onComplete)
        {
            if (string.IsNullOrEmpty(token))
            {
                onComplete?.Invoke(LootLockerResponseFactory.InputUnserializableError<LootLockerResponse>(null));
                return;
            }

            var request = new LootLockerPublisherAccountConfirmVerificationRequest { token = token };
            EndPointClass endPoint = LootLockerEndPoints.publisherAccountConfirmVerification;
            LootLockerServerRequest.CallAPI(null, endPoint.endPoint, endPoint.httpMethod, LootLockerJson.SerializeObject(request),
                (serverResponse) => { LootLockerResponse.Deserialize(onComplete, serverResponse); },
                useAuthToken: false, callerRole: endPoint.callerRole);
        }

        /// <summary>
        /// Mails a password reset link to a publisher account.
        /// </summary>
        public static void PublisherAccountRequestPasswordReset(string email, LootLockerPublisherAccountScope scope, Action<LootLockerResponse> onComplete)
        {
            if (string.IsNullOrEmpty(email))
            {
                onComplete?.Invoke(LootLockerResponseFactory.InputUnserializableError<LootLockerResponse>(null));
                return;
            }

            ResolvePublisherAccountGameId((gameId, resolveError) =>
            {
                if (resolveError != null)
                {
                    onComplete?.Invoke(LootLockerResponseFactory.ClientError<LootLockerResponse>(
                        resolveError.errorData?.message ?? "Could not resolve the game id for the configured API key.", null));
                    return;
                }

                LootLockerPublisherAccountScope normalizedScope = scope?.Normalized();
                var request = new LootLockerPublisherAccountRequestPasswordResetRequest
                {
                    game_id = gameId,
                    email = email,
                    scope_kind = normalizedScope?.kind ?? LootLockerPublisherAccountScopeKind.not_set,
                    scope_id = normalizedScope?.scope_id ?? 0,
                };

                EndPointClass endPoint = LootLockerEndPoints.publisherAccountRequestPasswordReset;
                LootLockerServerRequest.CallAPI(null, endPoint.endPoint, endPoint.httpMethod, LootLockerJson.SerializeObject(request),
                    (serverResponse) => { LootLockerResponse.Deserialize(onComplete, serverResponse); },
                    useAuthToken: false, callerRole: endPoint.callerRole);
            });
        }

        /// <summary>
        /// Spends the token from a password reset link and replaces the password.
        /// </summary>
        public static void PublisherAccountConfirmPasswordReset(string token, string password, Action<LootLockerResponse> onComplete)
        {
            if (string.IsNullOrEmpty(token) || string.IsNullOrEmpty(password))
            {
                onComplete?.Invoke(LootLockerResponseFactory.InputUnserializableError<LootLockerResponse>(null));
                return;
            }

            var request = new LootLockerPublisherAccountConfirmPasswordResetRequest { token = token, password = password };
            EndPointClass endPoint = LootLockerEndPoints.publisherAccountConfirmPasswordReset;
            LootLockerServerRequest.CallAPI(null, endPoint.endPoint, endPoint.httpMethod, LootLockerJson.SerializeObject(request),
                (serverResponse) => { LootLockerResponse.Deserialize(onComplete, serverResponse); },
                useAuthToken: false, callerRole: endPoint.callerRole);
        }

        /// <summary>
        /// Mails a sign-in link, creating the account when the mailbox has none.
        /// </summary>
        public static void PublisherAccountRequestMagicLink(string email, LootLockerPublisherAccountScope scope, Action<LootLockerResponse> onComplete)
        {
            if (string.IsNullOrEmpty(email))
            {
                onComplete?.Invoke(LootLockerResponseFactory.InputUnserializableError<LootLockerResponse>(null));
                return;
            }

            LootLockerPublisherAccountScope normalizedScope = scope?.Normalized();
            var request = new LootLockerPublisherAccountRequestMagicLinkRequest
            {
                email = email,
                scope_kind = normalizedScope?.kind ?? LootLockerPublisherAccountScopeKind.not_set,
                scope_id = normalizedScope?.scope_id ?? 0,
            };

            EndPointClass endPoint = LootLockerEndPoints.publisherAccountRequestMagicLink;
            LootLockerServerRequest.CallAPI(null, endPoint.endPoint, endPoint.httpMethod, LootLockerJson.SerializeObject(request),
                (serverResponse) => { LootLockerResponse.Deserialize(onComplete, serverResponse); },
                useAuthToken: false, callerRole: endPoint.callerRole);
        }

        /// <summary>
        /// Spends the token from a magic link and answers a publisher session.
        /// </summary>
        public static void PublisherAccountConfirmMagicLink(string token, Action<LootLockerPublisherAccountSessionResponse> onComplete)
        {
            if (string.IsNullOrEmpty(token))
            {
                onComplete?.Invoke(LootLockerResponseFactory.InputUnserializableError<LootLockerPublisherAccountSessionResponse>(null));
                return;
            }

            var request = new LootLockerPublisherAccountConfirmMagicLinkRequest { token = token };
            EndPointClass endPoint = LootLockerEndPoints.publisherAccountConfirmMagicLink;
            LootLockerServerRequest.CallAPI(null, endPoint.endPoint, endPoint.httpMethod, LootLockerJson.SerializeObject(request),
                (serverResponse) => { LootLockerResponse.Deserialize(onComplete, serverResponse); },
                useAuthToken: false, callerRole: endPoint.callerRole);
        }

        /// <summary>
        /// Exchanges a publisher session for a game session in the configured game.
        /// </summary>
        public static void PublisherAccountExchangeSession(string publisherToken, Action<LootLockerPublisherAccountExchangeSessionResponse> onComplete)
        {
            if (string.IsNullOrEmpty(publisherToken))
            {
                onComplete?.Invoke(LootLockerResponseFactory.InputUnserializableError<LootLockerPublisherAccountExchangeSessionResponse>(null));
                return;
            }

            ResolvePublisherAccountGameId((gameId, resolveError) =>
            {
                if (resolveError != null)
                {
                    onComplete?.Invoke(LootLockerResponseFactory.ClientError<LootLockerPublisherAccountExchangeSessionResponse>(
                        resolveError.errorData?.message ?? "Could not resolve the game id for the configured API key.", null));
                    return;
                }

                var request = new LootLockerPublisherAccountExchangeSessionRequest
                {
                    game_id = gameId,
                    token = publisherToken,
                    game_version = LootLockerConfig.current?.game_version,
                };

                EndPointClass endPoint = LootLockerEndPoints.publisherAccountExchangeSession;
                LootLockerServerRequest.CallAPI(null, endPoint.endPoint, endPoint.httpMethod, LootLockerJson.SerializeObject(request),
                    (serverResponse) => { LootLockerResponse.Deserialize(onComplete, serverResponse); },
                    useAuthToken: false, callerRole: endPoint.callerRole);
            });
        }

        /// <summary>
        /// Revokes a publisher session and every game session it minted.
        /// </summary>
        public static void PublisherAccountRevokeSession(string publisherToken, Action<LootLockerResponse> onComplete)
        {
            if (string.IsNullOrEmpty(publisherToken))
            {
                onComplete?.Invoke(LootLockerResponseFactory.InputUnserializableError<LootLockerResponse>(null));
                return;
            }

            var request = new LootLockerPublisherAccountRevokeSessionRequest { token = publisherToken };
            EndPointClass endPoint = LootLockerEndPoints.publisherAccountRevokeSession;
            LootLockerServerRequest.CallAPI(null, endPoint.endPoint, endPoint.httpMethod, LootLockerJson.SerializeObject(request),
                (serverResponse) => { LootLockerResponse.Deserialize(onComplete, serverResponse); },
                useAuthToken: false, callerRole: endPoint.callerRole);
        }

        /// <summary>
        /// Lists the caller's live publisher sessions.
        /// </summary>
        public static void PublisherAccountListSessions(string publisherToken, Action<LootLockerPublisherAccountListSessionsResponse> onComplete)
        {
            if (string.IsNullOrEmpty(publisherToken))
            {
                onComplete?.Invoke(LootLockerResponseFactory.InputUnserializableError<LootLockerPublisherAccountListSessionsResponse>(null));
                return;
            }

            var request = new LootLockerPublisherAccountListSessionsRequest { token = publisherToken };
            EndPointClass endPoint = LootLockerEndPoints.publisherAccountListSessions;
            LootLockerServerRequest.CallAPI(null, endPoint.endPoint, endPoint.httpMethod, LootLockerJson.SerializeObject(request),
                (serverResponse) => { LootLockerResponse.Deserialize(onComplete, serverResponse); },
                useAuthToken: false, callerRole: endPoint.callerRole);
        }

        /// <summary>
        /// Deletes the account that owns the publisher session.
        /// </summary>
        public static void PublisherAccountDeleteAccount(string publisherToken, Action<LootLockerResponse> onComplete)
        {
            if (string.IsNullOrEmpty(publisherToken))
            {
                onComplete?.Invoke(LootLockerResponseFactory.InputUnserializableError<LootLockerResponse>(null));
                return;
            }

            var request = new LootLockerPublisherAccountDeleteAccountRequest { token = publisherToken };
            EndPointClass endPoint = LootLockerEndPoints.publisherAccountDeleteAccount;
            LootLockerServerRequest.CallAPI(null, endPoint.endPoint, endPoint.httpMethod, LootLockerJson.SerializeObject(request),
                (serverResponse) => { LootLockerResponse.Deserialize(onComplete, serverResponse); },
                useAuthToken: false, callerRole: endPoint.callerRole);
        }

        /// <summary>
        /// Completes a remote-login lease with a signed-in publisher session.
        /// </summary>
        public static void PublisherAccountCompleteLease(string leaseCode, string publisherToken, string nonce, Action<LootLockerPublisherAccountCompleteLeaseResponse> onComplete)
        {
            if (string.IsNullOrEmpty(leaseCode) || string.IsNullOrEmpty(publisherToken))
            {
                onComplete?.Invoke(LootLockerResponseFactory.InputUnserializableError<LootLockerPublisherAccountCompleteLeaseResponse>(null));
                return;
            }

            var request = new LootLockerPublisherAccountCompleteLeaseRequest
            {
                lease_code = leaseCode,
                token = publisherToken,
                nonce = nonce,
            };

            EndPointClass endPoint = LootLockerEndPoints.publisherAccountCompleteLease;
            LootLockerServerRequest.CallAPI(null, endPoint.endPoint, endPoint.httpMethod, LootLockerJson.SerializeObject(request),
                (serverResponse) => { LootLockerResponse.Deserialize(onComplete, serverResponse); },
                useAuthToken: false, callerRole: endPoint.callerRole);
        }
    }
}
