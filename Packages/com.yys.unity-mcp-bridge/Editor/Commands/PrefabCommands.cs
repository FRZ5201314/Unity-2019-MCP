using System;
using System.Collections.Generic;
using System.IO;
using UnityMcp.Models;
using UnityMcp.Utils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace UnityMcp.Commands
{
    public static class PrefabCommands
    {
        public static object Create(Dictionary<string, object> parameters)
        {
            BridgeSettings.EnsureAssetWriteAllowed();

            var assetPath = AssetPathUtil.RequireAssetFile(ParamUtil.RequiredString(parameters, "assetPath"), ".prefab");
            var overwrite = ParamUtil.Get(parameters, "overwrite", false);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(assetPath) != null && !overwrite)
            {
                throw new McpCommandException(
                    "ASSET_EXISTS",
                    "Prefab already exists: " + assetPath + ". Pass overwrite=true to replace it.",
                    new { assetPath = assetPath });
            }

            AssetPathUtil.EnsureAssetDirectory(assetPath);
            var go = GameObjectPathUtil.ResolveRequired(parameters);
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, assetPath);
            if (prefab == null)
            {
                throw new McpCommandException("OPERATION_FAILED", "Failed to create prefab: " + assetPath, null);
            }

            AssetDatabase.ImportAsset(assetPath);
            return new { assetPath = assetPath, gameObject = DtoUtil.ToGameObjectDto(go) };
        }

        public static object Instantiate(Dictionary<string, object> parameters)
        {
            var assetPath = AssetPathUtil.RequireAssetFile(ParamUtil.RequiredString(parameters, "assetPath"), ".prefab");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null)
            {
                throw new McpCommandException("ASSET_NOT_FOUND", "Prefab asset not found: " + assetPath, null);
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            if (instance == null)
            {
                throw new McpCommandException("OPERATION_FAILED", "Failed to instantiate prefab: " + assetPath, null);
            }

            Undo.RegisterCreatedObjectUndo(instance, "MCP Instantiate Prefab");

            var parentPath = ParamUtil.Get<string>(parameters, "parentPath", null);
            var parentInstanceId = ParamUtil.Get(parameters, "parentInstanceId", 0);
            if (!string.IsNullOrEmpty(parentPath) || parentInstanceId != 0)
            {
                var parent = GameObjectPathUtil.ResolveOptional(parameters, "parentPath", "parentInstanceId");
                if (parent == null)
                {
                    UnityEngine.Object.DestroyImmediate(instance);
                    throw new McpNotFoundException(
                        "OBJECT_NOT_FOUND",
                        "Parent GameObject not found: " + (string.IsNullOrEmpty(parentPath) ? "instanceId=" + parentInstanceId : parentPath),
                        null);
                }

                instance.transform.SetParent(parent.transform);
            }

            EditorSceneManager.MarkSceneDirty(instance.scene);
            Selection.activeGameObject = instance;
            return DtoUtil.ToGameObjectDto(instance);
        }

        public static object Apply(Dictionary<string, object> parameters)
        {
            BridgeSettings.EnsureAssetWriteAllowed();

            var go = GameObjectPathUtil.ResolveRequired(parameters);
            var prefabRoot = PrefabUtility.GetOutermostPrefabInstanceRoot(go);
            if (prefabRoot == null)
            {
                throw new McpCommandException("INVALID_PARAMS", "GameObject is not part of a prefab instance: " + DtoUtil.ToGameObjectDto(go).path, null);
            }

            var assetPath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(prefabRoot);
            if (string.IsNullOrEmpty(assetPath))
            {
                throw new McpCommandException("ASSET_NOT_FOUND", "Prefab asset path not found for instance: " + DtoUtil.ToGameObjectDto(go).path, null);
            }

            PrefabUtility.ApplyPrefabInstance(prefabRoot, InteractionMode.AutomatedAction);
            AssetDatabase.SaveAssets();
            return new { applied = true, assetPath = assetPath, gameObject = DtoUtil.ToGameObjectDto(prefabRoot) };
        }
    }
}
