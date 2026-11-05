using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityMcp.Models;
using UnityMcp.Utils;
using UnityEditor;
using UnityEditor.Compilation;

namespace UnityMcp.Commands
{
    public static class ScriptCommands
    {
        public static object Create(Dictionary<string, object> parameters)
        {
            var assetPath = ParamUtil.RequiredString(parameters, "assetPath");
            assetPath = AssetPathUtil.RequireAssetFile(assetPath, ".cs");

            var overwrite = ParamUtil.Get(parameters, "overwrite", false);
            var className = ParamUtil.Get<string>(parameters, "className", null);
            var fileName = Path.GetFileNameWithoutExtension(assetPath);
            var content = ParamUtil.Get<string>(parameters, "content", null);
            var generatedContent = string.IsNullOrEmpty(content);

            if (string.IsNullOrEmpty(className))
            {
                className = fileName;
            }

            if (!Regex.IsMatch(className, "^[A-Za-z_][A-Za-z0-9_]*$"))
            {
                throw new ArgumentException("Invalid C# class name: " + className);
            }

            if (generatedContent)
            {
                // Unity 要求 MonoBehaviour 类名与文件名一致；自动生成的脚本强制校验。
                if (!string.Equals(className, fileName, StringComparison.Ordinal))
                {
                    throw new ArgumentException("className must match the script file name when content is generated: " + fileName);
                }

                content = "using UnityEngine;\n\npublic class " + className + " : MonoBehaviour\n{\n}\n";
            }

            var fullPath = AssetPathUtil.GetFullPath(assetPath);
            var existedBefore = File.Exists(fullPath);
            if (existedBefore && !overwrite)
            {
                var existing = File.ReadAllText(fullPath);
                if (string.Equals(NormalizeNewlines(existing), NormalizeNewlines(content), StringComparison.Ordinal))
                {
                    // 域重载后客户端重试时，内容一致直接视为成功，避免误报“脚本已存在”。
                    return new
                    {
                        assetPath = assetPath,
                        className = className,
                        created = false,
                        overwritten = false,
                        alreadyExists = true,
                        requestedCompilation = false
                    };
                }

                throw new IOException("Script already exists with different content: " + assetPath);
            }

            AssetPathUtil.EnsureAssetDirectory(assetPath);
            File.WriteAllText(fullPath, content, new UTF8Encoding(false));
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            CompilationPipeline.RequestScriptCompilation();
            EditorApplication.QueuePlayerLoopUpdate();
            return new
            {
                assetPath = assetPath,
                className = className,
                created = !existedBefore,
                overwritten = existedBefore,
                alreadyExists = false,
                requestedCompilation = true
            };
        }

        public static object Attach(Dictionary<string, object> parameters)
        {
            if (EditorApplication.isCompiling)
            {
                throw new McpCommandException(
                    "UNITY_COMPILING",
                    "Unity is compiling. Retry after compilation finishes.",
                    BuildAttachFailureDetails(parameters, "unity_compiling"));
            }

            try
            {
                return ComponentCommands.Add(parameters);
            }
            catch (TypeLoadException ex)
            {
                throw new McpCommandException("SCRIPT_COMPILE_FAILED", ex.Message, BuildAttachFailureDetails(parameters, "type_not_found"));
            }
        }

        private static object BuildAttachFailureDetails(Dictionary<string, object> parameters, string reason)
        {
            return new
            {
                reason = reason,
                path = ParamUtil.Get<string>(parameters, "path", null),
                instanceId = ParamUtil.Get(parameters, "instanceId", 0),
                typeName = ParamUtil.Get<string>(parameters, "typeName", null),
                isUpdating = EditorApplication.isUpdating,
                isCompiling = EditorApplication.isCompiling,
                hint = "Check Unity Console compile errors and ensure the requested typeName is a non-abstract MonoBehaviour or Component type."
            };
        }

        private static string NormalizeNewlines(string value)
        {
            if (value == null)
            {
                return null;
            }

            return value.Replace("\r\n", "\n").Replace('\r', '\n');
        }
    }
}
