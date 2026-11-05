using System.Collections.Generic;
using System;

namespace UnityMcp.Models
{
    public class McpCommandException : Exception
    {
        public string code;
        public object details;

        public McpCommandException(string code, string message, object details) : base(message)
        {
            this.code = code;
            this.details = details;
        }
    }

    /// <summary>
    /// 明确的“对象/组件/资源不存在”异常，避免 Dispatcher 依赖异常消息猜测错误码。
    /// </summary>
    public class McpNotFoundException : Exception
    {
        public string code;
        public object details;

        public McpNotFoundException(string code, string message, object details) : base(message)
        {
            this.code = code;
            this.details = details;
        }
    }

    public class McpCommandRequest
    {
        public string id;
        public string command;
        public Dictionary<string, object> @params;
    }

    public class McpCommandResponse
    {
        public bool ok;
        public string id;
        public object result;
        public McpError error;

        public static McpCommandResponse Success(string id, object result)
        {
            return new McpCommandResponse { ok = true, id = id, result = result, error = null };
        }

        public static McpCommandResponse Fail(string id, string code, string message, object details)
        {
            return new McpCommandResponse
            {
                ok = false,
                id = id,
                result = null,
                error = new McpError { code = code, message = message, details = details }
            };
        }
    }

    public class McpError
    {
        public string code;
        public string message;
        public object details;
    }

    public class GameObjectDto
    {
        public int instanceId;
        public string name;
        public string path;
        public bool activeSelf;
        public bool activeInHierarchy;
        public string tag;
        public string layerName;
        public int childCount;
    }

    public class ComponentDto
    {
        public int instanceId;
        public string typeName;
        public string fullTypeName;
        public string assemblyName;
    }

    public class TransformDto
    {
        public Vector3Dto position;
        public Vector3Dto localPosition;
        public Vector3Dto rotation;
        public Vector3Dto localRotation;
        public Vector3Dto scale;
    }

    public class Vector3Dto
    {
        public float x;
        public float y;
        public float z;
    }
}
