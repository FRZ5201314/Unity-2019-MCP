# Unity MCP Bridge 包

[English](README.md) | **简体中文**

这是 Unity MCP 的 Unity Editor Bridge 包，最低兼容 Unity 2019.4 LTS，支持更高版本。

## Git 安装

在 Unity 工程中：

1. 打开 `Window > Package Manager`。
2. 点击左上角 `+`。
3. 选择 `Add package from git URL...`。
4. 粘贴以下任一地址：

```text
https://github.com/FRZ5201314/UnityEditorMCP.git?path=/Packages/com.yys.unity-mcp-bridge
```

```text
https://gitee.com/furanzhang/unity-editor-mcp.git?path=/Packages/com.yys.unity-mcp-bridge
```

**不需要带 tag。** 不追加 tag 时，Unity Package Manager 跟随仓库默认分支；本机需要安装 Git 并加入 `PATH`。如需固定版本，可在末尾追加 `#v0.8.0` 等 tag。后续有新提交或切换分支时，可通过 Package Manager 的更新操作或移除后重新添加来刷新缓存。

导入后，Bridge 会在 Editor 加载时自动启动，默认监听：

```text
http://127.0.0.1:8765
```

打开 `Tools > Unity MCP`，可以查看 Bridge 状态、启停 Bridge、查看日志、管理截图以及切换权限/认证设置。

## 本地开发导入

如果正在开发本仓库，可以改用 `Add package from disk...` 并选择：

```text
<repo-path>\Packages\com.yys.unity-mcp-bridge\package.json
```

## 依赖

本包不声明额外 Unity Package 依赖，也不要求目标工程安装特定 JSON 库。

为了避免和目标工程中已有的 `JsonDotNet`、`Newtonsoft.Json` 或其他 JSON DLL 冲突，Bridge 内部使用包内轻量 JSON 工具处理 MCP 通信数据。

## 注意事项

- 本包仅包含 Unity Editor Bridge，不包含 Node.js MCP Server。MCP Server 位于仓库根目录的 `server/`。
- Unity Editor API 会在 Unity 主线程执行。
- Bridge 默认监听端口被占用时会尝试 `8765-8775`；AssetImportWorker 进程会跳过启动，避免重复占用端口。
- Bridge 日志写入 `Library/UnityMcp/bridge.log`，每行包含 PID。
- Bridge `/health` 会返回 `projectPath`、`productName`、`instanceId`、`protocolVersion`、`bridgeVersion`、`authRequired`，便于多工程路由和兼容性检查。
- Bridge 默认生成并校验 `Library/UnityMcp/bridge.token`，MCP Server 自动读取并携带 `X-Unity-Mcp-Token`。
- Bridge 拒绝带 `Origin` 的请求、非 `application/json` 请求和非 loopback `Host`；请求体上限 10 MB，`/command` 限制 200 次/秒。
- `Tools > Unity MCP` 提供 `Allow Scene Object Delete`、`Allow Asset Delete`、`Allow Asset Write`、`Allow Script Write`、`Require Auth Token` 开关。
- 这些开关只限制 MCP Bridge 命令入口，不是 Codex、Shell、Unity UI 或文件系统层面的全局安全边界。
- `Allow Scene Object Delete` 控制 `gameObject.delete` 和 `component.remove`；`Allow Asset Delete` 控制 `asset.delete`；`Allow Asset Write` 控制 `prefab.create`、`prefab.apply`、`material.setProperty`、`scene.saveAs`、`asset.createFolder`；`Allow Script Write` 控制 `script.create`。
- 脚本编译会触发 Unity 域重载，Bridge 会在重载完成后自动恢复监听。
- 脚本文件只能创建在目标工程的 `Assets/` 下，并且必须以 `.cs` 结尾；路径会做规范化校验，禁止 `..` 和绝对路径。
- `script.create` 会在写入脚本后强制导入资源并请求脚本编译；内容一致时支持幂等重试。
- `script.attach` 会等待目标脚本组件类型可解析后再尝试挂载，`compileTimeoutMs` 默认 20 秒，最大 30 秒。
- Scene 工具支持新建、打开、保存为指定路径和查询 dirty 状态；`scene.save` 对未保存场景直接报错，`scene.new` / `scene.open` 默认拒绝 dirty 场景（除非传 `discardUnsaved=true`）。
- GameObject 工具支持创建空对象及原生 Primitive 几何体（Cube、Sphere、Capsule、Cylinder、Plane、Quad），支持重命名与层级查找；路径查找包含未激活对象，也支持 `instanceId`。
- Console 工具（`console.getLogs`, `console.clear`）自动捕获 Editor 日志并维持环形缓冲区，支持按日志级别过滤。
- Viewport 工具（`viewport.screenshot`）支持 SceneView / GameView / MainCamera 截图；Play Mode 下 GameView 优先使用 ScreenCapture，可包含 Overlay UI；编辑模式下相机渲染不包含 Overlay UI 和 Gizmos。
- EditorMode 工具（`editor.playMode`）支持控制播放、停止、暂停、取消暂停与逐帧单步执行。
- UI 工具（`ui.create`）支持创建 Canvas、Button、Text、Image、Panel，优先适配 TextMeshPro 与新输入系统；TMP 默认字体未导入时回退 UGUI Text。
- Physics 工具支持复合全局包围盒计算（Renderer + Collider，`physics.bounds`）与射线检测（`physics.raycast`）。
- Material 工具（`material.setProperty`）支持直接修改材质颜色、贴图与 Shader 数值，并返回已应用/跳过的属性。
- Prefab 工具支持从场景对象创建 prefab、实例化 prefab、应用 prefab 实例改动；默认不覆盖同名 Prefab。
- Asset 工具支持查找（分页 offset/limit）、加载元数据、创建文件夹和删除 `Assets/` 下资源。
- Inspector 属性工具支持基础 `SerializedProperty` 类型读写；属性不存在时返回可用属性路径列表。
- `Tests/Editor` 包含 EditMode 测试，需要在工程中安装 `com.unity.test-framework` 并通过 Unity Test Runner 运行。
