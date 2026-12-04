using System;
using System.Collections.Generic;
using UnityEngine;

namespace LootLocker
{
    public class LootLockerLogger
    {
        public static LootLockerLogger _instance = null;

        private static readonly string LL_LOG_LABEL = $"[{LootLockerConfig.PackageShortName}]";
        private static string LogLabel = LL_LOG_LABEL;

        private Dictionary<string, LootLockerLogListener> logListeners = new Dictionary<string, LootLockerLogListener>();
        private class LogRecord
        {
            public string message { get; set; }
            public LogLevel logLevel { get; set; }

            public LogRecord(string msg, LogLevel lvl) { message = msg; logLevel = lvl; }
        }
        private LogRecord[] logRecords = new LogRecord[100];
        private int nextLogRecordWrite = 0;

        private const int HttpLogBacklogSize = 100;
        private LootLockerHttpLogEntry[] httpLogRecords = new LootLockerHttpLogEntry[HttpLogBacklogSize];
        private int nextHttpLogRecordWrite = 0;

        public enum LogLevel
        {
            Debug
            , Verbose
            , Info
            , Warning
            , Error
            , None
        }

        public static string GetLogLabel()
        {
            return LogLabel;
        }

        public static void SetLogLabel(string newLabel)
        {
            LogLabel = newLabel;
        }

        /// <summary>
        /// Log message with the specified loglevel
        /// </summary>
        /// <param name="message">The message to log</param>
        /// <param name="logLevel">What level should this be logged as</param>
        public static void Log(string message, LogLevel logLevel = LogLevel.Info)
        {
            if (!ShouldLog(logLevel))
            {
                return;
            }
            string prependedMessage = $"{LogLabel} {message}";

            Action<string> logger;
            switch (logLevel)
            {
                case LogLevel.None:
                    return;
                case LogLevel.Error:
                    if(LootLockerConfig.current.logErrorsAsWarnings)
                    {
                        logger = Debug.LogWarning;
                    }
                    else
                    {
                        logger = Debug.LogError;
                    }
                    break;
                case LogLevel.Warning:
                    logger = Debug.LogWarning;
                    break;
                case LogLevel.Verbose:
                case LogLevel.Info:
                case LogLevel.Debug:
                default:
                    logger = Debug.Log;
                    break;
            }

            if(logger != null)
            {
                logger(prependedMessage);
            }

            if(_instance == null)
            {
                _instance = new LootLockerLogger();
            }
            _instance.RecordAndBroadcastMessage(prependedMessage, logLevel);
        }

        private static bool ShouldLog(LogLevel logLevel)
        {
            if(logLevel == LogLevel.None)
            {
                return false;
            }
            var config = LootLockerConfig.current;
            if (config == null)
            {
                return false;
            }
#if !UNITY_EDITOR
            if(!config.logInBuilds)
            {
                return false;
            }
#endif
            return config.logLevel <= logLevel;
        }

        public static string RegisterListener(LootLockerLogListener listener)
        {
            if(listener == null)
            {
                return "";
            }

            if (_instance == null)
            {
                _instance = new LootLockerLogger();
            }
            string identifier = Guid.NewGuid().ToString();
            _instance.logListeners.Add(identifier, listener);
            if(!string.IsNullOrEmpty(LootLockerConfig.current.sdk_version) && LootLockerConfig.current.sdk_version != "N/A")
            {
                listener.Log(LootLockerLogger.LogLevel.Verbose, $"{LootLockerConfig.PackageName} Version v{LootLockerConfig.current.sdk_version}");
            }

            _instance.ReplayLogRecord(listener);

            return identifier;
        }

        public static bool UnregisterListener(string identifier)
        {
            if (_instance == null)
            {
                _instance = new LootLockerLogger();
            }
            bool bRemovedListener = _instance.logListeners.Remove(identifier);
            if(_instance.logListeners.Count == 0)
            {
                _instance = null;
            }
            return bRemovedListener;
        }

        private void RecordAndBroadcastMessage(string message, LogLevel logLevel)
        {
            logRecords[nextLogRecordWrite] = new LogRecord(message, logLevel);
            nextLogRecordWrite = (nextLogRecordWrite + 1) % logRecords.Length;

            if (logListeners.Count > 0)
            {
                foreach (var listener in logListeners.Values)
                {
                    if (listener != null)
                    {
                        listener.Log(logLevel, message);
                    }
                }
            }
        }

