using LootLocker.LootLockerEnums;
using LootLocker.Requests;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace LootLocker.LootLockerEnums
{
    /// <summary>
    /// The status of the remote session leasing process
    /// </summary>
    public enum LootLockerRemoteSessionLeaseStatus
    {
        Created = 0,
        Claimed = 1,
        Verified = 2,
        Authorized = 3,
        Cancelled = 4,
        Timed_out = 5,
        Failed = 6
    };

    /// <summary>
    /// The intent for a remote session leasing process
    /// </summary>
    public enum LootLockerRemoteSessionLeaseIntent
    {
        login = 0,
        link = 1
    };
}

namespace LootLocker.Requests
{

    //==================================================
    // Request Definitions
    //==================================================

    /// <summary>
    /// Request to initiate a remote session lease process.
    /// </summary>
    public class LootLockerLeaseRemoteSessionRequest
    {
        /// <summary>
        /// The Title ID of the game
        /// </summary>
        public string title_id { get; set; }
        /// <summary>
        /// The Environment ID of the game and environment
        /// </summary>
        public string environment_id { get; set; }
        /// <summary>
        /// The Game Version configured for the game
        /// </summary>
        public string game_version { get; set; }
        /// <summary>
        /// Optional list of identity providers to restrict the remote session to (e.g., "steam", "apple")
        /// </summary>
        public string[] providers { get; set; }
        /// <summary>
        /// The login the player is meant to use. It decides which login may complete the lease and
        /// which page the redirect URL points at. <see cref="LootLockerPublisherAccountScopeKind.not_set"/>
        /// leaves the lease naming no login: any login may complete it and the redirect stays on
        /// /connect.
        /// </summary>
        public LootLockerPublisherAccountScopeKind login_kind { get; set; } = LootLockerPublisherAccountScopeKind.not_set;
        /// <summary>
        /// The franchise the login belongs to. Required with
        /// <see cref="LootLockerPublisherAccountScopeKind.franchise"/> and refused with
        /// <see cref="LootLockerPublisherAccountScopeKind.publisher"/>. Omitted when zero.
        /// </summary>
        public long login_scope_id { get; set; }

        /// <summary>Whether to send <see cref="login_kind"/>.</summary>
        public bool ShouldSerializelogin_kind() => login_kind != LootLockerPublisherAccountScopeKind.not_set;

        /// <summary>
        /// Whether to send <see cref="login_scope_id"/>.
        ///
        /// The id is only meaningful for a franchise login, and the backend refuses a scope on any
        /// other login. Gating on the kind as well as the value means a stale id left over from a
        /// previous franchise choice can never be sent alongside a publisher login, whatever the
        /// caller did to the config.
        /// </summary>
        public bool ShouldSerializelogin_scope_id() =>
            login_scope_id != 0 && login_kind == LootLockerPublisherAccountScopeKind.franchise;

        public LootLockerLeaseRemoteSessionRequest(string titleId, string environmentId)
            : this(titleId, environmentId, null)
        {
        }

        public LootLockerLeaseRemoteSessionRequest(string titleId, string environmentId, string[] providers)
        {
            title_id = titleId;
            environment_id = environmentId;
            game_version = LootLockerConfig.current.game_version;
            this.providers = providers;
        }

        /// <summary>
        /// A lease that names the login the player is meant to use.
        /// </summary>
        /// <param name="titleId">The Title ID of the game</param>
        /// <param name="environmentId">The Environment ID of the game and environment</param>
        /// <param name="providers">Optional: identity providers to preselect on the page</param>
        /// <param name="loginKind">The login the player is meant to use</param>
        /// <param name="loginScopeId">The franchise scope id. Required with Franchise, omitted with Publisher</param>
        public LootLockerLeaseRemoteSessionRequest(string titleId, string environmentId, string[] providers, LootLockerPublisherAccountScopeKind loginKind, long loginScopeId)
            : this(titleId, environmentId, providers)
        {
            login_kind = loginKind;
            login_scope_id = loginScopeId;
        }
    }

