using System;
using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR && UNITY_2021_3_OR_NEWER && !LOOTLOCKER_DISABLE_EDITOR_EXTENSION
using LootLocker.Extension.Requests;
using LootLocker.Extension.Responses;

namespace LootLocker.Extension
{
    public partial class LootLockerAdminManager
    {
        private static LootLockerLogger.LogLevel? savedLogLevel = null;
        private static int activeAdminRequestCount = 0;
        
        /// <summary>
        /// Builds the x-org-id header for admin requests.
        ///
        /// The admin API takes its acting organisation from this header rather than from the
        /// session token, so every admin call has to carry it. Returns null while no organisation
        /// is known yet - during login and user information, before a game has been selected -
        /// because those routes do not require it and sending an empty value would be worse than
        /// omitting it.
        /// </summary>
        private static Dictionary<string, string> AdminOrganisationHeader()
        {
            int organisationId = LootLocker.Extension.LootLockerEditorData.GetSelectedOrganisation();
            if (organisationId <= 0)
            {
                return null;
            }

            return new Dictionary<string, string> { { "x-org-id", organisationId.ToString() } };
        }

        public static void SendAdminRequest(string endPoint, LootLockerHTTPMethod httpMethod, string json, Action<LootLockerResponse> onComplete, bool useAuthToken)
        {
            SendAdminRequest(endPoint, httpMethod, json, onComplete, useAuthToken, deserializeResponse: true);
        }

        /// <summary>
        /// Sends an admin request.
        /// </summary>
        /// <param name="endPoint">Endpoint path, already formatted.</param>
        /// <param name="httpMethod">HTTP method.</param>
        /// <param name="json">Request body.</param>
        /// <param name="onComplete">Receives the response.</param>
        /// <param name="useAuthToken">Whether to send the admin session token.</param>
        /// <param name="deserializeResponse">
        /// Whether to parse the body as JSON into the callback's type. Pass false for endpoints that
        /// return something other than JSON - the SDK config download returns the config payload
        /// itself, and parsing it as JSON throws before the caller ever sees the bytes.
        /// </param>
        public static void SendAdminRequest(string endPoint, LootLockerHTTPMethod httpMethod, string json, Action<LootLockerResponse> onComplete, bool useAuthToken, bool deserializeResponse)
        {
            // Only save the log level if this is the first admin request
            if (activeAdminRequestCount == 0)
            {
                savedLogLevel = LootLockerConfig.current.logLevel;
                LootLockerConfig.current.logLevel = LootLockerLogger.LogLevel.None;
            }
            activeAdminRequestCount++;

            try
            {
                LootLockerServerRequest.CallAPI(null, endPoint, httpMethod, json, onComplete: (serverResponse) => { 
                    try 
                    {
                        if (deserializeResponse)
                        {
                            LootLockerResponse.Deserialize(onComplete, serverResponse);
                        }
                        else
                        {
                            onComplete?.Invoke(serverResponse);
                        }
                    } finally 
                    {
                        activeAdminRequestCount--;
                        // Only restore log level when all admin requests are complete
                        if (activeAdminRequestCount == 0 && savedLogLevel.HasValue)
                        {
                            LootLockerConfig.current.logLevel = savedLogLevel.Value;
                            savedLogLevel = null;
#if UNITY_EDITOR
                            // Only persist when the value came from the asset. When a file config or
                            // a local override is active the restored value came from a file, and
                            // marking the asset dirty would copy it into the committed config.
                            if (!LootLockerConfig.IsFileConfigActive && !LootLockerConfig.LocalOverrideExists() && !LootLockerConfigFileLayering.HasInitOverrides)
                            {
                                UnityEditor.EditorUtility.SetDirty(LootLockerConfig.current);
                            }
#endif
                        }
                    }
                },
                    useAuthToken: useAuthToken,
                    callerRole: LootLockerEnums.LootLockerCallerRole.Admin,
                    additionalHeaders: AdminOrganisationHeader());
            } catch
            {
                // If CallAPI itself throws an exception, restore the log level
                activeAdminRequestCount--;
                if (activeAdminRequestCount == 0 && savedLogLevel.HasValue)
                {
                    LootLockerConfig.current.logLevel = savedLogLevel.Value;
                    savedLogLevel = null;
#if UNITY_EDITOR
                    // See the success path: never persist a value that came from a file config or
                    // a local override.
                    if (!LootLockerConfig.IsFileConfigActive && !LootLockerConfig.LocalOverrideExists() && !LootLockerConfigFileLayering.HasInitOverrides)
                    {
                        UnityEditor.EditorUtility.SetDirty(LootLockerConfig.current);
                    }
#endif
                }
                throw; // Re-throw the exception
            }
        }

