# 更新日志

## 0.8.0

### 安全

- Bridge 默认要求本地认证 token：启动时生成 `Library/UnityMcp/bridge.token`，MCP Server 自动读取并通过 `X-Unity-Mcp-Token` 请求头携带。
- 认证开关使用主线程缓存快照，避免 HTTP 线程读取 `EditorPrefs` 抛异常。
- `/command` 拒绝带 `Origin` 的跨域请求，只接受 `application/json`，并校验 `Host` 必须是 loopback，防止浏览器 CSRF 和 DNS rebinding。
- 新增 `Allow Asset Write` 权限开关，覆盖 `prefab.create`、`prefab.apply`、`material.setProperty`、`scene.saveAs`、`asset.createFolder`。
- 新增统一的 `AssetPathUtil` 路径校验，拒绝 `..`、绝对路径和越出 `Assets/` 的路径，修复 `script.create` 等命令的路径穿越风险。
- 请求体增加 10 MB 上限，并对 `/command` 增加 200 次/秒的简单限流。
- 对象/组件不存在改为显式 `McpNotFoundException`，返回稳定的 `OBJECT_NOT_FOUND` / `COMPONENT_NOT_FOUND`。

### 稳定性

- AssetImportWorker 进程不再启动 Bridge，避免每个 Unity 工程占用 8765-8775 中的多个端口。
- `/health` 改为主线程缓存快照，健康检查不再与长命令争抢主线程。
- `script.attach` 编译等待默认上限调整为 20 秒，并容忍主线程繁忙时的状态查询超时。
- 写命令超时/连接失败不再自动重试，避免重复执行；只读命令仍保留一次重连重试。
- `script.create` 内容一致时支持幂等重试，避免域重载后误报“脚本已存在”。
- Bridge 日志写入 PID，便于多进程场景排查。
- 修复 `recentErrors` 时区比较错误，以及 JSON 序列化未转义控制字符的问题。
- 修复 Bridge 在关闭阶段将 `ThreadAbortException` 误记为 ERROR 的问题。

### 功能

- 所有基于对象的命令支持 `instanceId` 寻址；路径查找支持未激活对象。
- `hierarchy.list` 支持 `rootInstanceId`、`maxDepth`、`limit`，并返回 `truncated`。
- `asset.find` 支持 `offset`、`limit`，返回 `totalCount` / `truncated`。
- `scene.new` / `scene.open` 增加 `discardUnsaved` 保护；`scene.save` 对未保存场景直接报错，避免弹出保存对话框阻塞主线程。
- `scene.saveAs` / `prefab.create` 增加 `overwrite` 参数，默认不覆盖已有资源。
- `gameObject.create` 对非法 `primitiveType` 返回 `INVALID_PARAMS`，不再静默创建空对象。
- `component.getProperty` 失败时返回可用属性路径列表；枚举读取增加越界保护。
- `ui.create` 仅在 Button 时创建 EventSystem，优先适配新输入系统，并在 TextMeshPro 缺少默认字体时回退到 UGUI Text。
- `material.setProperty` 返回已应用/跳过的属性，并提示共享材质影响范围。
- `physics.bounds` 同时合并 Renderer 与 Collider 包围盒，支持 `includeInactive`。
- `viewport.screenshot` 在 Play Mode 下优先使用 `ScreenCapture` 以包含 Overlay UI，并返回 `captureMode` / `includesOverlayUI`；`includeBase64=true` 时 MCP Server 返回 image content。
- `/health` 增加 `protocolVersion`、`bridgeVersion`、`authRequired`、`pid` 字段，MCP Server 会拒绝协议版本过新的 Bridge。

### 工程

- MCP Server 版本号改为从 `package.json` 读取。
- 修复 Node.js 18 下全局 `crypto` 不可用的问题，改用 `node:crypto`。
- 新增 Node 单元测试（`npm test`）和 GitHub Actions CI（Node 18/20/22）。
- 新增 Unity EditMode 测试（`Tests/Editor`），覆盖路径校验和未激活对象查找。

### 升级注意

- 新 Bridge 默认要求 token，请同时更新 MCP Server；如果暂时只能使用旧版 Server，可在 `Tools > Unity MCP` 中关闭 `Require Auth Token`。
- `scene.new` / `scene.open` 遇到 dirty 场景时会拒绝执行，请先保存或显式传入 `discardUnsaved: true`。
- `scene.saveAs` / `prefab.create` 默认不覆盖已有资源，需要时传入 `overwrite: true`。

## 0.7.1

- 视口截图自动轮换与空间清理：在 `Tools > Unity MCP` 窗口中新增“截图管理 (Screenshot Settings)”配置面板。
- 支持自定义最大截图保留数量（默认 20 张，设置为 0 表示不限制），超过限制时自动按生成时间删除旧截图。
- 新增“打开截图目录”和“清空截图”快捷操作按钮。

## 0.7.0