    /// <summary>
    /// Request to start an authorized remote session using the lease code from a completed lease process.
    /// </summary>
    public class LootLockerStartRemoteSessionRequest
    {
        /// <summary>
        /// The Game Key configured for the game
        /// </summary>
        public string game_api_key { get; set; } = LootLockerConfig.current.apiKey;
        /// <summary>
        /// The Game Version configured for the game
        /// </summary>
        public string game_version { get; set; } = LootLockerConfig.current.game_version;
        /// <summary>
        /// The lease code returned with the response when starting a lease process
        /// </summary>
        public string lease_code { get; set; }
        /// <summary>
        /// The nonce returned with the response when starting a lease process
        /// </summary>
        public string nonce { get; set; }
    }

    /// <summary>
    /// Request to refresh an existing remote session using a refresh token.
    /// </summary>
    public class LootLockerRefreshRemoteSessionRequest : LootLockerGetRequest
    {
        /// <summary>
        /// The api key configured for this game
        /// </summary>
        public string game_api_key => LootLockerConfig.current.apiKey?.ToString();
        /// <summary>
        /// The refresh token used to refresh this session
        /// </summary>
        public string refresh_token { get; set; }
        /// <summary>
        /// The game version configured in LootLocker settings
        /// </summary>
        public string game_version => LootLockerConfig.current.game_version;

        public LootLockerRefreshRemoteSessionRequest(string refreshToken)
        {
            this.refresh_token = refreshToken;
        }
    }

    //==================================================
    // Response Definitions
    //==================================================

    /// <summary>
    /// Response containing the lease code and redirect URL for a newly created remote session lease.
    /// </summary>
    public class LootLockerLeaseRemoteSessionResponse : LootLockerResponse
    {
        /// <summary>
        /// The unique code for this leasing process, this is what identifies the leasing process and that is used to interact with it
        /// </summary>
        public string code { get; set; }
        /// <summary>
        /// The nonce used to sign usage of the lease code
        /// </summary>
        public string nonce { get; set; }
        /// <summary>
        /// A url with the code and nonce baked in that can be used to immediately start the remote authentication process on the device that uses it
        /// </summary>
        public string redirect_url { get; set; }
        /// <summary>
        /// A QR code representation of the redirect_url encoded in Base64
        /// </summary>
        public string redirect_url_qr_base64 { get; set; }
        /// <summary>
        /// A clean version of the redirect_url without the code visible that you can use in your UI 
        /// </summary>
        public string display_url { get; set; }
        /// <summary>
        /// The status of this lease process
        /// </summary>
        public LootLockerRemoteSessionLeaseStatus status { get; set; }
    }

    /// <summary>
    /// Response from polling the status of an ongoing remote session lease process.
    /// </summary>
    public class LootLockerRemoteSessionStatusPollingResponse : LootLockerResponse
    {
        /// <summary>
        /// The current status of this lease process.
        /// </summary>
        public LootLockerRemoteSessionLeaseStatus lease_status { get; set; }
    }

    /// <summary>
    /// Response returned when a remote session is successfully started after an authorized lease.
    /// </summary>
    public class LootLockerStartRemoteSessionResponse : LootLockerSessionResponse
    {
        /// <summary>
        /// The current status of this lease process. If this is not of the status Authorized, the rest of the fields in this object will be empty.
        /// </summary>
        public LootLockerRemoteSessionLeaseStatus lease_status { get; set; }
        /// <summary>
        /// A refresh token that can be used to refresh the remote session instead of signing in each time the session token expires
        /// </summary>
        public string refresh_token { get; set; }
        /// <summary>
        /// The player identifier of the player
        /// </summary>
        public string player_identifier { get; set; }
    }

    /// <summary>
    /// Response returned after refreshing a remote session with a refresh token.
    /// </summary>
    public class LootLockerRefreshRemoteSessionResponse : LootLockerSessionResponse
    {
        /// <summary>
        /// A refresh token that can be used to refresh the remote session instead of signing in each time the session token expires
        /// </summary>
        public string refresh_token { get; set; }
        /// <summary>
        /// The player identifier of the player
        /// </summary>
        public string player_identifier { get; set; }
    }
}

namespace LootLocker
{
    public partial class LootLockerAPIManager
    {
        public class RemoteSessionPoller : MonoBehaviour, ILootLockerService
        {
            #region ILootLockerService Implementation

            public bool IsInitialized { get; private set; }
            public string ServiceName => "RemoteSessionPoller";

            void ILootLockerService.Initialize()
            {
                if (IsInitialized) return;
                IsInitialized = true;
            }

