using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityMcp.Utils;

namespace UnityMcp.Commands
{
    [InitializeOnLoad]
    public static class ConsoleCommands
    {
        private class LogEntry
        {
            public string type;
            public string message;
            public string stackTrace;
            public string timestamp;
        }

        private static readonly List<LogEntry> Buffer = new List<LogEntry>();
        private static readonly object LockObj = new object();
        private const int MaxBufferSize = 200;

        static ConsoleCommands()
        {
            Application.logMessageReceivedThreaded -= OnLogReceived;
            Application.logMessageReceivedThreaded += OnLogReceived;
        }

        private static void OnLogReceived(string condition, string stackTrace, LogType type)
        {
            lock (LockObj)
            {
                if (Buffer.Count >= MaxBufferSize)
                {
                    Buffer.RemoveAt(0);
                }

                Buffer.Add(new LogEntry
                {
                    type = type.ToString(),
                    message = condition,
                    stackTrace = stackTrace,
                    timestamp = DateTime.UtcNow.ToString("o")
                });
            }
        }

        public static object GetLogs(Dictionary<string, object> parameters)
        {
            var count = ParamUtil.Get(parameters, "count", 50);
            var clearAfterRead = ParamUtil.Get(parameters, "clearAfterRead", false);
            var types = ParamUtil.Get<string[]>(parameters, "types", null);

            var result = new List<LogEntry>();
            lock (LockObj)
            {
                var hashTypes = types != null && types.Length > 0
                    ? new HashSet<string>(types, StringComparer.OrdinalIgnoreCase)
                    : null;

                for (var i = Buffer.Count - 1; i >= 0 && result.Count < count; i--)
                {
                    var item = Buffer[i];
                    if (hashTypes == null || hashTypes.Contains(item.type))
                    {
                        result.Add(item);
                    }
                }

                if (clearAfterRead)
                {
                    Buffer.Clear();
                }
            }

            result.Reverse();
            return new { logs = result, totalCount = result.Count };
        }

        public static object Clear(Dictionary<string, object> parameters)
        {
            lock (LockObj)
            {
                Buffer.Clear();
            }

            try
            {
                var logEntries = Type.GetType("UnityEditor.LogEntries, UnityEditor.dll");
                if (logEntries != null)
                {
                    var clearMethod = logEntries.GetMethod("Clear", BindingFlags.Static | BindingFlags.Public);
                    clearMethod?.Invoke(null, null);
                }
            }
            catch
            {
                // Ignored
            }

            return new { cleared = true };
        }
    }
}