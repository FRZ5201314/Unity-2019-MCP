using UnityMcp.Models;
using UnityEditor;

namespace UnityMcp.Utils
{
    public static class BridgeSettings
    {
        // 保留旧 key，避免升级后用户已关闭的删除权限被重置为默认开启。
        private const string AllowSceneDeleteKey = "UnityMcp.AllowDelete";
        private const string AllowScriptWriteKey = "UnityMcp.AllowScriptWrite";
        private const string AllowAssetDeleteKey = "UnityMcp.AllowAssetDelete";
        private const string AllowAssetWriteKey = "UnityMcp.AllowAssetWrite";
        private const string RequireAuthTokenKey = "UnityMcp.RequireAuthToken";
        private const string MaxScreenshotsKey = "UnityMcp.MaxScreenshots";

        public static int MaxScreenshots
        {
            get { return EditorPrefs.GetInt(MaxScreenshotsKey, 20); }
            set { EditorPrefs.SetInt(MaxScreenshotsKey, UnityEngine.Mathf.Max(0, value)); }
        }

        public static bool AllowSceneDelete
        {
            get { return EditorPrefs.GetBool(AllowSceneDeleteKey, true); }
            set { EditorPrefs.SetBool(AllowSceneDeleteKey, value); }
        }

        public static bool AllowScriptWrite
        {
            get { return EditorPrefs.GetBool(AllowScriptWriteKey, true); }
            set { EditorPrefs.SetBool(AllowScriptWriteKey, value); }
        }

        public static bool AllowAssetDelete
        {
            get { return EditorPrefs.GetBool(AllowAssetDeleteKey, true); }
            set { EditorPrefs.SetBool(AllowAssetDeleteKey, value); }
        }

        /// <summary>
        /// 控制 Prefab/Material/Scene 保存等资产写入命令。默认开启，关闭后返回 OPERATION_BLOCKED。
        /// </summary>
        public static bool AllowAssetWrite
        {
            get { return EditorPrefs.GetBool(AllowAssetWriteKey, true); }
            set { EditorPrefs.SetBool(AllowAssetWriteKey, value); }
        }

        /// <summary>
        /// 是否要求 MCP Server 携带 bridge.token。默认开启，旧版 Server 可在窗口中临时关闭。
        /// </summary>
        public static bool RequireAuthToken
        {
            get { return EditorPrefs.GetBool(RequireAuthTokenKey, true); }
            set { EditorPrefs.SetBool(RequireAuthTokenKey, value); }
        }

        public static void EnsureAssetWriteAllowed()
        {
            if (!AllowAssetWrite)
            {
                throw new McpCommandException(
                    "OPERATION_BLOCKED",
                    "Asset write operations are disabled by Unity MCP bridge command permissions.",
                    ToDto());
            }
        }

        public static object ToDto()
        {
            return new
            {
                allowSceneDelete = AllowSceneDelete,
                allowScriptWrite = AllowScriptWrite,
                allowAssetDelete = AllowAssetDelete,
                allowAssetWrite = AllowAssetWrite,
                requireAuthToken = RequireAuthToken,
                maxScreenshots = MaxScreenshots,
                logPath = BridgeLogger.LogPath
            };
        }
    }
}