            void ILootLockerService.Reset()
            {
                // Drop all ongoing processes without notifying them. Reset runs on teardown and
                // quit, where delivering completions would outlive the caller that asked for them.
                _remoteSessionsProcesses?.Clear();
                _pollingCoroutines?.Clear();

                IsInitialized = false;
                _instance = null;
            }

            void ILootLockerService.HandleApplicationPause(bool pauseStatus)
            {
                // RemoteSessionPoller doesn't need special pause handling
            }

            void ILootLockerService.HandleApplicationFocus(bool hasFocus)
            {
                // RemoteSessionPoller doesn't need special focus handling
            }

            void ILootLockerService.HandleApplicationQuit()
            {
                ((ILootLockerService)this).Reset();
            }

            #endregion

            #region Hybrid Singleton Pattern

            private static RemoteSessionPoller _instance;
            private static readonly object _instanceLock = new object();

            protected static RemoteSessionPoller GetInstance()
            {
                if (_instance != null)
                {
                    return _instance;
                }

                lock (_instanceLock)
                {
                    if (_instance == null)
                    {
                        // Register the service on-demand if not already registered
                        if (!LootLockerLifecycleManager.HasService<RemoteSessionPoller>())
                        {
                            LootLockerLifecycleManager.RegisterService<RemoteSessionPoller>();
                        }
                        
                        // Get service from LifecycleManager
                        _instance = LootLockerLifecycleManager.GetService<RemoteSessionPoller>();
                    }
                }

                return _instance;
            }

            #endregion

            #region Public Methods
            public static Guid StartRemoteSessionWithContinualPolling(
                LootLockerRemoteSessionLeaseIntent leaseIntent,
                Action<LootLockerLeaseRemoteSessionResponse> remoteSessionLeaseInformation,
                Action<LootLockerRemoteSessionStatusPollingResponse> remoteSessionLeaseStatusUpdateCallback,
                Action<LootLockerStartRemoteSessionResponse> remoteSessionCompleted,
                float pollingIntervalSeconds = 1.0f,
                float timeOutAfterMinutes = 5.0f,
                string forPlayerWithUlid = null,
                LootLockerAccountProvider provider = LootLockerAccountProvider.guest)
            {
                return StartRemoteSessionWithContinualPolling(leaseIntent, remoteSessionLeaseInformation,
                    remoteSessionLeaseStatusUpdateCallback, remoteSessionCompleted, pollingIntervalSeconds,
                    timeOutAfterMinutes, forPlayerWithUlid, provider, LootLockerPublisherAccountScopeKind.not_set, 0);
            }

            /// <summary>
            /// Start a remote session lease process, naming the login the player is meant to use.
            /// </summary>
            public static Guid StartRemoteSessionWithContinualPolling(
                LootLockerRemoteSessionLeaseIntent leaseIntent,
                Action<LootLockerLeaseRemoteSessionResponse> remoteSessionLeaseInformation,
                Action<LootLockerRemoteSessionStatusPollingResponse> remoteSessionLeaseStatusUpdateCallback,
                Action<LootLockerStartRemoteSessionResponse> remoteSessionCompleted,
                float pollingIntervalSeconds,
                float timeOutAfterMinutes,
                string forPlayerWithUlid,
                LootLockerAccountProvider provider,
                LootLockerPublisherAccountScopeKind loginKind,
                long loginScopeId)
            {
                var instance = GetInstance();
                if (instance == null)
                {
                    remoteSessionCompleted?.Invoke(new LootLockerStartRemoteSessionResponse
                    {
                        success = false,
                        lease_status = LootLockerRemoteSessionLeaseStatus.Failed,
                        errorData = new LootLockerErrorData { message = "Failed to start remote session with continual polling: RemoteSessionPoller instance could not be created." }
                    });
                    return Guid.Empty;
                }
                return instance._StartRemoteSessionWithContinualPolling(leaseIntent, remoteSessionLeaseInformation,
                    remoteSessionLeaseStatusUpdateCallback, remoteSessionCompleted, pollingIntervalSeconds,
                    timeOutAfterMinutes, forPlayerWithUlid, provider, loginKind, loginScopeId);
            }

            private static string GetProviderUrlParam(LootLockerAccountProvider provider)
            {
                if (provider == LootLockerAccountProvider.guest)
                    return string.Empty;
                return provider.ToString();
            }

