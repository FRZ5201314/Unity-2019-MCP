using System;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityMcp.Utils;

namespace UnityMcp.Commands
{
    public static class MaterialCommands
    {
        public static object SetProperty(Dictionary<string, object> parameters)
        {
            Material mat = null;
            var assetPath = ParamUtil.Get<string>(parameters, "assetPath", null);
            var path = ParamUtil.Get<string>(parameters, "path", null);
            var materialIndex = ParamUtil.Get(parameters, "materialIndex", 0);

            if (!string.IsNullOrEmpty(assetPath))
            {
                mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
                if (mat == null)
                {
                    throw new KeyNotFoundException("Material asset not found: " + assetPath);
                }
            }
            else if (!string.IsNullOrEmpty(path))
            {
                var go = GameObjectPathUtil.Find(path);
                if (go == null)
                {
                    throw new KeyNotFoundException("GameObject not found: " + path);
                }

                var renderer = go.GetComponent<Renderer>();
                if (renderer == null)
                {
                    throw new KeyNotFoundException("No Renderer component found on: " + path);
                }

                var sharedMats = renderer.sharedMaterials;
                if (materialIndex < 0 || materialIndex >= sharedMats.Length || sharedMats[materialIndex] == null)
                {
                    throw new IndexOutOfRangeException("Material index out of range or null: " + materialIndex);
                }

                mat = sharedMats[materialIndex];
            }
            else
            {
                throw new ArgumentException("Either assetPath or path (GameObject path) must be provided.");
            }

            Undo.RecordObject(mat, "MCP Set Material Property");

            if (parameters.ContainsKey("color"))
            {
                var color = ReadColor(parameters["color"]);
                var colorProp = ParamUtil.Get<string>(parameters, "colorProperty", null);
                if (!string.IsNullOrEmpty(colorProp) && mat.HasProperty(colorProp))
                {
                    mat.SetColor(colorProp, color);
                }
                else if (mat.HasProperty("_BaseColor"))
                {
                    mat.SetColor("_BaseColor", color);
                }
                else if (mat.HasProperty("_Color"))
                {
                    mat.SetColor("_Color", color);
                }
            }

            if (parameters.ContainsKey("floatProperties") && parameters["floatProperties"] is IDictionary floatDict)
            {
                foreach (DictionaryEntry entry in floatDict)
                {
                    var propName = Convert.ToString(entry.Key);
                    var val = Convert.ToSingle(entry.Value);
                    if (mat.HasProperty(propName))
                    {
                        mat.SetFloat(propName, val);
                    }
                }
            }

            var textureAssetPath = ParamUtil.Get<string>(parameters, "textureAssetPath", null);
            if (!string.IsNullOrEmpty(textureAssetPath))
            {
                var tex = AssetDatabase.LoadAssetAtPath<Texture>(textureAssetPath);
                if (tex == null)
                {
                    throw new KeyNotFoundException("Texture asset not found: " + textureAssetPath);
                }

                var texProp = ParamUtil.Get<string>(parameters, "textureProperty", null);
                if (!string.IsNullOrEmpty(texProp) && mat.HasProperty(texProp))
                {
                    mat.SetTexture(texProp, tex);
                }
                else if (mat.HasProperty("_BaseMap"))
                {
                    mat.SetTexture("_BaseMap", tex);
                }
                else if (mat.HasProperty("_MainTex"))
                {
                    mat.SetTexture("_MainTex", tex);
                }
            }

            EditorUtility.SetDirty(mat);

            return new
            {
                materialName = mat.name,
                shaderName = mat.shader != null ? mat.shader.name : null,
                applied = true
            };
        }

        private static Color ReadColor(object value)
        {
            var dict = value as IDictionary;
            if (dict == null) return Color.white;

            float r = dict.Contains("r") ? Convert.ToSingle(dict["r"]) : 1f;
            float g = dict.Contains("g") ? Convert.ToSingle(dict["g"]) : 1f;
            float b = dict.Contains("b") ? Convert.ToSingle(dict["b"]) : 1f;
            float a = dict.Contains("a") ? Convert.ToSingle(dict["a"]) : 1f;
            return new Color(r, g, b, a);
        }
    }
}