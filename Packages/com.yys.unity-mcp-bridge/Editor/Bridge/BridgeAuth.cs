using System;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using UnityMcp.Utils;
using UnityEngine;

namespace UnityMcp.Bridge
{
    /// <summary>
    /// 为 Bridge 生成并校验本地 token。token 写入目标工程的 Library/UnityMcp/bridge.token，
    /// 由本机 MCP Server 读取后通过请求头携带，避免浏览器 CSRF 和误连。
    /// </summary>
    public static class BridgeAuth
    {
        public const string HeaderName = "X-Unity-Mcp-Token";

        private static readonly object LockObject = new object();
        private static volatile string _token;
        private static volatile string _tokenFilePath;

        public static string Token
        {
            get
            {
                EnsureToken();
                return _token;
            }
        }

        public static string TokenFilePath
        {
            get
            {
                EnsureToken();
                return _tokenFilePath;
            }
        }

        /// <summary>
        /// 在主线程初始化 token 与 token 文件。HTTP 线程只读取内存中的 token。
        /// </summary>
        public static void EnsureToken()
        {
            if (!string.IsNullOrEmpty(_token))
            {
                return;
            }

            lock (LockObject)
            {
                if (!string.IsNullOrEmpty(_token))
                {
                    return;
                }

                string token = null;
                string tokenPath = null;
                try
                {
                    var bytes = new byte[32];
                    using (var rng = RandomNumberGenerator.Create())
                    {
                        rng.GetBytes(bytes);
                    }

                    var builder = new StringBuilder(bytes.Length * 2);
                    foreach (var value in bytes)
                    {
                        builder.Append(value.ToString("x2"));
                    }

                    token = builder.ToString();
                    var directory = Path.Combine(AssetPathUtil.GetProjectRoot(), "Library", "UnityMcp");
                    Directory.CreateDirectory(directory);
                    tokenPath = Path.Combine(directory, "bridge.token");
                    File.WriteAllText(tokenPath, token + Environment.NewLine, new UTF8Encoding(false));
                }
                catch (Exception ex)
                {
                    // 写入失败时仍保留内存 token；用户可在窗口中关闭 Require Auth Token。
                    BridgeLogger.Error("Failed to initialize bridge auth token: " + ex.Message);
                }

                _tokenFilePath = tokenPath;
                _token = token;
            }
        }

        /// <summary>
        /// 校验请求头中的 token；RequireAuthToken 关闭时直接放行。
        /// </summary>
        public static bool Validate(HttpListenerRequest request)
        {
            if (!McpHealthState.AuthRequired)
            {
                return true;
            }

            var expected = _token;
            if (string.IsNullOrEmpty(expected) || request == null)
            {
                return false;
            }

            var provided = request.Headers[HeaderName];
            return FixedTimeEquals(provided, expected);
        }

        /// <summary>
        /// 域重载或 Bridge 停止时清除内存 token；下次启动会重新生成。
        /// </summary>
        public static void Reset()
        {
            lock (LockObject)
            {
                _token = null;
                _tokenFilePath = null;
            }
        }

        private static bool FixedTimeEquals(string provided, string expected)
        {
            if (provided == null || provided.Length != expected.Length)
            {
                return false;
            }

            var difference = 0;
            for (var i = 0; i < provided.Length; i++)
            {
                difference |= provided[i] ^ expected[i];
            }

            return difference == 0;
        }
    }
}
