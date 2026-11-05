using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace UnityMcp.Utils
{
    /// <summary>
    /// 统一校验并规范化 Assets 下的路径，阻止通过 ".."、绝对路径等方式越出工程目录。
    /// 所有命令中的资产读写都应优先经过这里，而不是直接使用 File/Directory API。
    /// </summary>
    public static class AssetPathUtil
    {
        private const string AssetsRootName = "Assets";

        /// <summary>
        /// 将路径规范化为 "Assets/xxx" 形式，并拒绝绝对路径、越界路径和 ".." 段。
        /// </summary>
        public static string NormalizeAssetPath(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                throw new ArgumentException("Asset path is required.");
            }

            var normalized = path.Replace('\\', '/').Trim();
            if (normalized.Length == 0)
            {
                throw new ArgumentException("Asset path is required.");
            }

            if (normalized.StartsWith("/", StringComparison.Ordinal) || Path.IsPathRooted(normalized))
            {
                throw new ArgumentException("Asset path must be relative to the project: " + path);
            }

            var segments = normalized.Split('/');
            var kept = new List<string>();
            foreach (var segment in segments)
            {
                if (segment.Length == 0 || segment == ".")
                {
                    continue;
                }

                if (segment == "..")
                {
                    throw new ArgumentException("Asset path must not contain '..': " + path);
                }

                kept.Add(segment);
            }

            if (kept.Count == 0 || !string.Equals(kept[0], AssetsRootName, StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("Asset path must be under Assets/: " + path);
            }

            if (kept.Count == 1)
            {
                return AssetsRootName;
            }

            return AssetsRootName + "/" + string.Join("/", kept.GetRange(1, kept.Count - 1).ToArray());
        }

        /// <summary>
        /// 校验任意 Assets 下的路径（文件或目录）。
        /// </summary>
        public static string RequireAssetPath(string path)
        {
            var normalized = NormalizeAssetPath(path);
            EnsureUnderAssets(normalized);
            return normalized;
        }

        /// <summary>
        /// 校验 Assets 下具有指定扩展名的文件路径。
        /// </summary>
        public static string RequireAssetFile(string path, string extension)
        {
            var normalized = RequireAssetPath(path);
            if (!normalized.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("Asset path must end with " + extension + ": " + path);
            }

            return normalized;
        }

        /// <summary>
        /// 校验 Assets 下的目录路径；"Assets" 本身也允许。
        /// </summary>
        public static string RequireAssetFolder(string path)
        {
            return RequireAssetPath(path);
        }

        /// <summary>
        /// 获取资产路径对应的绝对路径。
        /// </summary>
        public static string GetFullPath(string assetPath)
        {
            var normalized = NormalizeAssetPath(assetPath);
            var assetsRoot = GetAssetsRoot();
            if (string.Equals(normalized, AssetsRootName, StringComparison.OrdinalIgnoreCase))
            {
                return assetsRoot;
            }

            var relative = normalized.Substring(AssetsRootName.Length + 1);
            return Path.GetFullPath(Path.Combine(assetsRoot, relative));
        }

        /// <summary>
        /// 如果资产目录不存在则创建，并刷新 AssetDatabase。
        /// </summary>
        public static void EnsureAssetDirectory(string assetPath)
        {
            var normalized = NormalizeAssetPath(assetPath);
            var directory = Path.GetDirectoryName(normalized);
            if (string.IsNullOrEmpty(directory))
            {
                return;
            }

            var folder = RequireAssetFolder(directory.Replace('\\', '/'));
            var fullPath = GetFullPath(folder);
            if (!Directory.Exists(fullPath))
            {
                Directory.CreateDirectory(fullPath);
                AssetDatabase.Refresh();
            }
        }

        /// <summary>
        /// 返回工程根目录（Assets 的上一级）。
        /// </summary>
        public static string GetProjectRoot()
        {
            var parent = Directory.GetParent(Application.dataPath);
            return parent != null ? parent.FullName : Application.dataPath;
        }

        private static string GetAssetsRoot()
        {
            return Path.GetFullPath(Application.dataPath);
        }

        private static void EnsureUnderAssets(string normalized)
        {
            var fullPath = GetFullPath(normalized);
            if (!IsUnder(fullPath, GetAssetsRoot()))
            {
                throw new ArgumentException("Asset path escapes the Assets folder: " + normalized);
            }
        }

        private static bool IsUnder(string fullPath, string root)
        {
            var normalizedRoot = root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            return string.Equals(fullPath, normalizedRoot, StringComparison.OrdinalIgnoreCase)
                || fullPath.StartsWith(normalizedRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
                || fullPath.StartsWith(normalizedRoot + Path.AltDirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
        }
    }
}
