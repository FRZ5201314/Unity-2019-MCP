# 当前开发进度

本文档记录项目当前状态、已验证能力、已解决问题和后续开发入口。后续继续开发时，优先阅读本文档，再阅读 `docs/phase2-manual-test.md` 和包内 `CHANGELOG.md`。

## 项目约定

- 默认 README 使用英文（`README.md`），中文版本为 `README.zh-CN.md`。
- 其他 Markdown 文档统一使用中文。
- Git 提交描述统一使用中文。
- Unity 包内 `.meta` 文件必须纳入版本库。
- UPM 安装说明默认使用不带 tag 的 Git URL（跟随默认分支）；需要固定版本时再追加 `#tag`。
- Shell 命令必须通过 `rtk` 执行。

## 当前版本

- Unity 本地 UPM 包：`com.yys.unity-mcp-bridge@0.8.0`
- MCP Server：`@luoluo123/unity-mcp-server@0.8.0`
- Unity 最低兼容版本：Unity 2019.4 LTS
- Bridge 默认地址：`http://127.0.0.1:8765`

## 0.8.0 安全与稳定性修复（本次）

在 0.7.1 基础上完成了以下修复，Bridge 协议版本为 `1`：

### 安全

- 默认要求 `Library/UnityMcp/bridge.token`，MCP Server 自动读取并携带 `X-Unity-Mcp-Token`。
- `/command` 拒绝 `Origin` 跨域请求、非 `application/json` 请求和非 loopback `Host`。
- 新增 `Allow Asset Write` 权限开关。
- 新增 `AssetPathUtil`，统一阻止 `..`、绝对路径和越出 `Assets/` 的路径，修复 `script.create` 路径穿越。
- 请求体限制 10 MB，并对 `/command` 增加 200 次/秒的简单限流。

### 稳定性

- AssetImportWorker 进程不再启动 Bridge，避免每个工程占用多个端口。
- `/health` 使用主线程缓存快照，不再与长命令争抢主线程。
- 写命令超时/连接失败不再自动重试；只读命令保留一次重连重试。
- `script.create` 内容一致时支持幂等重试；`script.attach` 默认编译等待上限 20 秒。
- Bridge 日志包含 PID；修复 `recentErrors` 时区比较和 JSON 控制字符转义。
- 关闭阶段不再把 `ThreadAbortException` 记录为 ERROR。

### 功能与体验

- 所有对象命令支持 `instanceId`；路径查找包含未激活对象。
- `hierarchy.list` 支持 `rootInstanceId` / `maxDepth` / `limit`；`asset.find` 支持 `offset` / `limit`。
- `scene.save` 对未保存场景直接报错；`scene.new` / `scene.open` 增加 `discardUnsaved`；`scene.saveAs` / `prefab.create` 增加 `overwrite`。
- `gameObject.create` 对非法 `primitiveType` 返回 `INVALID_PARAMS`。
- `component.getProperty` 失败时返回可用属性路径；枚举读取增加越界保护。
- `ui.create` 仅 Button 创建 EventSystem，优先适配新输入系统，TMP 缺少默认字体时回退 UGUI Text。
- `material.setProperty` 返回已应用/跳过属性；`physics.bounds` 同时合并 Renderer 与 Collider。
- `viewport.screenshot` Play Mode 下 GameView 使用 ScreenCapture，可包含 Overlay UI；`includeBase64=true` 时返回 MCP image content。
- `/health` 增加 `protocolVersion`、`bridgeVersion`、`authRequired`、`pid`。

### 测试

- Node 单元测试：`cd server && npm test`。
- Unity EditMode 测试：`Packages/com.yys.unity-mcp-bridge/Tests/Editor`。
- GitHub Actions：Node 18/20/22 类型检查与单元测试。
- 已在 Unity 2019.4.40f1 中完成包编译和 9 个 EditMode 测试（全部通过）。

## 已完成内容

### 包结构

- Unity Bridge 已迁移为 UPM 包，推荐通过 Git URL 安装：

```text
Packages/com.yys.unity-mcp-bridge/package.json
```

- MCP Server 位于：

```text
server/
```

### 第一阶段

第一阶段已经完成，并已通过用户手动测试。

已验证链路：

- Unity Bridge `/health`
- Unity Bridge `/command`
- MCP Server 在客户端中配置与调用
- `unity_health`
- `unity_project_get_info`
- `unity_gameobject_create`
- `unity_transform_set`
- `unity_hierarchy_list`

第一阶段结论：MCP 客户端可以通过 MCP Server 操作 Unity Editor 中的场景对象。

### 第二阶段

第二阶段核心能力已经实现，并已验证“创建脚本后无需手动聚焦 Unity 即可继续完成编译/恢复 Bridge”的问题已解决。

已实现工具：

- `unity_component_list`
- `unity_component_add`
- `unity_component_remove`
- `unity_component_get`
- `unity_script_create`
- `unity_script_attach`
- `unity_asset_refresh`

当前实现细节：

- `script.create` 写入 `.cs` 后会导入脚本资源，并请求 Unity 脚本编译。
- `script.attach` 支持 `compileTimeoutMs`。
- `script.attach` 会等待目标脚本类型可解析后再尝试挂载。
- Bridge 在脚本域重载后通过 `DidReloadScripts` 自动恢复监听。
- `script.attach` 失败时会返回结构化 details，包含等待状态、候选类型和近期 Unity Console 错误。

## 已解决问题

### 脚本创建后 Unity 需要手动聚焦才继续编译

