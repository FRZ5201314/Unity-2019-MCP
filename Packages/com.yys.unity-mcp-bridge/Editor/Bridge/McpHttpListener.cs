using System;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using UnityMcp.Models;
using UnityMcp.Utils;
using UnityEditor;
using UnityEngine;

namespace UnityMcp.Bridge
{
    public class McpHttpListener
    {
        private const int MaxRequestBodyBytes = 10 * 1024 * 1024;
        private const int DefaultCompileWaitMs = 20000;
        private const int MaxRequestsPerSecond = 200;

        private class ScriptAttachWaitStatus
        {
            public bool isUpdating;
            public bool isCompiling;
            public bool typeFound;
            public int candidateCount;
            public string[] candidates;
        }

        private class CapturedLog
        {
            public string timeUtc;
            public string type;
            public string condition;
            public string stackTrace;
        }

        private readonly string _host;
        private readonly int _port;
        private readonly string _prefix;
        private readonly int _timeoutMs;
        private readonly object _rateLock = new object();
        private long _rateWindowTicks;
        private int _rateCount;
        private HttpListener _listener;
        private Thread _thread;
        private volatile bool _running;
        private static readonly object CapturedLogsLock = new object();
        private static readonly System.Collections.Generic.List<CapturedLog> CapturedLogs = new System.Collections.Generic.List<CapturedLog>();
        private static bool _logCaptureInitialized;

        public McpHttpListener(string host, int port, int timeoutMs)
        {
            _host = host;
            _port = port;
            _prefix = "http://" + host + ":" + port + "/";
            _timeoutMs = timeoutMs;
            EnsureLogCaptureInitialized();
        }

        public string Prefix
        {
            get { return _prefix; }
        }

        public void Start()
        {
            if (_running)
            {
                return;
            }

            _listener = new HttpListener();
            _listener.Prefixes.Add(_prefix);
            _listener.Start();
            _running = true;
            _thread = new Thread(ListenLoop);
            _thread.IsBackground = true;
            _thread.Start();
            McpHealthState.Initialize();
            McpHealthState.SetBridgeUrl(_prefix.TrimEnd('/'));
            BridgeLogger.Info("Unity MCP bridge listening on " + _prefix);
        }

        public void Stop()
        {
            _running = false;

            var listener = _listener;
            _listener = null;
            if (listener != null)
            {
                try
                {
                    listener.Close();
                }
                catch
                {
                    // 关闭阶段的异常不影响后续域重载。
                }
            }

            var thread = _thread;
            _thread = null;
            if (thread != null && thread.IsAlive)
            {
                try
                {
                    thread.Join(200);
                }
                catch
                {
                    // Ignore shutdown races.
                }
            }
        }

        private void ListenLoop()
        {
            while (_running)
            {
                var listener = _listener;
                if (listener == null)
                {
                    break;
                }

                try
                {
                    var context = listener.GetContext();
                    ThreadPool.QueueUserWorkItem(_ => Handle(context));
                }
                catch (Exception ex)
                {
                    if (!_running)
                    {
                        break;
                    }

                    if (!(ex is ThreadAbortException))
                    {
                        BridgeLogger.Error("Unity MCP listener error: " + ex);
                    }
                }
            }
        }

        private void Handle(HttpListenerContext context)
        {
            try
            {
                if (!IsAllowedHost(context.Request))
                {
                    WriteJson(context, 200, McpCommandResponse.Fail(null, "HOST_FORBIDDEN", "Only loopback Host headers are accepted.", null));
                    return;
                }

                if (context.Request.HttpMethod == "GET" && context.Request.Url.AbsolutePath == "/health")
                {
                    // 使用主线程缓存的快照，避免健康检查排队等待长命令。
                    WriteJson(context, 200, McpHealthState.GetSnapshot());
                    return;
                }

                if (context.Request.HttpMethod == "POST" && context.Request.Url.AbsolutePath == "/command")
                {
                    // 限流放在认证前，避免未授权请求绕过限流。
                    if (IsRateLimited())
                    {
                        WriteJson(context, 200, McpCommandResponse.Fail(null, "RATE_LIMITED", "Too many requests. Slow down and retry.", null));
                        return;
                    }

                    var rejection = ValidateCommandRequest(context.Request);
                    if (rejection != null)
                    {
                        WriteJson(context, 200, rejection);
                        return;
                    }

                    if (context.Request.ContentLength64 > MaxRequestBodyBytes)
                    {
                        WriteJson(context, 200, McpCommandResponse.Fail(null, "REQUEST_TOO_LARGE", "Request body exceeds the 10 MB limit.", null));
                        return;
                    }

                    string body;
                    try
                    {
                        body = ReadBody(context.Request, MaxRequestBodyBytes);
                    }
                    catch (Exception ex)
                    {
                        WriteJson(context, 200, McpCommandResponse.Fail(null, "REQUEST_TOO_LARGE", ex.Message, null));
                        return;
                    }

                    McpCommandRequest request;
                    try
                    {
                        request = JsonUtil.FromJson<McpCommandRequest>(body);
                    }
                    catch (Exception ex)
                    {
                        WriteJson(context, 200, McpCommandResponse.Fail(null, "INVALID_PARAMS", "Invalid JSON request body: " + ex.Message, null));
                        return;
                    }

                    var commandName = request == null ? "<invalid>" : request.command;
                    BridgeLogger.Info("Command received: " + commandName);
                    var waitError = WaitForCompilationIfNeeded(request);
                    if (waitError != null)
                    {
                        BridgeLogger.Warning("Command wait failed: " + commandName + " " + waitError.error.code);
                        WriteJson(context, 200, waitError);
                        return;
                    }

                    var response = (McpCommandResponse)MainThreadDispatcher.Invoke(
                        () => McpCommandDispatcher.Execute(request),
                        _timeoutMs);
                    if (response.ok)
                    {
                        BridgeLogger.Info("Command completed: " + commandName);
                    }
                    else
                    {
                        BridgeLogger.Warning("Command failed: " + commandName + " " + response.error.code + " " + response.error.message);
                    }
                    WriteJson(context, 200, response);
                    return;
                }

                WriteJson(context, 404, new { ok = false, error = "Not found" });
            }
            catch (Exception ex)
            {
                if (!_running || ex is ThreadAbortException)
                {
                    return;
                }

                BridgeLogger.Error("HTTP handler failed: " + ex);
                WriteJson(context, 200, McpCommandResponse.Fail(null, "OPERATION_FAILED", ex.Message, ex.ToString()));
            }
        }

