using System;
using System.Collections.Generic;
using UnityEditor;
using UnityMcp.Utils;

namespace UnityMcp.Commands
{
    public static class EditorModeCommands
    {
        public static object PlayMode(Dictionary<string, object> parameters)
        {
            var action = ParamUtil.Get(parameters, "action", "getState");
            switch (action.ToLowerInvariant())
            {
                case "play":
                    EditorApplication.isPlaying = true;
                    break;
                case "stop":
                    EditorApplication.isPlaying = false;
                    break;
                case "pause":
                    EditorApplication.isPaused = true;
                    break;
                case "unpause":
                    EditorApplication.isPaused = false;
                    break;
                case "step":
                    EditorApplication.Step();
                    break;
                case "getstate":
                    break;
                default:
                    throw new ArgumentException("Unknown action: " + action + ". Expected play, stop, pause, unpause, step, getState.");
            }

            return new
            {
                isPlaying = EditorApplication.isPlaying,
                isPaused = EditorApplication.isPaused,
                isCompiling = EditorApplication.isCompiling,
                isUpdating = EditorApplication.isUpdating
            };
        }
    }
}