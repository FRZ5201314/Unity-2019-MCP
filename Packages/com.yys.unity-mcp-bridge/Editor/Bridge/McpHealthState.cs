using System;
using System.Diagnostics;
using System.IO;
using UnityMcp.Utils;
using UnityEditor;
using UnityEngine;

namespace UnityMcp.Bridge
{
    /// <summary>
    /// 在主线程周期性生成 /health 快照，HTTP 线程直接读取该快照。
    /// 这样健康检查不再与长命令争抢主线程，也不会因为主线程被模态框阻塞而误判 Bridge 离线。
    /// </summary>
    public static class McpHealthState
    {
        public const int ProtocolVersion = 1;

        private const double RefreshIntervalSeconds = 1.0;
        private static readonly object LockObject = new object();
        private static readonly string InstanceId = Guid.NewGuid().ToString("N");
        private static readonly int ProcessId = ResolveProcessId();
        private static volatile object _snapshot;
        // 默认 true，避免主线程尚未初始化时误放行；Initialize/Refresh 会在主线程更新。
        private static volatile bool _authRequired = true;
        private static bool _initialized;
        private static double _lastRefresh;
        private static string _bridgeUrl;
        private static string _bridgeVersion;

        public static string BridgeVersion
        {
            get { return _bridgeVersion; }
        }

        /// <summary>
        /// HTTP 线程读取的认证开关快照，避免从非主线程访问 EditorPrefs。
        /// </summary>
        public static bool AuthRequired
        {
            get { return _authRequired; }
        }

        /// <summary>
        /// 必须在 Unity 主线程调用。
        /// </summary>
        public static void Initialize()
        {
            if (_initialized)
            {
                return;
            }

            _initialized = true;
            _bridgeVersion = ResolveBridgeVersion();
            EditorApplication.update += Update;
            Refresh();
        }

        public static void SetBridgeUrl(string url)
        {
            _bridgeUrl = url;
            Refresh();
        }

        /// <summary>
        /// HTTP 线程读取；不访问 Unity API。
        /// </summary>
        public static object GetSnapshot()
        {
            var snapshot = _snapshot;
            if (snapshot != null)
            {
                return snapshot;
            }

            return new
            {
                ok = true,
                service = "Unity MCP",
                protocolVersion = ProtocolVersion,
                bridgeVersion = _bridgeVersion,
                instanceId = InstanceId,
                authRequired = _authRequired,
                pid = ProcessId
            };
        }

        private static void Update()
        {
            var now = EditorApplication.timeSinceStartup;
            if (now - _lastRefresh < RefreshIntervalSeconds)
            {
                return;
            }

            Refresh();
        }

        private static void Refresh()
        {
            try
            {
                lock (LockObject)
                {
                    _lastRefresh = EditorApplication.timeSinceStartup;
                    _authRequired = BridgeSettings.RequireAuthToken;
                    _snapshot = BuildPayload();
                }
            }
            catch
            {
                // 退出/域重载期间 EditorPrefs 可能不可用；保留上一次快照或走 fallback。
            }
        }

        private static object BuildPayload()
        {
            var dataPath = Application.dataPath;
            var parent = Directory.GetParent(dataPath);
            var projectPath = parent != null ? parent.FullName : dataPath;

            return new
            {
                ok = true,
                service = "Unity MCP",
                protocolVersion = ProtocolVersion,
                bridgeVersion = _bridgeVersion,
                unityVersion = Application.unityVersion,
                bridgeUrl = _bridgeUrl,
                projectPath = projectPath.Replace('\\', '/'),
                productName = Application.productName,
                instanceId = InstanceId,
                authRequired = _authRequired,
                pid = ProcessId,
                config = BridgeSettings.ToDto()
            };
        }

        private static string ResolveBridgeVersion()
        {
            try
            {
                var packageInfo = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(McpHealthState).Assembly);
                return packageInfo != null ? packageInfo.version : null;
            }
            catch
            {
                return null;
            }
        }

        private static int ResolveProcessId()
        {
            try
            {
                using (var process = Process.GetCurrentProcess())
                {
                    return process.Id;
                }
            }
            catch
            {
                return 0;
            }
        }
    }
}
