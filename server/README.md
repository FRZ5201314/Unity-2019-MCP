# @luoluo123/unity-mcp-server

> Repository README: [English](https://github.com/FRZ5201314/UnityEditorMCP/blob/master/README.md) | [简体中文](https://github.com/FRZ5201314/UnityEditorMCP/blob/master/README.zh-CN.md)

这是 Unity MCP 的 MCP stdio server，负责把 MCP tool 调用转发到 Unity Editor Bridge。

## 使用

MCP 客户端推荐通过 `npx` 启动：

```bash
npx -y @luoluo123/unity-mcp-server@0.8.0
```

默认会自动探测本机 `127.0.0.1:8765-8775` 范围内的 Unity Bridge。

运行 server 前，需要先在目标 Unity 工程中通过 UPM Git 安装并启动 `com.yys.unity-mcp-bridge`。

新版本 Bridge 默认要求认证 token。Server 会从目标工程的
`Library/UnityMcp/bridge.token` 自动读取 token，并在 `/command` 请求中携带
`X-Unity-Mcp-Token`，无需额外配置。如果只更新了 Server 而 Bridge 还是旧版，仍然兼容；
如果只更新了 Bridge 而 Server 是旧版，请在 Unity 的 `Tools > Unity MCP` 中关闭
`Require Auth Token`，或同时升级 Server。

## MCP 配置示例

```json
{
  "type": "stdio",
  "command": "npx",
  "args": [
    "-y",
    "@luoluo123/unity-mcp-server@0.8.0"
  ],
  "env": {
    "UNITY_MCP_AUTO_DETECT": "true",
    "UNITY_MCP_DETECT_HOST": "127.0.0.1",
    "UNITY_MCP_DETECT_PORT_START": "8765",
    "UNITY_MCP_DETECT_PORT_END": "8775",
    "UNITY_MCP_TIMEOUT_MS": "60000"
  },
  "enabled": true
}
```

## 本地开发

```bash
npm install
npm run typecheck
npm run build
npm test
```

本地运行：

```bash
node dist/index.js
```

发布前检查 npm 包内容：

```bash
npm pack --dry-run
```

测试使用 Node 内置 test runner；CI 会在 Node 18/20/22 上运行类型检查和单元测试。

## 环境变量

```text
UNITY_MCP_BRIDGE_URL=http://127.0.0.1:8765
UNITY_MCP_TIMEOUT_MS=60000
UNITY_MCP_AUTO_DETECT=true
UNITY_MCP_DETECT_HOST=127.0.0.1
UNITY_MCP_DETECT_PORT_START=8765
UNITY_MCP_DETECT_PORT_END=8775
UNITY_MCP_PROJECT_PATH=
UNITY_MCP_PROJECT_NAME=
```