            public static void CancelRemoteSessionProcess(Guid processGuid)
            {
                // Use the cached instance rather than GetInstance(): cancelling a process that has
                // already completed must be a no-op, and GetInstance() would register a fresh
                // RemoteSessionPoller that then has nothing to do and is never unregistered.
                _instance?._CancelRemoteSessionProcess(processGuid);
            }

            #endregion

            #region Internal Workings
            private static readonly int _leasingProcessPollingRetryLimit = 5;

            private class LootLockerRemoteSessionProcess
            {
                public string LeaseCode;
                public string LeaseNonce;
                public LootLockerRemoteSessionLeaseStatus LastUpdatedStatus;
                public DateTime LeasingProcessTimeoutTime;
                public float PollingIntervalSeconds = 1.0f;
                public DateTime LastUpdatedAt;
                public int Retries = 0;
                public LootLockerRemoteSessionLeaseIntent Intent;
                public string forPlayerWithUlid;
                public string ProviderUrlParam; // empty string means no provider
                public Action<LootLockerRemoteSessionStatusPollingResponse> UpdateCallbackAction;
                public Action<LootLockerStartRemoteSessionResponse> ProcessCompletedCallbackAction;
            }

            private readonly Dictionary<Guid, LootLockerRemoteSessionProcess> _remoteSessionsProcesses =
                new Dictionary<Guid, LootLockerRemoteSessionProcess>();

            private readonly Dictionary<Guid, Coroutine> _pollingCoroutines =
                new Dictionary<Guid, Coroutine>();

            /// <summary>
            /// Removes a process from the registry and stops its polling coroutine.
            /// </summary>
            private static void RemoveRemoteSessionProcess(Guid processGuid)
            {
                // The cached instance, for the same reason as CompleteRemoteSessionProcess: a
                // removal for a process that no longer exists must not resurrect the service.
                var i = _instance;
                if (i == null) return;
                i._remoteSessionsProcesses.Remove(processGuid);
                i.StopCoroutineForProcess(processGuid);

                // Auto-cleanup: if no more processes are running, unregister the service
                if (i._remoteSessionsProcesses.Count <= 0)
                {
                    CleanupServiceWhenDone();
                }
            }

            /// <summary>
            /// Stops the polling coroutine of a process that has already been removed from the registry.
            /// </summary>
            private void StopCoroutineForProcess(Guid processGuid)
            {
                if (_pollingCoroutines.TryGetValue(processGuid, out var coroutine) && coroutine != null)
                {
                    StopCoroutine(coroutine);
                }
                _pollingCoroutines.Remove(processGuid);
            }

            /// <summary>
            /// Removes a process and delivers its terminal completion synchronously, so a stale
            /// completion can never be delivered while a later session is running. The process is
            /// removed before the callback runs, so a callback that starts a new session cannot
            /// re-enter this process.
            /// </summary>
            /// <remarks>
            /// This does not stop the process' polling coroutine. Callers outside the coroutine
            /// stop it first; callers inside it end it with <c>yield break</c>.
            /// </remarks>
            private static void CompleteRemoteSessionProcess(Guid processGuid, LootLockerStartRemoteSessionResponse response)
            {
                // Use the cached instance rather than GetInstance(): a completion for a process
                // that no longer exists must not resurrect the service.
                var i = _instance;
                if (i == null) return;
                if (!i._remoteSessionsProcesses.TryGetValue(processGuid, out var process))
                {
                    return;
                }

                i._remoteSessionsProcesses.Remove(processGuid);
                i._pollingCoroutines.Remove(processGuid);
                if (i._remoteSessionsProcesses.Count <= 0)
                {
                    CleanupServiceWhenDone();
                }

                process.ProcessCompletedCallbackAction?.Invoke(response);
            }

            /// <summary>
            /// Completes a process with a locally constructed failure: <c>Cancelled</c> or
            /// <c>Timed_out</c>. Both are failures, so <c>success</c> is false.
            /// </summary>
            private static void FailRemoteSessionProcess(Guid processGuid, LootLockerRemoteSessionLeaseStatus leaseStatus)
            {
                CompleteRemoteSessionProcess(processGuid, new LootLockerStartRemoteSessionResponse
                {
                    success = false,
                    lease_status = leaseStatus
                });
            }