        public static void AdminLogin(string email, string password, Action<LoginResponse> onComplete)
        {
            EndPointClass endPoint = LootLockerAdminEndPoints.adminExtensionLogin;

            AdminLoginRequest request = new AdminLoginRequest();
            request.email = email;
            request.password = password;

            string json = LootLockerJson.SerializeObject(request);

            SendAdminRequest(endPoint.endPoint, endPoint.httpMethod, json,
                (serverResponse) => LootLockerResponse.Deserialize(onComplete, serverResponse), true);
        }

        public static void GetGameDomainKey(int game_id, Action<GameResponse> onComplete)
        {
            EndPointClass endPoint = LootLockerAdminEndPoints.adminExtensionGetGameInformation;
            string getVariable = endPoint.WithPathParameter(game_id);

            SendAdminRequest(getVariable, endPoint.httpMethod, "",
                (serverResponse) => LootLockerResponse.Deserialize(onComplete, serverResponse), true);
        }

        public static void MFAAuthenticate(string authCode, string secret, Action<LoginResponse> onComplete)
        {
            if (string.IsNullOrEmpty(authCode) || string.IsNullOrEmpty(secret))
            {
                return;
            }

            EndPointClass endPoint = LootLockerAdminEndPoints.adminExtensionMFA;

            MfaAdminLoginRequest data = new MfaAdminLoginRequest();
            data.mfa_key = authCode;
            data.secret = secret;

            string json = LootLockerJson.SerializeObject(data);

            SendAdminRequest(endPoint.endPoint, endPoint.httpMethod, json,
                (serverResponse) => LootLockerResponse.Deserialize(onComplete, serverResponse), true);
        }

        public static void GetAllKeys(int game_id, Action<KeysResponse> onComplete)
        {
            EndPointClass endPoint = LootLockerAdminEndPoints.adminExtensionGetAllKeys;
            string getVariable = endPoint.WithPathParameter(game_id);

            SendAdminRequest(getVariable, endPoint.httpMethod, "",
                (serverResponse) => LootLockerResponse.Deserialize(onComplete, serverResponse), true);
        }

        public static void GenerateKey(int game_id, string key_name, string key_environment, Action<KeyResponse> onComplete)
        {
            EndPointClass endPoint = LootLockerAdminEndPoints.adminExtensionCreateKey;
            string getVariable = endPoint.WithPathParameter(game_id);

            KeyCreationRequest data = new KeyCreationRequest();
            data.name = key_name;
            data.api_type = key_environment;

            string json = LootLockerJson.SerializeObject(data);

            SendAdminRequest(getVariable, endPoint.httpMethod, json,
                (serverResponse) => LootLockerResponse.Deserialize(onComplete, serverResponse), true);
        }

        public static void GetUserInformation(Action<LoginResponse> onComplete)
        {
            EndPointClass endPoint = LootLockerAdminEndPoints.adminExtensionUserInformation;

            SendAdminRequest(endPoint.endPoint, endPoint.httpMethod, "",
                (serverResponse) => LootLockerResponse.Deserialize(onComplete, serverResponse), true);
        }

        public static void GetUserRole(string userId, Action<UserRoleResponse> onComplete)
        {
            EndPointClass endPoint = LootLockerAdminEndPoints.adminExtensionGetUserRole;
            string getVariable = endPoint.WithPathParameter(userId);

            SendAdminRequest(getVariable, endPoint.httpMethod, "",
                (serverResponse) => LootLockerResponse.Deserialize(onComplete, serverResponse), true);
        }

        /// <summary>
        /// Downloads a rendered config file for a game.
        ///
        /// The response body is the encrypted config, not JSON, so it is passed through as raw text
        /// rather than deserialized - <see cref="LootLockerResponse.Deserialize{T}"/> would try to
        /// parse it as JSON and fail.
        /// </summary>
        /// <param name="game_id">The game to render the config for.</param>
        /// <param name="json">Request body, see <see cref="LootLocker.Admin.LootLockerAdminConfigDownload.BuildRequestJson"/>.</param>
        /// <param name="onComplete">Receives the raw config payload in <c>text</c>.</param>
        public static void GenerateSDKConfig(int game_id, string json, Action<LootLockerResponse> onComplete)
        {
            EndPointClass endPoint = LootLockerAdminEndPoints.adminExtensionGenerateSDKConfig;
            string getVariable = endPoint.WithPathParameter(game_id);

            // Not deserialized: the body is the config payload, not JSON.
            SendAdminRequest(getVariable, endPoint.httpMethod, json, onComplete, true, deserializeResponse: false);
        }
    }
}
#endif