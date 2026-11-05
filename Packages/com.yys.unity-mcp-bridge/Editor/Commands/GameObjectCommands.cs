using System;
using System.Collections.Generic;
using UnityMcp.Models;
using UnityMcp.Utils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace UnityMcp.Commands
{
    public static class GameObjectCommands
    {
        public static object Create(Dictionary<string, object> parameters)
        {
            var name = ParamUtil.Get<string>(parameters, "name", null);
            var primitiveTypeStr = ParamUtil.Get<string>(parameters, "primitiveType", null);

            GameObject go;
            if (!string.IsNullOrEmpty(primitiveTypeStr))
            {
                PrimitiveType primitiveType;
                if (!Enum.TryParse(primitiveTypeStr, true, out primitiveType) || !Enum.IsDefined(typeof(PrimitiveType), primitiveType))
                {
                    throw new ArgumentException("Invalid primitiveType: " + primitiveTypeStr + ". Expected Cube, Sphere, Capsule, Cylinder, Plane, Quad.");
                }

                go = GameObject.CreatePrimitive(primitiveType);
                if (!string.IsNullOrEmpty(name))
                {
                    go.name = name;
                }
            }
            else
            {
                go = new GameObject(string.IsNullOrEmpty(name) ? "GameObject" : name);
            }

            Undo.RegisterCreatedObjectUndo(go, "MCP Create GameObject");

            var parentPath = ParamUtil.Get<string>(parameters, "parentPath", null);
            var parentInstanceId = ParamUtil.Get(parameters, "parentInstanceId", 0);
            if (!string.IsNullOrEmpty(parentPath) || parentInstanceId != 0)
            {
                var parent = GameObjectPathUtil.ResolveOptional(parameters, "parentPath", "parentInstanceId");
                if (parent == null)
                {
                    UnityEngine.Object.DestroyImmediate(go);
                    throw new McpNotFoundException(
                        "OBJECT_NOT_FOUND",
                        "Parent GameObject not found: " + (string.IsNullOrEmpty(parentPath) ? "instanceId=" + parentInstanceId : parentPath),
                        null);
                }

                go.transform.SetParent(parent.transform);
            }

            EditorSceneManager.MarkSceneDirty(go.scene);
            Selection.activeGameObject = go;
            return DtoUtil.ToGameObjectDto(go);
        }

        public static object Delete(Dictionary<string, object> parameters)
        {
            var go = GameObjectPathUtil.ResolveRequired(parameters);
            var dto = DtoUtil.ToGameObjectDto(go);
            Undo.DestroyObjectImmediate(go);
            return new { deleted = true, gameObject = dto };
        }

        public static object Rename(Dictionary<string, object> parameters)
        {
            var go = GameObjectPathUtil.ResolveRequired(parameters);
            var name = ParamUtil.RequiredString(parameters, "name");

            Undo.RecordObject(go, "MCP Rename GameObject");
            go.name = name;
            EditorUtility.SetDirty(go);
            EditorSceneManager.MarkSceneDirty(go.scene);
            return DtoUtil.ToGameObjectDto(go);
        }

        public static object Find(Dictionary<string, object> parameters)
        {
            return DtoUtil.ToGameObjectDto(GameObjectPathUtil.ResolveRequired(parameters));
        }
    }
}