            /// <summary>
            /// Drops every ongoing process except the one named, notifying each callback before
            /// returning. The service is deliberately left registered: the caller has just
            /// registered a replacement process.
            /// </summary>
            private void CancelAllRemoteSessionProcessesExcept(Guid processGuidToKeep)
            {
                var processes = new List<LootLockerRemoteSessionProcess>();
                var processGuids = new List<Guid>();
                foreach (var ongoingProcess in _remoteSessionsProcesses)
                {
                    if (ongoingProcess.Key == processGuidToKeep)
                    {
                        continue;
                    }
                    processGuids.Add(ongoingProcess.Key);
                    processes.Add(ongoingProcess.Value);
                }

                if (processes.Count <= 0)
                {
                    return;
                }

                foreach (var processGuid in processGuids)
                {
                    _remoteSessionsProcesses.Remove(processGuid);
                    StopCoroutineForProcess(processGuid);
                }

                foreach (var process in processes)
                {
                    process.ProcessCompletedCallbackAction?.Invoke(new LootLockerStartRemoteSessionResponse
                    {
                        success = false,
                        lease_status = LootLockerRemoteSessionLeaseStatus.Cancelled
                    });
                }
            }

            /// <summary>
            /// Cleanup and unregister the RemoteSessionPoller service when all processes are complete
            /// </summary>
            private static void CleanupServiceWhenDone()
            {
                if (LootLockerLifecycleManager.HasService<RemoteSessionPoller>())
                {
                    LootLockerLogger.Log("All remote session processes complete - cleaning up RemoteSessionPoller", LootLockerLogger.LogLevel.Debug);
                    
                    // Reset our local cache first
                    _instance = null;
                    
                    // Remove the service from LifecycleManager
                    LootLockerLifecycleManager.UnregisterService<RemoteSessionPoller>();
                }
            }

            protected IEnumerator ContinualPollingAction(Guid processGuid)
            {
                if (!_remoteSessionsProcesses.TryGetValue(processGuid, out var preProcess))
                {
                    yield break;
                }
                yield return new WaitForSecondsRealtime(preProcess.PollingIntervalSeconds);
                while (_remoteSessionsProcesses.TryGetValue(processGuid, out var process))
                {
                    // Check if we should continue the polling
                    if (process.LeasingProcessTimeoutTime <= DateTime.UtcNow)
                    {
                        FailRemoteSessionProcess(processGuid, LootLockerRemoteSessionLeaseStatus.Timed_out);
                        yield break;
                    }

                    // Get latest state (or start a session if it's finished)
                    LootLockerStartRemoteSessionResponse startSessionResponse = null;
                    StartRemoteSession(process.LeaseCode, process.LeaseNonce,
                        response => { startSessionResponse = response; });
                    yield return new WaitUntil(() => startSessionResponse != null);

                    // Evaluate response and act on it
                    if (!_remoteSessionsProcesses.TryGetValue(processGuid, out var processAfterStatusCheck))
                    {
                        // The process was cancelled or superseded while the HTTP poll was in-flight.
                        // Its completion has already been delivered, so there is nothing left to do.
                        yield break;
                    }

                    if (!startSessionResponse.success)
                    {
                        if (startSessionResponse.statusCode >= 500 && startSessionResponse.statusCode <= 599 && processAfterStatusCheck.Retries <= _leasingProcessPollingRetryLimit)
                        {
                            // Recoverable error
                            processAfterStatusCheck.Retries++;
                            yield return new WaitForSecondsRealtime(processAfterStatusCheck.PollingIntervalSeconds);
                            continue;
                        }

                        startSessionResponse.lease_status = LootLockerRemoteSessionLeaseStatus.Failed;
                        CompleteRemoteSessionProcess(processGuid, startSessionResponse);
                        yield break;
                    }

                    // Authorized = We're done
                    if (startSessionResponse.lease_status == LootLockerRemoteSessionLeaseStatus.Authorized)
                    {
                        CompleteRemoteSessionProcess(processGuid, startSessionResponse);
                        yield break;
                    }

                    // Trigger update callback
                    LootLockerRemoteSessionStatusPollingResponse pollingResponse =
                        LootLockerResponse.Deserialize<LootLockerRemoteSessionStatusPollingResponse>(
                            startSessionResponse);
                    processAfterStatusCheck.UpdateCallbackAction?.Invoke(pollingResponse);
                    processAfterStatusCheck.LastUpdatedAt = DateTime.UtcNow;
                    processAfterStatusCheck.LastUpdatedStatus = pollingResponse.lease_status;

                    // Sleep for a bit before checking again
                    yield return new WaitForSecondsRealtime(processAfterStatusCheck.PollingIntervalSeconds);
                }
            }

