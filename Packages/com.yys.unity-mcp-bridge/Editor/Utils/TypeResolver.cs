using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace UnityMcp.Utils
{
    public static class TypeResolver
    {
        private static readonly object LockObject = new object();
        private static List<Type> _componentTypes;

        public static Type ResolveComponentType(string typeName, out List<string> candidates)
        {
            candidates = new List<string>();
            if (string.IsNullOrEmpty(typeName))
            {
                return null;
            }

            var direct = Type.GetType(typeName);
            if (IsComponentType(direct))
            {
                return direct;
            }

            var unityEngine = typeof(Component).Assembly.GetType("UnityEngine." + typeName);
            if (IsComponentType(unityEngine))
            {
                return unityEngine;
            }

            var matches = new List<Type>();
            foreach (var type in GetComponentTypes())
            {
                if (type.FullName == typeName || type.Name == typeName)
                {
                    matches.Add(type);
                }
            }

            candidates = matches.Select(t => t.FullName + ", " + t.Assembly.GetName().Name).ToList();
            return matches.Count == 1 ? matches[0] : null;
        }

        private static List<Type> GetComponentTypes()
        {
            if (_componentTypes != null)
            {
                return _componentTypes;
            }

            lock (LockObject)
            {
                if (_componentTypes != null)
                {
                    return _componentTypes;
                }

                var types = new List<Type>();
                try
                {
                    // TypeCache 由 Unity 维护，比每次遍历全部程序集快得多。
                    foreach (var type in TypeCache.GetTypesDerivedFrom<Component>())
                    {
                        if (IsComponentType(type))
                        {
                            types.Add(type);
                        }
                    }
                }
                catch
                {
                    // 极老版本或异常状态下回退到程序集扫描。
                }

                if (types.Count == 0)
                {
                    foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
                    {
                        Type[] assemblyTypes;
                        try
                        {
                            assemblyTypes = assembly.GetTypes();
                        }
                        catch
                        {
                            continue;
                        }

                        foreach (var type in assemblyTypes)
                        {
                            if (IsComponentType(type))
                            {
                                types.Add(type);
                            }
                        }
                    }
                }

                _componentTypes = types;
                return _componentTypes;
            }
        }

        private static bool IsComponentType(Type type)
        {
            return type != null && typeof(Component).IsAssignableFrom(type) && !type.IsAbstract;
        }
    }
}