        private void ReplayLogRecord(LootLockerLogListener listener)
        {
            // Build the backlog in order from oldest to newest
            List<LogRecord> backlog = new List<LogRecord>();
            for (int i = nextLogRecordWrite; i < logRecords.Length; i++)
            {
                if (logRecords[i] != null && !string.IsNullOrEmpty(logRecords[i].message))
                {
                    backlog.Add(logRecords[i]);
                }
            }
            for (int i = 0; i < nextLogRecordWrite; i++)
            {
                if (logRecords[i] != null && !string.IsNullOrEmpty(logRecords[i].message))
                {
                    backlog.Add(logRecords[i]);
                }
            }

            if (backlog.Count > 0)
            {
                listener.Log(LogLevel.Verbose, $"--- Replaying latest {backlog.Count} messages from before listener connected");
                foreach (var record in backlog)
                {
                    listener.Log(record.logLevel, record.message);
                }
            }
            else
            {
                listener.Log(LogLevel.Verbose, "--- No messages to replay from before listener connected");
            }
        }

        public class LootLockerHttpLogEntry
        {
            public string Method { get; set; }
            public string Url { get; set; }
            public Dictionary<string, string> RequestHeaders { get; set; }
            public string RequestBody { get; set; }
            public int StatusCode { get; set; }
            public Dictionary<string, string> ResponseHeaders { get; set; }
            public LootLockerResponse Response { get; set; }
            public float DurationSeconds { get; set; }
            public DateTime Timestamp { get; set; }
        }

        public interface ILootLockerHttpLogListener
        {
            void OnHttpLog(LootLockerHttpLogEntry entry);
        }

        public static void LogHttpRequestResponse(LootLockerHttpLogEntry entry)
        {
            if (_instance == null)
            {
                _instance = new LootLockerLogger();
            }
            // Signed download URLs are bearer credentials, so the backlog and the listeners only
            // ever see a sanitized copy. The caller's entry (and the response backing it) is left
            // untouched so deserialization still works.
            entry = SanitizeForLogging(entry);

            if( entry == null )
            {
                Log("LootLockerLogger.LogHttpRequestResponse called with null entry", LogLevel.Warning);
                return;
            }

            // Store in HTTP log backlog
            _instance.httpLogRecords[_instance.nextHttpLogRecordWrite] = entry;
            _instance.nextHttpLogRecordWrite = (_instance.nextHttpLogRecordWrite + 1) % HttpLogBacklogSize;

            if (entry.Response == null)
            {
                Log($"LootLockerLogger.LogHttpRequestResponse called with null entry. Response for {entry.Method} {entry.Url}", LogLevel.Error);
                return;
            }

            // Construct log string for Unity log
            var sb = new System.Text.StringBuilder();
            if (entry.Response?.success ?? false)
            {
                sb.AppendLine($"[HTTP] {entry.Method} request to {entry.Url} succeeded");
            }
            else if (!string.IsNullOrEmpty(entry.Response?.errorData?.message) && entry.Response?.errorData?.message.Length < 40)
            {
                sb.AppendLine($"[HTTP] {entry.Method} request to {entry.Url} failed with message {entry.Response.errorData.message} ({entry.StatusCode})");
            }
            else
            {
                sb.AppendLine($"[HTTP] {entry.Method} request to {entry.Url} failed (details in expanded log) ({entry.StatusCode})");
            }
            sb.AppendLine($"Duration: {entry.DurationSeconds:n4}s");
            sb.AppendLine("Request Headers:");
            foreach (var h in entry.RequestHeaders ?? new Dictionary<string, string>())
                sb.AppendLine($"  {h.Key}: {h.Value}");
            if (!string.IsNullOrEmpty(entry.RequestBody))
            {
                sb.AppendLine("Request Body:");
                sb.AppendLine(ObfuscateAndPrettifyJsonIfConfigured(entry.RequestBody));
            }
            sb.AppendLine("Response Headers:");
            foreach (var h in entry.ResponseHeaders ?? new Dictionary<string, string>())
                sb.AppendLine($"  {h.Key}: {h.Value}");
            if (!string.IsNullOrEmpty(entry.Response?.text))
            {
                sb.AppendLine("Response Body:");
                sb.AppendLine(ObfuscateAndPrettifyJsonIfConfigured(entry.Response.text));
            }

            LogLevel level = entry.Response?.success ?? false ? LogLevel.Verbose : LogLevel.Error;
            Log(sb.ToString(), level);

            // Notify HTTP listeners
            if (_instance != null && _instance.httpLogListeners.Count > 0)
            {
                foreach (var listener in _instance.httpLogListeners)
                    listener.OnHttpLog(entry);
            }
        }