历史现象：

- 通过 MCP 创建脚本后，Unity 曾需要手动聚焦窗口才会继续完成编译。
- 或者脚本编译触发域重载后，Bridge/MCP 监听需要 Unity 聚焦后才恢复。

修复记录：

1. `0.2.1`：创建脚本后强制导入资源、请求编译；挂载时等待目标类型加载。
2. `0.2.2`：Bridge 初始化时立即启动，脚本域重载完成后通过 `DidReloadScripts` 主动恢复监听；等待逻辑加入 `EditorApplication.isUpdating`。

当前结论：用户测试确认该问题已经不存在。

## 下一步优先级

### P0：第二阶段收尾

- 增强脚本编译失败诊断。已完成。
- 明确返回 `SCRIPT_COMPILE_FAILED` 的 details。已完成。
- 补充第二阶段测试结果记录。已补充失败诊断验收项，并已在 Unity 2019.4.40f1 中完成包编译与 EditMode 测试。
- 如条件允许，增加 Unity EditMode 测试。

### P1：第三阶段 Scene 与 Prefab

完成第二阶段收尾后，进入 Scene 与 Prefab 能力：

- `scene.new`。已实现。
- `scene.open`。已实现。
- `scene.saveAs`。已实现。
- `scene.getDirty`。已实现。
- `prefab.create`。已实现。
- `prefab.instantiate`。已实现。
- `prefab.apply`。已实现。

第三阶段已完成代码实现，并已由用户手动验证创建场景和 Prefab 正常。

### P2：第四阶段 Asset 与 Inspector 属性

- `asset.find`。已实现。
- `asset.load`。已实现。
- `asset.createFolder`。已实现。
- `asset.delete`。已实现。
- `component.setProperty`。已实现，支持基础 `SerializedProperty` 类型。
- `component.getProperty`。已实现，支持基础 `SerializedProperty` 类型。

第四阶段已完成代码实现，并已由用户手动验证正常。

### P3：稳定性与 Bridge 命令权限

- 命令白名单与 Bridge 命令权限控制。已实现部分高风险 MCP 命令拦截。
- 删除、脚本写入等 MCP Bridge 命令的权限开关。已实现 Unity 菜单开关。
- 日志文件。已实现 `Library/UnityMcp/bridge.log`。
- Bridge 端口冲突处理。已实现 `8765-8775` 端口回退。
- MCP Server 自动探测 Bridge。已实现本地端口扫描。

第五阶段已完成代码实现，并已由用户手动验证正常。

说明：`Bridge Permissions` 只限制 MCP Bridge 暴露的命令入口，不限制 Codex、Shell、Unity UI 或文件系统层面的其他操作路径。

### P4：多工程路由

支持同时打开多个 Unity 工程的场景：

- Bridge `/health` 返回 `projectPath`、`productName`、`instanceId`，让 MCP Server 识别 Bridge 所属工程。已实现。
- MCP Server 并发探测端口范围内的所有 Bridge，按显式环境变量 → CWD 推断 → 唯一在线 Bridge 的优先级路由。已实现。
- 多 Bridge 在线且没有规则命中时返回 `BRIDGE_AMBIGUOUS`，错误信息列出所有候选。已实现。
- 新增工具 `unity_bridge_list`、`unity_bridge_select`、`unity_bridge_current`，用于查询和运行时切换目标 Bridge。已实现。
- Bridge 重启或端口漂移时，命令失败会自动重新发现并切换。已实现。

第六阶段已完成代码实现，并已由用户手动验收。

## 阶段完成结论

当前规划的第一至第六阶段均已完成代码实现，并已通过用户手动验收。

## 常用验证命令

MCP Server 类型检查：

```powershell
cd server
npm run typecheck
```

MCP Server 构建与测试：

```powershell
cd server
npm run build
npm test
```

Unity EditMode 测试（工程需安装 `com.unity.test-framework`）：

```text
Window > General > Test Runner > EditMode > Run All
```

检查 Git 状态：

```powershell
rtk git status --short
```

## 重要文件

- 英文 README：`README.md`
- 中文 README：`README.zh-CN.md`
- MCP 使用说明：`docs/mcp-usage-guide.md`
- 当前进度：`docs/development-status.md`
- 第二阶段手动验收：`docs/phase2-manual-test.md`
- Unity 包变更日志：`Packages/com.yys.unity-mcp-bridge/CHANGELOG.md`
- Unity Bridge 入口：`Packages/com.yys.unity-mcp-bridge/Editor/Bridge/McpBridgeServer.cs`
- HTTP Bridge：`Packages/com.yys.unity-mcp-bridge/Editor/Bridge/McpHttpListener.cs`
- 健康快照：`Packages/com.yys.unity-mcp-bridge/Editor/Bridge/McpHealthState.cs`
- Bridge 认证：`Packages/com.yys.unity-mcp-bridge/Editor/Bridge/BridgeAuth.cs`
- 路径校验：`Packages/com.yys.unity-mcp-bridge/Editor/Utils/AssetPathUtil.cs`
- 脚本命令：`Packages/com.yys.unity-mcp-bridge/Editor/Commands/ScriptCommands.cs`
- MCP 工具注册：`server/src/tools/registerTools.ts`
- MCP 参数 schema：`server/src/tools/schemas.ts`
- Node 测试：`server/test/`
- Unity 测试：`Packages/com.yys.unity-mcp-bridge/Tests/Editor/`
- CI：`.github/workflows/ci.yml`