            private Guid _StartRemoteSessionWithContinualPolling(
                LootLockerRemoteSessionLeaseIntent leaseIntent,
                Action<LootLockerLeaseRemoteSessionResponse> remoteSessionLeaseInformation,
                Action<LootLockerRemoteSessionStatusPollingResponse> remoteSessionLeaseStatusUpdateCallback,
                Action<LootLockerStartRemoteSessionResponse> remoteSessionCompleted,
                float pollingIntervalSeconds = 1.0f,
                float timeOutAfterMinutes = 5.0f,
                string forPlayerWithUlid = null,
                LootLockerAccountProvider provider = LootLockerAccountProvider.guest,
                LootLockerPublisherAccountScopeKind loginKind = LootLockerPublisherAccountScopeKind.not_set,
                long loginScopeId = 0)
            {
                // A new session supersedes any ongoing one. The new process is registered first so
                // that a superseded callback which synchronously starts another session cannot
                // leave two processes running: the nested start supersedes this one in turn.
                Guid processGuid = Guid.NewGuid();
                string capturedProviderUrlParam = GetProviderUrlParam(provider);
                LootLockerRemoteSessionProcess lootLockerRemoteSessionProcess = new LootLockerRemoteSessionProcess()
                {
                    LastUpdatedAt = DateTime.UtcNow,
                    LeasingProcessTimeoutTime = DateTime.UtcNow.AddMinutes(timeOutAfterMinutes),
                    PollingIntervalSeconds = pollingIntervalSeconds,
                    UpdateCallbackAction = remoteSessionLeaseStatusUpdateCallback,
                    ProcessCompletedCallbackAction = remoteSessionCompleted,
                    Intent = leaseIntent,
                    forPlayerWithUlid = forPlayerWithUlid,
                    ProviderUrlParam = capturedProviderUrlParam
                };
                _remoteSessionsProcesses.Add(processGuid, lootLockerRemoteSessionProcess);

                // The old processes are dropped and notified before this one starts polling, so
                // their completions can never be mistaken for a result of the session started here.
                CancelAllRemoteSessionProcessesExcept(processGuid);

                if (!_remoteSessionsProcesses.ContainsKey(processGuid))
                {
                    // A superseded callback started a session of its own, which superseded this one.
                    return processGuid;
                }

                LootLockerAPIManager.GetGameInfo(gameInfoResponse =>
                {
                    if (!gameInfoResponse.success)
                    {
                        if (!_remoteSessionsProcesses.TryGetValue(processGuid, out var process))
                        {
                            return;
                        }
                        RemoveRemoteSessionProcess(processGuid);
                        remoteSessionLeaseInformation?.Invoke(new LootLockerLeaseRemoteSessionResponse
                        {
                            success = gameInfoResponse.success,
                            statusCode = gameInfoResponse.statusCode,
                            text = gameInfoResponse.text,
                            errorData = gameInfoResponse.errorData,
                            requestContext = gameInfoResponse.requestContext,
                            status = LootLockerRemoteSessionLeaseStatus.Failed
                        });
                        return;
                    }

                    LeaseRemoteSession(leaseIntent, gameInfoResponse.info.title_id, gameInfoResponse.info.environment_id, forPlayerWithUlid, leaseRemoteSessionResponse =>
                    {
                        if (!_remoteSessionsProcesses.TryGetValue(processGuid, out var process))
                        {
                            return;
                        }
                        if (!leaseRemoteSessionResponse.success)
                        {
                            RemoveRemoteSessionProcess(processGuid);
                            remoteSessionLeaseInformation?.Invoke(leaseRemoteSessionResponse);
                            return;
                        }
                        remoteSessionLeaseInformation?.Invoke(leaseRemoteSessionResponse);

                        // The lease callback is user code and may have cancelled this process or
                        // started a replacement that superseded it. Only start polling if this
                        // process is still the registered one.
                        if (!_remoteSessionsProcesses.TryGetValue(processGuid, out process))
                        {
                            return;
                        }

                        process.LeaseCode = leaseRemoteSessionResponse.code;
                        process.LeaseNonce = leaseRemoteSessionResponse.nonce;
                        process.LastUpdatedStatus = leaseRemoteSessionResponse.status;
                        process.LastUpdatedAt = DateTime.UtcNow;
                        _pollingCoroutines[processGuid] = StartCoroutine(ContinualPollingAction(processGuid));
                    }, capturedProviderUrlParam, loginKind, loginScopeId);
                });
                return processGuid;
            }