        private List<ILootLockerHttpLogListener> httpLogListeners = new List<ILootLockerHttpLogListener>();
        public static void RegisterHttpLogListener(ILootLockerHttpLogListener listener)
        {
            if (_instance == null) _instance = new LootLockerLogger();
            if (!_instance.httpLogListeners.Contains(listener))
                _instance.httpLogListeners.Add(listener);
            // Replay HTTP log backlog
            _instance.ReplayHttpLogRecord(listener);
        }
        public static void UnregisterHttpLogListener(ILootLockerHttpLogListener listener)
        {
            if (_instance == null) return;
            _instance.httpLogListeners.Remove(listener);
        }
        private void ReplayHttpLogRecord(ILootLockerHttpLogListener listener)
        {
            List<LootLockerHttpLogEntry> backlog = new List<LootLockerHttpLogEntry>();
            for (int i = nextHttpLogRecordWrite; i < httpLogRecords.Length; i++)
            {
                if (httpLogRecords[i] != null)
                    backlog.Add(httpLogRecords[i]);
            }
            for (int i = 0; i < nextHttpLogRecordWrite; i++)
            {
                if (httpLogRecords[i] != null)
                    backlog.Add(httpLogRecords[i]);
            }
            if (backlog.Count > 0)
            {
                foreach (var record in backlog)
                {
                    listener.OnHttpLog(record);
                }
            }
        }

        /// <summary>
        /// Whether this request can return a signed download URL.
        ///
        /// Only the player-file endpoints mint signed URLs, so every other response skips the
        /// redaction entirely. This is a single substring check on the request URL, which keeps the
        /// cost off the path every request walks.
        /// </summary>
        private static bool CanReturnSignedDownloadUrl(string requestUrl)
        {
            return !string.IsNullOrEmpty(requestUrl)
                && requestUrl.IndexOf("player/files", StringComparison.Ordinal) >= 0;
        }

        /// <summary>
        /// Whether this request carries a credential in its body or its answer.
        ///
        /// The publisher-account doors take an email and a password, and answer with a publisher
        /// session token. The existing auth doors take the same kind of body and answer with a
        /// session token. All of them are bearer credentials, so they must never reach logs or the
        /// log UI.
        /// </summary>
        private static bool CarriesCredential(string requestUrl)
        {
            if (string.IsNullOrEmpty(requestUrl))
            {
                return false;
            }

            return requestUrl.IndexOf("publisher-account/", StringComparison.Ordinal) >= 0
                || requestUrl.IndexOf("white-label-login/", StringComparison.Ordinal) >= 0
                || requestUrl.IndexOf("v2/session", StringComparison.Ordinal) >= 0
                || requestUrl.IndexOf("session/", StringComparison.Ordinal) >= 0;
        }

        private static LootLockerHttpLogEntry SanitizeForLogging(LootLockerHttpLogEntry entry)
        {
            if (entry == null)
            {
                return null;
            }

            bool canCarrySignedUrl = CanReturnSignedDownloadUrl(entry.Url);
            bool carriesCredential = CarriesCredential(entry.Url);

            // Only player-file responses can carry a signed download URL, and only the
            // publisher-account doors carry a credential. Everything else is returned untouched, so
            // the common path does no copying and no JSON traversal.
            if (!canCarrySignedUrl && !carriesCredential)
            {
                return entry;
            }

            // Signed download URLs and publisher-account credentials are bearer credentials, so they
            // are redacted regardless of the obfuscateLogs setting - a usable token must never reach
            // logs or the log UI.
            var sanitized = new LootLockerHttpLogEntry
            {
                Method = entry.Method,
                Url = entry.Url,
                RequestHeaders = entry.RequestHeaders,
                RequestBody = carriesCredential
                    ? LootLockerObfuscator.RedactCredentialFieldsForLogging(entry.RequestBody)
                    : LootLockerObfuscator.RedactSignedDownloadUrlsForLogging(entry.RequestBody),
                StatusCode = entry.StatusCode,
                ResponseHeaders = entry.ResponseHeaders,
                Response = SanitizeForLogging(entry.Response, carriesCredential),
                DurationSeconds = entry.DurationSeconds,
                Timestamp = entry.Timestamp
            };
            return sanitized;
        }

        /// <remarks>
        /// Returns a copy so the response handed back to the caller keeps its signed download URLs
        /// intact for deserialization - only the logged copy is redacted.
        /// </remarks>
        private static LootLockerResponse SanitizeForLogging(LootLockerResponse response, bool carriesCredential)
        {
            if (response == null)
            {
                return null;
            }

            return new LootLockerResponse
            {
                statusCode = response.statusCode,
                success = response.success,
                text = carriesCredential
                    ? LootLockerObfuscator.RedactCredentialFieldsForLogging(response.text)
                    : LootLockerObfuscator.RedactSignedDownloadUrlsForLogging(response.text),
                requestContext = response.requestContext,
                errorData = response.errorData,
                EventId = response.EventId
            };
        }

        private static string ObfuscateAndPrettifyJsonIfConfigured(string json)
        {
            if (LootLockerConfig.current.obfuscateLogs)
            {
                json = LootLockerObfuscator.ObfuscateJsonStringForLogging(json);
            }
            if (LootLockerConfig.current.prettifyJson)
            {
                json = LootLockerJson.PrettifyJsonString(json);
            }
            return json;
        }
    }

    public interface LootLockerLogListener
    {
        void Log(LootLockerLogger.LogLevel logLevel, string message);
    }
}