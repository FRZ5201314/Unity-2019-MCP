using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace UnityMcp.Commands
{
    public static class ProjectCommands
    {
        public static object GetInfo(Dictionary<string, object> parameters)
        {
            var dataPath = Application.dataPath;
            var parent = Directory.GetParent(dataPath);
            var projectPath = parent != null ? parent.FullName : dataPath;
            return new
            {
                unityVersion = Application.unityVersion,
                projectPath = projectPath.Replace('\\', '/'),
                productName = Application.productName,
                isCompiling = EditorApplication.isCompiling,
                isPlaying = EditorApplication.isPlaying
            };
        }
    }
}
