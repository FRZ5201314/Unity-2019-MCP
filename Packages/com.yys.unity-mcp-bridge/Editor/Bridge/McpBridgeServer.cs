using System;
using UnityMcp.Utils;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEngine;

namespace UnityMcp.Bridge
{
    [InitializeOnLoad]
    public static class McpBridgeServer
    {
        public const string Host = "127.0.0.1";
        public const int PreferredPort = 8765;
        public const int MaxPort = 8775;
        private const int TimeoutMs = 30000;
        private static McpHttpListener _listener;
        private static bool _retryQueued;

        public static bool IsRunning
        {
            get { return _listener != null; }
        }

        public static string CurrentPrefix
        {
            get { return _listener != null ? _listener.Prefix : null; }
        }

        static McpBridgeServer()
        {
            MainThreadDispatcher.Initialize();
            if (IsAssetImportWorker())
            {
                BridgeLogger.Info("Unity MCP bridge skipped in AssetImportWorker process.");
                return;
            }

            McpHealthState.Initialize();
            BridgeAuth.EnsureToken();
            Start();
            EditorApplication.delayCall += Start;
            AssemblyReloadEvents.beforeAssemblyReload += Stop;
            EditorApplication.quitting += Stop;
        }

        [DidReloadScripts]
        private static void OnScriptsReloaded()
        {
            MainThreadDispatcher.Initialize();
            if (IsAssetImportWorker())
            {
                return;
            }

            McpHealthState.Initialize();
            BridgeAuth.EnsureToken();
            Start();
            EditorApplication.delayCall += Start;
        }

        public static void Start()
        {
            if (IsAssetImportWorker())
            {
                return;
            }

            if (_listener != null)
            {
                return;
            }

            McpHealthState.Initialize();
            BridgeAuth.EnsureToken();

            for (var port = PreferredPort; port <= MaxPort; port++)
            {
                try
                {
                    _listener = new McpHttpListener(Host, port, TimeoutMs);
                    _listener.Start();
                    McpHealthState.SetBridgeUrl(_listener.Prefix.TrimEnd('/'));
                    BridgeLogger.Info("Bridge started on " + _listener.Prefix);
                    return;
                }
                catch (Exception ex)
                {
                    if (_listener != null)
                    {
                        try
                        {
                            _listener.Stop();
                        }
                        catch
                        {
                            // Ignore cleanup failures while trying the next port.
                        }
                    }

                    _listener = null;
                    BridgeLogger.Warning("Failed to start bridge on port " + port + ": " + ex.Message);
                    if (port == MaxPort)
                    {
                        Debug.LogError("Failed to start Unity MCP bridge: " + ex.Message);
                        QueueStartRetry();
                    }
                }
            }
        }

        public static void Stop()
        {
            if (_listener == null)
            {
                BridgeAuth.Reset();
                return;
            }

            try
            {
                _listener.Stop();
            }
            catch (Exception ex)
            {
                BridgeLogger.Warning("Failed to stop bridge cleanly: " + ex.Message);
            }

            _listener = null;
            McpHealthState.SetBridgeUrl(null);
            BridgeAuth.Reset();
            BridgeLogger.Info("Bridge stopped.");
        }

        private static bool IsAssetImportWorker()
        {
            try
            {
                foreach (var argument in Environment.GetCommandLineArgs())
                {
                    if (string.Equals(argument, "-adb2", StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }

                    if (argument.IndexOf("AssetImportWorker", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return true;
                    }
                }
            }
            catch
            {
                // 命令行读取失败时按正常 Editor 处理。
            }

            return false;
        }

        private static void QueueStartRetry()
        {
            if (_retryQueued)
            {
                return;
            }

            _retryQueued = true;
            EditorApplication.delayCall += () =>
            {
                _retryQueued = false;
                Start();
            };
        }
    }
}
