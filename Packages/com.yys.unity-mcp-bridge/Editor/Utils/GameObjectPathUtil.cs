using System;
using System.Collections.Generic;
using UnityMcp.Models;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UnityMcp.Utils
{
    public static class GameObjectPathUtil
    {
        public static string GetPath(GameObject go)
        {
            if (go == null)
            {
                return null;
            }

            var path = go.name;
            var parent = go.transform.parent;
            while (parent != null)
            {
                path = parent.name + "/" + path;
                parent = parent.parent;
            }

            return path;
        }

        /// <summary>
        /// 按 Hierarchy 路径查找对象，包含未激活对象。
        /// 先使用 GameObject.Find 兼容原有行为，再遍历已加载场景作为兜底。
        /// </summary>
        public static GameObject Find(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return null;
            }

            var active = GameObject.Find(path);
            if (active != null)
            {
                return active;
            }

            var segments = path.Replace('\\', '/').Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
            if (segments.Length == 0)
            {
                return null;
            }

            var activeScene = SceneManager.GetActiveScene();
            var found = FindInScene(activeScene, segments);
            if (found != null)
            {
                return found;
            }

            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded || scene.handle == activeScene.handle)
                {
                    continue;
                }

                found = FindInScene(scene, segments);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        /// <summary>
        /// 通过 instanceId 精确定位对象，适合路径重名或对象未激活的场景。
        /// </summary>
        public static GameObject FindByInstanceId(int instanceId)
        {
            // Unity instanceId 可能为负数，0 才表示“未提供”。
            if (instanceId == 0)
            {
                return null;
            }

            return EditorUtility.InstanceIDToObject(instanceId) as GameObject;
        }

        public static GameObject ResolveOptional(Dictionary<string, object> parameters)
        {
            return ResolveOptional(parameters, "path", "instanceId");
        }

        public static GameObject ResolveOptional(Dictionary<string, object> parameters, string pathKey, string instanceIdKey)
        {
            var instanceId = ParamUtil.Get(parameters, instanceIdKey, 0);
            if (instanceId != 0)
            {
                return FindByInstanceId(instanceId);
            }

            var path = ParamUtil.Get<string>(parameters, pathKey, null);
            return string.IsNullOrEmpty(path) ? null : Find(path);
        }

        public static GameObject ResolveRequired(Dictionary<string, object> parameters)
        {
            return ResolveRequired(parameters, "path", "instanceId");
        }

        public static GameObject ResolveRequired(Dictionary<string, object> parameters, string pathKey, string instanceIdKey)
        {
            var instanceId = ParamUtil.Get(parameters, instanceIdKey, 0);
            var path = ParamUtil.Get<string>(parameters, pathKey, null);
            if (instanceId == 0 && string.IsNullOrEmpty(path))
            {
                throw new ArgumentException("Either " + pathKey + " or " + instanceIdKey + " is required.");
            }

            var go = instanceId != 0 ? FindByInstanceId(instanceId) : Find(path);
            if (go == null)
            {
                throw new McpNotFoundException(
                    "OBJECT_NOT_FOUND",
                    instanceId != 0
                        ? "GameObject not found by " + instanceIdKey + ": " + instanceId
                        : "GameObject not found: " + path,
                    null);
            }

            return go;
        }

        private static GameObject FindInScene(Scene scene, string[] segments)
        {
            if (!scene.IsValid() || !scene.isLoaded)
            {
                return null;
            }

            var roots = scene.GetRootGameObjects();
            if (segments.Length == 1)
            {
                foreach (var root in roots)
                {
                    if (root.name == segments[0])
                    {
                        return root;
                    }
                }

                foreach (var root in roots)
                {
                    var found = FindByName(root, segments[0]);
                    if (found != null)
                    {
                        return found;
                    }
                }

                return null;
            }

            foreach (var root in roots)
            {
                if (root.name != segments[0])
                {
                    continue;
                }

                var current = root;
                for (var i = 1; i < segments.Length; i++)
                {
                    current = FindChild(current, segments[i]);
                    if (current == null)
                    {
                        break;
                    }
                }

                if (current != null)
                {
                    return current;
                }
            }

            return null;
        }

        private static GameObject FindByName(GameObject root, string name)
        {
            if (root == null)
            {
                return null;
            }

            if (root.name == name)
            {
                return root;
            }

            var transform = root.transform;
            for (var i = 0; i < transform.childCount; i++)
            {
                var found = FindByName(transform.GetChild(i).gameObject, name);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        private static GameObject FindChild(GameObject parent, string name)
        {
            var transform = parent.transform;
            for (var i = 0; i < transform.childCount; i++)
            {
                var child = transform.GetChild(i).gameObject;
                if (child.name == name)
                {
                    return child;
                }
            }

            return null;
        }
    }
}