            private void _CancelRemoteSessionProcess(Guid processGuid)
            {
                // Stop the coroutine before completing: the completion callback is user code and
                // may start a new session, which would otherwise leave this coroutine running.
                StopCoroutineForProcess(processGuid);
                FailRemoteSessionProcess(processGuid, LootLockerRemoteSessionLeaseStatus.Cancelled);
            }

            private void LeaseRemoteSession(
                LootLockerRemoteSessionLeaseIntent leaseIntent,
                string titleId,
                string environmentId,
                string forPlayerWithUlid,
                Action<LootLockerLeaseRemoteSessionResponse> onComplete,
                string providerUrlParam = null,
                LootLockerPublisherAccountScopeKind loginKind = LootLockerPublisherAccountScopeKind.not_set,
                long loginScopeId = 0)
            {
                string[] providers = string.IsNullOrEmpty(providerUrlParam) ? null : new[] { providerUrlParam };
                LootLockerLeaseRemoteSessionRequest leaseRemoteSessionRequest =
                    new LootLockerLeaseRemoteSessionRequest(titleId, environmentId, providers, loginKind, loginScopeId);

                EndPointClass endPoint = leaseIntent == LootLockerRemoteSessionLeaseIntent.login ? LootLockerEndPoints.leaseRemoteSession : LootLockerEndPoints.leaseRemoteSessionForLinking;

                LootLockerServerRequest.CallAPI(forPlayerWithUlid, endPoint.endPoint,
                    endPoint.httpMethod,
                    LootLockerJson.SerializeObject(leaseRemoteSessionRequest),
                    (serverResponse) =>
                    {
                        var response = LootLockerResponse.Deserialize<LootLockerLeaseRemoteSessionResponse>(serverResponse);
                        onComplete?.Invoke(response);
                    },
                    leaseIntent == LootLockerRemoteSessionLeaseIntent.link);
            }
            private void StartRemoteSession(string leaseCode, string nonce, Action<LootLockerStartRemoteSessionResponse> onComplete)
            {
                LootLockerStartRemoteSessionRequest remoteSessionRequest = new LootLockerStartRemoteSessionRequest
                {
                    lease_code = leaseCode,
                    nonce = nonce,
                };

                EndPointClass endPoint = LootLockerEndPoints.startRemoteSession;
                LootLockerServerRequest.CallAPI(null, endPoint.endPoint, endPoint.httpMethod, LootLockerJson.SerializeObject(remoteSessionRequest), (serverResponse) =>
                {
                    var response = LootLockerResponse.Deserialize<LootLockerStartRemoteSessionResponse>(serverResponse);
                    if (!response.success)
                    {
                        onComplete?.Invoke(response);
                        return;
                    }

                    if (response.lease_status == LootLockerRemoteSessionLeaseStatus.Authorized)
                    {
                        LootLockerEventSystem.TriggerSessionStarted(new LootLockerPlayerData
                        {
                            SessionToken = response.session_token,
                            RefreshToken = response.refresh_token,
                            ULID = response.player_ulid,
                            Identifier = response.player_identifier,
                            PublicUID = response.public_uid,
                            LegacyID = response.player_id,
                            Name = response.player_name,
                            WhiteLabelEmail = "",
                            WhiteLabelToken = "",
                            CurrentPlatform = LootLockerAuthPlatform.GetPlatformRepresentation(LL_AuthPlatforms.Remote),
                            LastSignIn = DateTime.Now,
                            CreatedAt = response.player_created_at,
                            WalletID = response.wallet_id,
                        });
                    }

                    onComplete?.Invoke(response);
                }, false);
            }
            #endregion
        }
    }
}