- 新增控制台日志获取与清理 (`console.getLogs`, `console.clear`)。
- 新增视口多目标截图 (`viewport.screenshot`)。
- 新增编辑器运行态控制 (`editor.playMode`)。
- 新增 UGUI / TextMeshPro 原型一键创建 (`ui.create`)。
- 新增空间复合包围盒获取与物理射线检测 (`physics.bounds`, `physics.raycast`)。
- 新增材质属性直接修改 (`material.setProperty`)。
- `gameObject.create` 原生支持基础几何体类型创建（`primitiveType`）。

## 0.6.2

- MCP Server npm 包改为 `@luoluo123/unity-mcp-server`，匹配当前 npm 发布账号。
- 文档中的 UPM Git 安装版本更新为 `v0.6.2`。

## 0.6.1

- Unity Bridge 推荐通过 UPM Git URL 安装，包路径为 `Packages/com.yys.unity-mcp-bridge`。
- MCP Server 独立为 npm 包，客户端可通过 `npx` 启动。
- 新增 Unity 编辑器窗口 `Tools > Unity MCP`：集中展示 Bridge 监听地址、运行状态、Unity 版本、工程名称与路径，支持启停 Bridge、复制地址、切换 Bridge Permissions 开关。
- 窗口内嵌 Bridge 日志面板，按消息内容自动换行、动态计算行高，支持按 INFO/WARN/ERROR 过滤、关键字过滤、自动滚动、清空缓冲与打开日志文件。
- 移除 `Tools > Unity MCP` 下原有的 `Start Bridge`、`Stop Bridge` 和 `Bridge Permissions` 子菜单项，相关操作改为在编辑器窗口中完成。
- `BridgeLogger` 增加线程安全的环形内存缓冲区（500 条）和单调序列号，便于窗口轮询新增日志。

## 0.6.0

- Bridge `/health` 增加 `projectPath`、`productName`、`instanceId` 字段，用于多工程场景下识别 Bridge 所属工程。
- 配合新版 MCP Server 的多工程路由能力：同时打开多个 Unity 工程时，Server 可按工程路径或工程名定位到正确 Bridge。

## 0.5.2

- 将 Unity 菜单 `Safety` 改名为 `Bridge Permissions`，明确这些开关只限制 MCP Bridge 命令入口。
- 更新 `OPERATION_BLOCKED` 文案和文档，避免将 Bridge 命令权限误解为 Codex、Shell、Unity UI 或文件系统层面的全局安全边界。

## 0.5.1

- 将场景对象删除安全开关菜单改名为 `Allow Scene Object Delete`，避免与资源删除开关混淆。
- 在 `asset.delete` 命令内部增加 `allowAssetDelete` 二次拦截，确保资源删除安全开关生效。

## 0.5.0

- 新增第五阶段稳定性能力：Bridge 文件日志、启动端口回退和 MCP Server 本地端口自动探测。
- 新增安全开关：可通过 Unity 菜单关闭删除、脚本写入和资源删除操作，关闭后返回 `OPERATION_BLOCKED`。
- 新增只读工具：`bridge.getConfig`、`bridge.getLogPath`。

## 0.4.0

- 新增第四阶段 Asset 工具：`asset.find`、`asset.load`、`asset.createFolder`、`asset.delete`。
- 新增 Inspector 属性工具：`component.getProperty`、`component.setProperty`，支持基础 `SerializedProperty` 类型读写和资源引用赋值。

## 0.3.0

- 新增第三阶段 Scene 工具：`scene.new`、`scene.open`、`scene.saveAs`、`scene.getDirty`。
- 新增第三阶段 Prefab 工具：`prefab.create`、`prefab.instantiate`、`prefab.apply`。

## 0.2.3

- 增强 `script.attach` 失败诊断，`SCRIPT_COMPILE_FAILED`、`UNITY_COMPILING` 和脚本类型歧义会返回结构化 details。
- `script.attach` 等待期间会记录近期 Unity Console 错误，便于定位脚本编译失败原因。

## 0.2.2

- Bridge 初始化时立即启动监听，并在脚本域重载完成后通过 `DidReloadScripts` 主动恢复监听。
- 调整 `script.attach` 等待逻辑，不再循环强制刷新 AssetDatabase，改为等待导入、编译和目标类型加载状态稳定。

## 0.2.1

- 创建脚本后强制导入脚本资源并请求脚本编译，降低 Unity Editor 未聚焦时编译不推进的概率。
- `script.attach` 等待目标脚本组件类型实际可解析后再尝试挂载，避免编译尚未启动或类型尚未加载时过早失败。

## 0.2.0

- 完善第二阶段脚本挂载流程。
- `script.attach` 支持等待 Unity 编译完成后再挂载脚本组件。
- `script.attach` 支持通过 `compileTimeoutMs` 设置编译等待超时。
- 脚本类型不可用时返回 `SCRIPT_COMPILE_FAILED` 结构化错误。

## 0.1.0

- 初始本地 UPM 包版本。
- 支持 Unity Editor Bridge 自动启动与手动启停。
- 支持第一阶段 MCP 命令：项目信息、场景、Hierarchy、GameObject、Transform、Component、脚本与 AssetDatabase 刷新。
