using System.Collections.Generic;
using UnityMcp.Utils;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UnityMcp.Commands
{
    public static class HierarchyCommands
    {
        public static object List(Dictionary<string, object> parameters)
        {
            var recursive = ParamUtil.Get(parameters, "recursive", true);
            var maxDepth = ParamUtil.Get(parameters, "maxDepth", 0);
            var limit = ParamUtil.Get(parameters, "limit", 0);
            var rootPath = ParamUtil.Get<string>(parameters, "rootPath", null);
            var rootInstanceId = ParamUtil.Get(parameters, "rootInstanceId", 0);
            var results = new List<object>();

            if (!string.IsNullOrEmpty(rootPath) || rootInstanceId != 0)
            {
                var root = GameObjectPathUtil.ResolveRequired(parameters, "rootPath", "rootInstanceId");
                AddObject(results, root, recursive, 0, maxDepth, limit);
                return BuildResult(results, limit);
            }

            var scene = SceneManager.GetActiveScene();
            foreach (var root in scene.GetRootGameObjects())
            {
                if (limit > 0 && results.Count >= limit)
                {
                    break;
                }

                AddObject(results, root, recursive, 0, maxDepth, limit);
            }

            return BuildResult(results, limit);
        }

        private static object BuildResult(List<object> results, int limit)
        {
            return new
            {
                objects = results,
                truncated = limit > 0 && results.Count >= limit
            };
        }

        private static void AddObject(List<object> results, GameObject go, bool recursive, int depth, int maxDepth, int limit)
        {
            if (limit > 0 && results.Count >= limit)
            {
                return;
            }

            results.Add(DtoUtil.ToGameObjectDto(go));
            if (!recursive || (maxDepth > 0 && depth >= maxDepth))
            {
                return;
            }

            for (var i = 0; i < go.transform.childCount; i++)
            {
                if (limit > 0 && results.Count >= limit)
                {
                    return;
                }

                AddObject(results, go.transform.GetChild(i).gameObject, true, depth + 1, maxDepth, limit);
            }
        }
    }
}
