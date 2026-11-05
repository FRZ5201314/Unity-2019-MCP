using System;
using System.Collections.Generic;
using System.IO;
using UnityMcp.Models;
using UnityMcp.Utils;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace UnityMcp.Commands
{
    public static class SceneCommands
    {
        public static object GetActive(Dictionary<string, object> parameters)
        {
            var scene = SceneManager.GetActiveScene();
            return new
            {
                name = scene.name,
                path = scene.path,
                isDirty = scene.isDirty,
                isLoaded = scene.isLoaded,
                rootCount = scene.rootCount
            };
        }

        public static object Save(Dictionary<string, object> parameters)
        {
            var scene = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(scene.path))
            {
                // 无路径场景会弹出保存对话框并阻塞主线程，MCP 调用必须显式使用 saveAs。
                throw new McpCommandException(
                    "INVALID_PARAMS",
                    "Scene has never been saved. Use scene.saveAs with an asset path instead.",
                    new { name = scene.name });
            }

            var ok = EditorSceneManager.SaveScene(scene);
            return new { saved = ok, path = scene.path, name = scene.name };
        }

        public static object New(Dictionary<string, object> parameters)
        {
            var setup = ParamUtil.Get(parameters, "setup", "DefaultGameObjects");
            var mode = ParamUtil.Get(parameters, "mode", "Single");
            ValidateSetup(setup);
            ValidateMode(mode);

            if (mode == "Single")
            {
                EnsureCanDiscardUnsaved(parameters, "scene.new");
            }

            var scene = EditorSceneManager.NewScene(ParseNewSceneSetup(setup), ParseNewSceneMode(mode));
            return ToSceneDto(scene);
        }

        public static object Open(Dictionary<string, object> parameters)
        {
            var path = AssetPathUtil.RequireAssetFile(ParamUtil.RequiredString(parameters, "path"), ".unity");
            var mode = ParamUtil.Get(parameters, "mode", "Single");
            ValidateMode(mode);

            if (mode == "Single")
            {
                EnsureCanDiscardUnsaved(parameters, "scene.open");
            }

            var scene = EditorSceneManager.OpenScene(path, ParseOpenSceneMode(mode));
            return ToSceneDto(scene);
        }

        public static object SaveAs(Dictionary<string, object> parameters)
        {
            BridgeSettings.EnsureAssetWriteAllowed();

            var path = AssetPathUtil.RequireAssetFile(ParamUtil.RequiredString(parameters, "path"), ".unity");
            var overwrite = ParamUtil.Get(parameters, "overwrite", false);
            var fullPath = AssetPathUtil.GetFullPath(path);
            if (File.Exists(fullPath) && !overwrite)
            {
                throw new McpCommandException(
                    "ASSET_EXISTS",
                    "Scene already exists: " + path + ". Pass overwrite=true to replace it.",
                    new { assetPath = path });
            }

            AssetPathUtil.EnsureAssetDirectory(path);
            var scene = SceneManager.GetActiveScene();
            var ok = EditorSceneManager.SaveScene(scene, path);
            return new { saved = ok, path = scene.path, name = scene.name };
        }

        public static object GetDirty(Dictionary<string, object> parameters)
        {
            var scene = SceneManager.GetActiveScene();
            return new { isDirty = scene.isDirty, path = scene.path, name = scene.name };
        }

        private static void EnsureCanDiscardUnsaved(Dictionary<string, object> parameters, string operation)
        {
            var discardUnsaved = ParamUtil.Get(parameters, "discardUnsaved", false);
            if (discardUnsaved)
            {
                return;
            }

            var dirtyScenes = new List<object>();
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene.isLoaded && scene.isDirty)
                {
                    dirtyScenes.Add(new { name = scene.name, path = scene.path });
                }
            }

            if (dirtyScenes.Count == 0)
            {
                return;
            }

            throw new McpCommandException(
                "SCENE_DIRTY",
                "Loaded scenes have unsaved changes. Save them first or pass discardUnsaved=true to continue.",
                new { operation = operation, scenes = dirtyScenes });
        }

        private static object ToSceneDto(Scene scene)
        {
            return new
            {
                name = scene.name,
                path = scene.path,
                isDirty = scene.isDirty,
                isLoaded = scene.isLoaded,
                rootCount = scene.rootCount
            };
        }

        private static void ValidateSetup(string value)
        {
            if (value != "DefaultGameObjects" && value != "EmptyScene")
            {
                throw new ArgumentException("Invalid setup: " + value + ". Expected DefaultGameObjects or EmptyScene.");
            }
        }

        private static void ValidateMode(string value)
        {
            if (value != "Single" && value != "Additive")
            {
                throw new ArgumentException("Invalid mode: " + value + ". Expected Single or Additive.");
            }
        }

        private static NewSceneSetup ParseNewSceneSetup(string value)
        {
            return value == "EmptyScene" ? NewSceneSetup.EmptyScene : NewSceneSetup.DefaultGameObjects;
        }

        private static NewSceneMode ParseNewSceneMode(string value)
        {
            return value == "Additive" ? NewSceneMode.Additive : NewSceneMode.Single;
        }

        private static OpenSceneMode ParseOpenSceneMode(string value)
        {
            return value == "Additive" ? OpenSceneMode.Additive : OpenSceneMode.Single;
        }
    }
}
