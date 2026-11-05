# 🎮 Unity Editor MCP

[English](README.md) | **简体中文**

让支持 MCP 的 AI 客户端稳定操作 Unity Editor。

最低兼容 Unity `2019.4 LTS`，支持更高版本。

## ✨ 亮点

- 🔐 默认要求本地认证 token，仅接受 loopback 请求和 `application/json`，拒绝浏览器跨域调用
- 🚀 Unity Bridge 自动随 Editor 启动，默认监听 `127.0.0.1:8765`；AssetImportWorker 进程不会重复启动 Bridge
- 🔎 MCP Server 自动探测 `8765-8775` 端口范围内的 Unity 工程
- 🧭 支持多 Unity 工程路由，可自动按工程路径、工程名或运行时选择目标
- 🧊 基础几何体秒级原生创建：`unity_gameobject_create` 支持 `primitiveType`（Cube、Sphere、Capsule、Cylinder、Plane、Quad），无需编译脚本
- 📋 控制台实时自检诊断：`unity_console_get_logs` / `unity_console_clear` 读取 Console 日志与异常堆栈
- 📸 视口画面捕获：`unity_viewport_screenshot` 捕获 SceneView / GameView / MainCamera 图像，打通多模态视觉闭环
- 🎮 运行态控制：`unity_editor_play_mode` 切换 Play / Stop / Pause / Step
- 🎨 UI 原型极速构建：`unity_ui_create` 生成 Canvas、Button、Text、Image、Panel，自动适配 TextMeshPro 与 EventSystem
- 📐 空间感知与物理射线：`unity_bounds_get` 计算复合包围盒，`unity_raycast` 发射物理射线
- 🖌️ 材质属性快速配置：`unity_material_set_property` 修改材质颜色、贴图与 Shader 参数
- 🧱 覆盖场景、Hierarchy、GameObject、Transform、Component、Asset、Prefab、脚本等常用编辑器操作
- 🛠️ 内置 `Tools > Unity MCP` 窗口，可查看状态、日志、截图和权限开关

## 📦 版本

| 模块 | 包名 / 版本 |
| --- | --- |
| Unity Bridge | `com.yys.unity-mcp-bridge@0.8.0` |
| MCP Server | `@luoluo123/unity-mcp-server@0.8.0` |
| Unity | `2019.4 LTS+` |
| Node.js | `18+` |

## ⚡ 快速开始

### 1. 安装 Unity Bridge

在 Unity 中打开：

```text
Window > Package Manager > + > Add package from git URL...
```

复制以下任一 Git 地址。**不需要带 tag**，安装的是仓库默认分支的最新代码：

```text
https://github.com/FRZ5201314/UnityEditorMCP.git?path=/Packages/com.yys.unity-mcp-bridge
```

```text
https://gitee.com/furanzhang/unity-editor-mcp.git?path=/Packages/com.yys.unity-mcp-bridge
```

> Unity Package Manager 需要本机安装 Git 并加入 `PATH`。
>
> 如需固定版本，可在地址末尾追加 tag，例如 `#v0.8.0`。不追加 tag 时，Unity Package Manager 跟随仓库默认分支；后续有新提交时，可通过 Package Manager 的更新操作或移除后重新添加来刷新缓存。

导入后可在 Unity 菜单打开：

```text
Tools > Unity MCP
```

### 2. 配置 MCP Server

MCP Server 已发布为 npm 包，推荐用 `npx` 启动：

