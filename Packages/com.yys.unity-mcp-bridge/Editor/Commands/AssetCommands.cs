using System.Collections.Generic;
using System.IO;
using UnityMcp.Models;
using UnityMcp.Utils;
using UnityEditor;
using UnityEngine;

namespace UnityMcp.Commands
{
    public static class AssetCommands
    {
        public static object Refresh(Dictionary<string, object> parameters)
        {
            AssetDatabase.Refresh();
            return new { refreshed = true };
        }

        public static object Find(Dictionary<string, object> parameters)
        {
            var filter = ParamUtil.RequiredString(parameters, "filter");
            var folders = ParamUtil.Get<string[]>(parameters, "folders", null);
            var offset = ParamUtil.Get(parameters, "offset", 0);
            var limit = ParamUtil.Get(parameters, "limit", 0);
            if (offset < 0)
            {
                throw new System.ArgumentException("offset must be >= 0.");
            }

            if (limit < 0)
            {
                throw new System.ArgumentException("limit must be >= 0.");
            }

            if (folders != null)
            {
                for (var i = 0; i < folders.Length; i++)
                {
                    folders[i] = AssetPathUtil.RequireAssetFolder(folders[i]);
                }
            }

            var guids = folders == null || folders.Length == 0
                ? AssetDatabase.FindAssets(filter)
                : AssetDatabase.FindAssets(filter, folders);

            var assets = new List<object>();
            var end = guids.Length;
            if (limit > 0 && offset + limit < end)
            {
                end = offset + limit;
            }

            for (var i = offset; i < end; i++)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[i]);
                assets.Add(ToAssetDto(path, guids[i]));
            }

            return new
            {
                assets = assets,
                totalCount = guids.Length,
                offset = offset,
                limit = limit,
                truncated = end < guids.Length
            };
        }

        public static object Load(Dictionary<string, object> parameters)
        {
            var assetPath = AssetPathUtil.RequireAssetPath(ParamUtil.RequiredString(parameters, "assetPath"));
            var asset = AssetDatabase.LoadAssetAtPath<Object>(assetPath);
            if (asset == null)
            {
                throw new McpCommandException("ASSET_NOT_FOUND", "Asset not found: " + assetPath, null);
            }

            return ToAssetDto(assetPath, AssetDatabase.AssetPathToGUID(assetPath));
        }

        public static object CreateFolder(Dictionary<string, object> parameters)
        {
            BridgeSettings.EnsureAssetWriteAllowed();

            var parentPath = AssetPathUtil.RequireAssetFolder(ParamUtil.Get(parameters, "parentPath", "Assets"));
            var name = ParamUtil.RequiredString(parameters, "name");
            if (name.IndexOf('/') >= 0 || name.IndexOf('\\') >= 0 || name == "." || name == "..")
            {
                throw new System.ArgumentException("Folder name must not contain path separators or '..': " + name);
            }

            if (!AssetDatabase.IsValidFolder(parentPath))
            {
                throw new McpCommandException("ASSET_NOT_FOUND", "Parent folder not found: " + parentPath, null);
            }

            var guid = AssetDatabase.CreateFolder(parentPath, name);
            var path = AssetDatabase.GUIDToAssetPath(guid);
            return new { created = true, path = path, guid = guid };
        }

        public static object Delete(Dictionary<string, object> parameters)
        {
            if (!BridgeSettings.AllowAssetDelete)
            {
                throw new McpCommandException("OPERATION_BLOCKED", "Asset delete operations are disabled by Unity MCP bridge command permissions.", BridgeSettings.ToDto());
            }

            var assetPath = AssetPathUtil.RequireAssetPath(ParamUtil.RequiredString(parameters, "assetPath"));
            if (string.Equals(assetPath, "Assets", System.StringComparison.OrdinalIgnoreCase))
            {
                throw new McpCommandException("INVALID_PARAMS", "Refusing to delete the Assets root folder.", null);
            }

            if (AssetDatabase.LoadAssetAtPath<Object>(assetPath) == null && !AssetDatabase.IsValidFolder(assetPath))
            {
                throw new McpCommandException("ASSET_NOT_FOUND", "Asset not found: " + assetPath, null);
            }

            var ok = AssetDatabase.DeleteAsset(assetPath);
            return new { deleted = ok, assetPath = assetPath };
        }

        private static object ToAssetDto(string path, string guid)
        {
            // 只读取主资源类型，避免为了元数据把每个资源都完整加载进内存。
            var assetType = AssetDatabase.GetMainAssetTypeAtPath(path);
            return new
            {
                path = path,
                guid = guid,
                name = Path.GetFileNameWithoutExtension(path),
                typeName = assetType != null ? assetType.Name : null
            };
        }
    }
}
