using System;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityMcp.Models;
using UnityMcp.Utils;

namespace UnityMcp.Commands
{
    public static class MaterialCommands
    {
        public static object SetProperty(Dictionary<string, object> parameters)
        {
            BridgeSettings.EnsureAssetWriteAllowed();

            Material material = null;
            var assetPath = ParamUtil.Get<string>(parameters, "assetPath", null);
            var path = ParamUtil.Get<string>(parameters, "path", null);
            var instanceId = ParamUtil.Get(parameters, "instanceId", 0);
            var materialIndex = ParamUtil.Get(parameters, "materialIndex", 0);
            var fromGameObject = false;

            if (!string.IsNullOrEmpty(assetPath))
            {
                assetPath = AssetPathUtil.RequireAssetPath(assetPath);
                material = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
                if (material == null)
                {
                    throw new McpCommandException("ASSET_NOT_FOUND", "Material asset not found: " + assetPath, null);
                }
            }
            else if (!string.IsNullOrEmpty(path) || instanceId != 0)
            {
                var go = GameObjectPathUtil.ResolveRequired(parameters);
                var renderer = go.GetComponent<Renderer>();
                if (renderer == null)
                {
                    throw new McpCommandException("COMPONENT_NOT_FOUND", "No Renderer component found on: " + go.name, null);
                }

                var sharedMaterials = renderer.sharedMaterials;
                if (materialIndex < 0 || materialIndex >= sharedMaterials.Length || sharedMaterials[materialIndex] == null)
                {
                    throw new McpCommandException(
                        "INVALID_PARAMS",
                        "Material index out of range or null: " + materialIndex,
                        new { materialCount = sharedMaterials.Length });
                }

                material = sharedMaterials[materialIndex];
                fromGameObject = true;
            }
            else
            {
                throw new ArgumentException("Either assetPath or path/instanceId must be provided.");
            }

            Undo.RecordObject(material, "MCP Set Material Property");

            var applied = new List<string>();
            var skipped = new List<string>();

            if (parameters.ContainsKey("color"))
            {
                var color = ReadColor(parameters["color"]);
                var colorProperty = ParamUtil.Get<string>(parameters, "colorProperty", null);
                if (!string.IsNullOrEmpty(colorProperty))
                {
                    ApplyColor(material, colorProperty, color, applied, skipped);
                }
                else if (material.HasProperty("_BaseColor"))
                {
                    ApplyColor(material, "_BaseColor", color, applied, skipped);
                }
                else if (material.HasProperty("_Color"))
                {
                    ApplyColor(material, "_Color", color, applied, skipped);
                }
                else
                {
                    skipped.Add("color");
                }
            }

            if (parameters.ContainsKey("floatProperties") && parameters["floatProperties"] is IDictionary floatProperties)
            {
                foreach (DictionaryEntry entry in floatProperties)
                {
                    var propertyName = Convert.ToString(entry.Key);
                    if (material.HasProperty(propertyName))
                    {
                        material.SetFloat(propertyName, Convert.ToSingle(entry.Value));
                        applied.Add(propertyName);
                    }
                    else
                    {
                        skipped.Add(propertyName);
                    }
                }
            }

            var textureAssetPath = ParamUtil.Get<string>(parameters, "textureAssetPath", null);
            if (!string.IsNullOrEmpty(textureAssetPath))
            {
                textureAssetPath = AssetPathUtil.RequireAssetPath(textureAssetPath);
                var texture = AssetDatabase.LoadAssetAtPath<Texture>(textureAssetPath);
                if (texture == null)
                {
                    throw new McpCommandException("ASSET_NOT_FOUND", "Texture asset not found: " + textureAssetPath, null);
                }

                var textureProperty = ParamUtil.Get<string>(parameters, "textureProperty", null);
                if (!string.IsNullOrEmpty(textureProperty))
                {
                    ApplyTexture(material, textureProperty, texture, applied, skipped);
                }
                else if (material.HasProperty("_BaseMap"))
                {
                    ApplyTexture(material, "_BaseMap", texture, applied, skipped);
                }
                else if (material.HasProperty("_MainTex"))
                {
                    ApplyTexture(material, "_MainTex", texture, applied, skipped);
                }
                else
                {
                    skipped.Add("texture");
                }
            }

            EditorUtility.SetDirty(material);
            if (!string.IsNullOrEmpty(assetPath))
            {
                AssetDatabase.SaveAssets();
            }

            return new
            {
                materialName = material.name,
                shaderName = material.shader != null ? material.shader.name : null,
                assetPath = string.IsNullOrEmpty(assetPath) ? AssetDatabase.GetAssetPath(material) : assetPath,
                applied = applied.Count > 0,
                sharedMaterial = fromGameObject,
                appliedProperties = applied.ToArray(),
                skippedProperties = skipped.ToArray(),
                warning = fromGameObject ? "Renderer materials are edited through sharedMaterials; other renderers using the same material are affected." : null
            };
        }

        private static void ApplyColor(Material material, string propertyName, Color color, List<string> applied, List<string> skipped)
        {
            if (material.HasProperty(propertyName))
            {
                material.SetColor(propertyName, color);
                applied.Add(propertyName);
            }
            else
            {
                skipped.Add(propertyName);
            }
        }

        private static void ApplyTexture(Material material, string propertyName, Texture texture, List<string> applied, List<string> skipped)
        {
            if (material.HasProperty(propertyName))
            {
                material.SetTexture(propertyName, texture);
                applied.Add(propertyName);
            }
            else
            {
                skipped.Add(propertyName);
            }
        }

        private static Color ReadColor(object value)
        {
            var dictionary = value as IDictionary;
            if (dictionary == null)
            {
                return Color.white;
            }

            var r = dictionary.Contains("r") ? Convert.ToSingle(dictionary["r"]) : 1f;
            var g = dictionary.Contains("g") ? Convert.ToSingle(dictionary["g"]) : 1f;
            var b = dictionary.Contains("b") ? Convert.ToSingle(dictionary["b"]) : 1f;
            var a = dictionary.Contains("a") ? Convert.ToSingle(dictionary["a"]) : 1f;
            return new Color(r, g, b, a);
        }
    }
}