```json
{
  "type": "stdio",
  "command": "npx",
  "args": ["-y", "@luoluo123/unity-mcp-server@0.8.0"],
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

> 新版本 Bridge 默认要求认证 token。MCP Server 会自动读取目标工程的
> `Library/UnityMcp/bridge.token`，无需手动配置。如果暂时只能使用旧版 MCP Server，
> 可以在 `Tools > Unity MCP` 中关闭 `Require Auth Token`。

### 3. 验证连接

启动 Unity Editor 和 MCP 客户端后调用：

```text
unity_health
```

返回 Bridge 状态信息即连接成功。Bridge 日志位于 `Library/UnityMcp/bridge.log`，日志行包含 PID，便于多进程排查。

## 🧩 项目结构

```text
Packages/com.yys.unity-mcp-bridge/   Unity Editor Bridge UPM 包（含 Tests/Editor）
server/                              Node.js MCP stdio server（含 test/ 与 CI）
docs/                                使用说明、测试记录和实现文档
.github/workflows/ci.yml             Node 18/20/22 类型检查与单元测试
```

## 🧭 多工程

同时打开多个 Unity 工程时，每个 Bridge 会自动占用 `8765-8775` 中的可用端口。MCP Server 的选择优先级：

1. `UNITY_MCP_BRIDGE_URL`
2. `UNITY_MCP_PROJECT_PATH`
3. `UNITY_MCP_PROJECT_NAME`
4. 当前工作目录推断
5. 唯一在线 Bridge
6. 多个候选时通过 `unity_bridge_list` / `unity_bridge_select` 手动选择

## 🔐 认证、权限与日志

Bridge 默认只监听 `127.0.0.1`，并生成随机 token：

```text
Library/UnityMcp/bridge.token
```

MCP Server 会自动读取 token 并通过 `X-Unity-Mcp-Token` 请求头携带。Bridge 还会拒绝带 `Origin`
的请求、非 `application/json` 请求和非 loopback `Host`，用于阻止浏览器 CSRF / DNS rebinding；
请求体上限 10 MB，`/command` 限制 200 次/秒。
如果使用旧版 MCP Server，可在 `Tools > Unity MCP` 中关闭 `Require Auth Token` 作为临时兼容方案。

`Tools > Unity MCP` 中可切换：

- `Allow Scene Object Delete`
- `Allow Asset Delete`
- `Allow Asset Write`（prefab.create / prefab.apply / material.setProperty / scene.saveAs / asset.createFolder）
- `Allow Script Write`
- `Require Auth Token`

这些开关只限制 MCP Bridge 暴露的命令入口，不是 Codex、Shell、Unity UI 或文件系统层面的全局安全边界。

Bridge 日志：

```text
Library/UnityMcp/bridge.log
```

日志行包含 PID；`/health` 返回主线程缓存的快照，因此不会被长命令或模态框阻塞。

## 🛠 常用工具

- `unity_health`：连接健康检查
- `unity_bridge_list` / `unity_bridge_select`：多工程 Bridge 发现与切换
- `unity_project_get_info`：获取 Unity 版本与工程信息
- `unity_scene_get_active` / `unity_scene_open` / `unity_scene_save`：场景生命周期管理
- `unity_hierarchy_list` / `unity_gameobject_find`：层级与对象查找；支持未激活对象、`instanceId`、`maxDepth`、`limit`
- `unity_gameobject_create`：创建 GameObject（支持 `primitiveType`: Cube, Sphere, Capsule 等原生基础几何体）
- `unity_transform_set` / `unity_transform_get`：世界/本地坐标变换设置与读取，支持 `instanceId`
- `unity_component_add` / `unity_component_set_property`：组件挂载与属性修改，属性不存在时返回可用路径列表
- `unity_console_get_logs` / `unity_console_clear`：Console 日志与异常堆栈查询及清空
- `unity_viewport_screenshot`：SceneView / GameView / MainCamera 截图；Play Mode 下 GameView 使用 ScreenCapture，`includeBase64=true` 返回 MCP image content
- `unity_editor_play_mode`：Editor 运行模式控制（Play/Stop/Pause/Step/GetState）
- `unity_ui_create`：原生创建常用 UI 原型（Canvas, Button, Text, Image, Panel，优先 TMP，TMP 未就绪时回退 UGUI Text）
- `unity_bounds_get` / `unity_raycast`：计算复合全局包围盒（Renderer + Collider）与物理射线检测
- `unity_material_set_property`：快速配置材质颜色、贴图与 Shader 浮点参数，返回已应用/跳过的属性
- `unity_asset_find` / `unity_asset_refresh`：资产检索（支持 `offset` / `limit`）与刷新
- `unity_prefab_create` / `unity_prefab_instantiate`：预制体制作与实例化，默认不覆盖同名 Prefab
- `unity_script_create` / `unity_script_attach`：MonoBehaviour 脚本创建与挂载，脚本内容一致时支持幂等重试
- 场景安全：`scene.save` 对未保存场景直接报错；`scene.new` / `scene.open` 需要 `discardUnsaved=true` 才能丢弃未保存修改

完整工具和参数见 [完整使用说明](docs/mcp-usage-guide.md)。

## 🧪 开发与测试

MCP Server：

```bash
cd server
npm install
npm run typecheck
npm test
```

Unity EditMode 测试：

```text
Window > General > Test Runner > EditMode > Run All
```

测试程序集需要工程安装 `com.unity.test-framework`。

## 📚 文档

- [完整使用说明](docs/mcp-usage-guide.md)
- [开发进度与本次修复](docs/development-status.md)
- [实现计划](docs/implementation-plan.md)
- [Bridge 变更日志](Packages/com.yys.unity-mcp-bridge/CHANGELOG.md)

## 📄 许可证

MIT，详见 [LICENSE](LICENSE)。