        private bool IsRateLimited()
        {
            lock (_rateLock)
            {
                var now = DateTime.UtcNow.Ticks;
                if (now - _rateWindowTicks >= TimeSpan.TicksPerSecond)
                {
                    _rateWindowTicks = now;
                    _rateCount = 0;
                }

                _rateCount++;
                return _rateCount > MaxRequestsPerSecond;
            }
        }

        private bool IsAllowedHost(HttpListenerRequest request)
        {
            var hostHeader = request.Headers["Host"];
            if (string.IsNullOrEmpty(hostHeader))
            {
                // HTTP/1.0 客户端可能不带 Host；真正需要防的是浏览器/DNS rebinding 提供的非 loopback Host。
                return true;
            }

            var expected = _host + ":" + _port;
            if (string.Equals(hostHeader, expected, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return string.Equals(hostHeader, "localhost:" + _port, StringComparison.OrdinalIgnoreCase);
        }

        private static McpCommandResponse ValidateCommandRequest(HttpListenerRequest request)
        {
            var origin = request.Headers["Origin"];
            if (!string.IsNullOrEmpty(origin))
            {
                return McpCommandResponse.Fail(
                    null,
                    "ORIGIN_FORBIDDEN",
                    "Cross-origin requests are not allowed. Configure the MCP Server to call the bridge directly.",
                    null);
            }

            var contentType = request.ContentType;
            if (string.IsNullOrEmpty(contentType) || !contentType.StartsWith("application/json", StringComparison.OrdinalIgnoreCase))
            {
                return McpCommandResponse.Fail(
                    null,
                    "INVALID_CONTENT_TYPE",
                    "Content-Type must be application/json.",
                    null);
            }

            if (!BridgeAuth.Validate(request))
            {
                return McpCommandResponse.Fail(
                    null,
                    "UNAUTHORIZED",
                    "Missing or invalid " + BridgeAuth.HeaderName + ". Read Library/UnityMcp/bridge.token or disable Require Auth Token in Tools > Unity MCP.",
                    null);
            }

            return null;
        }

        private static string ReadBody(HttpListenerRequest request, int maxChars)
        {
            using (var reader = new StreamReader(request.InputStream, request.ContentEncoding ?? Encoding.UTF8))
            {
                var builder = new StringBuilder();
                var buffer = new char[8192];
                while (true)
                {
                    var read = reader.Read(buffer, 0, buffer.Length);
                    if (read <= 0)
                    {
                        break;
                    }

                    builder.Append(buffer, 0, read);
                    if (builder.Length > maxChars)
                    {
                        throw new InvalidOperationException("Request body exceeds the 10 MB limit.");
                    }
                }

                return builder.ToString();
            }
        }

        private McpCommandResponse WaitForCompilationIfNeeded(McpCommandRequest request)
        {
            if (request == null || request.command != "script.attach")
            {
                return null;
            }

            var defaultTimeout = Math.Min(_timeoutMs, DefaultCompileWaitMs);
            var requestedTimeout = ParamUtil.Get(request.@params, "compileTimeoutMs", defaultTimeout);
            var timeoutMs = Math.Max(1000, Math.Min(requestedTimeout, _timeoutMs));
            var typeName = ParamUtil.Get<string>(request.@params, "typeName", null);
            var start = DateTime.UtcNow;
            var lastStatus = new ScriptAttachWaitStatus();
            while (true)
            {
                try
                {
                    lastStatus = (ScriptAttachWaitStatus)MainThreadDispatcher.Invoke(
                        () => GetScriptAttachWaitStatus(typeName),
                        1000);
                }
                catch (TimeoutException)
                {
                    // 主线程正忙（编译、导入或模态框）时继续等待，直到总超时。
                    lastStatus = new ScriptAttachWaitStatus { isUpdating = true, isCompiling = true };
                }

                if (lastStatus.typeFound && !lastStatus.isCompiling)
                {
                    return null;
                }

                if (!lastStatus.isUpdating && !lastStatus.isCompiling && lastStatus.candidateCount > 1)
                {
                    return McpCommandResponse.Fail(
                        request.id,
                        "TYPE_AMBIGUOUS",
                        "Script component type is ambiguous: " + typeName,
                        BuildScriptAttachFailureDetails(typeName, timeoutMs, start, lastStatus, "type_ambiguous"));
                }

                if ((DateTime.UtcNow - start).TotalMilliseconds >= timeoutMs)
                {
                    var reason = lastStatus.isUpdating || lastStatus.isCompiling ? "unity_compiling" : "type_not_available";
                    return McpCommandResponse.Fail(
                        request.id,
                        lastStatus.isUpdating || lastStatus.isCompiling ? "UNITY_COMPILING" : "SCRIPT_COMPILE_FAILED",
                        lastStatus.isUpdating || lastStatus.isCompiling
                            ? "Unity is still importing or compiling after " + timeoutMs + "ms."
                            : "Script component type is not available after " + timeoutMs + "ms: " + typeName,
                        BuildScriptAttachFailureDetails(typeName, timeoutMs, start, lastStatus, reason));
                }

                Thread.Sleep(200);
            }
        }

        private static ScriptAttachWaitStatus GetScriptAttachWaitStatus(string typeName)
        {
            EditorApplication.QueuePlayerLoopUpdate();

            var candidates = new System.Collections.Generic.List<string>();
            var type = TypeResolver.ResolveComponentType(typeName, out candidates);
            return new ScriptAttachWaitStatus
            {
                isUpdating = EditorApplication.isUpdating,
                isCompiling = EditorApplication.isCompiling,
                typeFound = type != null,
                candidateCount = candidates.Count,
                candidates = candidates.ToArray()
            };
        }

        private static object BuildScriptAttachFailureDetails(
            string typeName,
            int timeoutMs,
            DateTime start,
            ScriptAttachWaitStatus status,
            string reason)
        {
            return new
            {
                reason = reason,
                typeName = typeName,
                timeoutMs = timeoutMs,
                elapsedMs = (int)(DateTime.UtcNow - start).TotalMilliseconds,
                isUpdating = status.isUpdating,
                isCompiling = status.isCompiling,
                typeFound = status.typeFound,
                candidateCount = status.candidateCount,
                candidates = status.candidates,
                recentErrors = GetRecentCapturedErrors(start.AddSeconds(-2)),
                hint = "Check Unity Console compile errors and ensure the class name, namespace, file name, and MonoBehaviour inheritance match the requested typeName."
            };
        }

        private static void EnsureLogCaptureInitialized()
        {
            if (_logCaptureInitialized)
            {
                return;
            }

            _logCaptureInitialized = true;
            Application.logMessageReceived += CaptureLogMessage;
        }

        private static void CaptureLogMessage(string condition, string stackTrace, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert)
            {
                return;
            }

            lock (CapturedLogsLock)
            {
                CapturedLogs.Add(new CapturedLog
                {
                    timeUtc = DateTime.UtcNow.ToString("o"),
                    type = type.ToString(),
                    condition = condition,
                    stackTrace = stackTrace
                });

                while (CapturedLogs.Count > 50)
                {
                    CapturedLogs.RemoveAt(0);
                }
            }
        }

        private static CapturedLog[] GetRecentCapturedErrors(DateTime sinceUtc)
        {
            var recent = new System.Collections.Generic.List<CapturedLog>();
            lock (CapturedLogsLock)
            {
                foreach (var log in CapturedLogs)
                {
                    DateTime logTime;
                    if (!DateTime.TryParse(log.timeUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out logTime))
                    {
                        continue;
                    }

                    if (logTime.Kind == DateTimeKind.Local)
                    {
                        logTime = logTime.ToUniversalTime();
                    }

                    if (logTime < sinceUtc)
                    {
                        continue;
                    }

                    recent.Add(log);
                }
            }

            return recent.ToArray();
        }

        private void WriteJson(HttpListenerContext context, int statusCode, object payload)
        {
            try
            {
                var json = JsonUtil.ToJson(payload);
                var bytes = Encoding.UTF8.GetBytes(json);
                context.Response.StatusCode = statusCode;
                context.Response.ContentType = "application/json; charset=utf-8";
                context.Response.ContentLength64 = bytes.Length;
                context.Response.OutputStream.Write(bytes, 0, bytes.Length);
                context.Response.OutputStream.Close();
            }
            catch (Exception ex)
            {
                if (_running && !(ex is ThreadAbortException))
                {
                    BridgeLogger.Warning("Failed to write HTTP response: " + ex.Message);
                }
            }
        }
    }
}
