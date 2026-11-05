# 🎮 Unity Editor MCP

**English** | [简体中文](README.zh-CN.md)

Let MCP-capable AI clients drive the Unity Editor reliably.

Compatible with Unity `2019.4 LTS` and newer.

## ✨ Highlights

- 🔐 Local authentication token required by default; loopback-only JSON API that rejects browser cross-origin requests
- 🚀 Unity Bridge starts automatically with the Editor on `127.0.0.1:8765`; AssetImportWorker processes do not start duplicate Bridges
- 🔎 MCP Server auto-discovers Unity projects on ports `8765-8775`
- 🧭 Multi-project routing by project path, project name, or runtime selection
- 🧊 Native primitives in milliseconds: `unity_gameobject_create` supports Cube, Sphere, Capsule, Cylinder, Plane, and Quad without compiling scripts
- 📋 Console diagnostics: `unity_console_get_logs` / `unity_console_clear` expose logs and exception stacks for automated troubleshooting
- 📸 Viewport capture: `unity_viewport_screenshot` captures SceneView, GameView, or MainCamera images for multimodal workflows
- 🎮 Play mode control: `unity_editor_play_mode` switches Play, Stop, Pause, and Step for automated validation
- 🎨 Fast UI prototypes: `unity_ui_create` builds Canvas, Button, Text, Image, and Panel with TextMeshPro and EventSystem support
- 📐 Spatial awareness: `unity_bounds_get` computes composite bounds and `unity_raycast` performs physics raycasts
- 🖌️ Material editing: `unity_material_set_property` updates colors, textures, and shader float properties
- 🧱 Broad editor coverage: scenes, hierarchy, GameObjects, transforms, components, assets, prefabs, and scripts
- 🛠️ Built-in `Tools > Unity MCP` window for status, logs, screenshot management, and permission toggles

## 📦 Versions

| Module | Package / Version |
| --- | --- |
| Unity Bridge | `com.yys.unity-mcp-bridge@0.8.0` |
| MCP Server | `@luoluo123/unity-mcp-server@0.8.0` |
| Unity | `2019.4 LTS+` |
| Node.js | `18+` |

## ⚡ Quick Start

### 1. Install the Unity Bridge

In Unity, open:

```text
Window > Package Manager > + > Add package from git URL...
```

Copy one of the following Git URLs. **No tag is required** — the URL installs the latest default branch:

```text
https://github.com/FRZ5201314/UnityEditorMCP.git?path=/Packages/com.yys.unity-mcp-bridge
```

```text
https://gitee.com/furanzhang/unity-editor-mcp.git?path=/Packages/com.yys.unity-mcp-bridge
```

> Unity Package Manager requires Git to be installed and available in `PATH`.
>
> To pin a release, append a tag such as `#v0.8.0` to the URL. Without a tag, Unity Package Manager follows the repository's default branch. If you change branches or publish new commits, use Package Manager's update action or remove/re-add the package to refresh the cached Git package.

After the package is imported, open:

```text
Tools > Unity MCP
```

### 2. Configure the MCP Server

The MCP Server is published as an npm package. The recommended way to start it is `npx`:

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

> The Bridge requires an authentication token by default. The MCP Server reads the token from the target project's `Library/UnityMcp/bridge.token` automatically; no manual configuration is needed. If you must use an older MCP Server, disable `Require Auth Token` in `Tools > Unity MCP` as a temporary compatibility measure.

### 3. Verify the Connection

Start the Unity Editor and the MCP client, then call:

```text
unity_health
```

A successful response returns the Bridge status. Bridge logs are written to `Library/UnityMcp/bridge.log`, with the PID included on every line for multi-process diagnostics.

## 🧩 Project Layout

```text
Packages/com.yys.unity-mcp-bridge/   Unity Editor Bridge UPM package (including Tests/Editor)
server/                              Node.js MCP stdio server (including test/ and CI)
docs/                                Usage, testing, and implementation documents
.github/workflows/ci.yml             Node 18/20/22 typecheck and unit tests
```

## 🧭 Multiple Unity Projects

When several Unity projects are open, each Bridge takes an available port in `8765-8775`. The MCP Server selects the target in this order:

1. `UNITY_MCP_BRIDGE_URL`
2. `UNITY_MCP_PROJECT_PATH`
3. `UNITY_MCP_PROJECT_NAME`
4. Current working directory inference
5. The only online Bridge
6. Manual selection with `unity_bridge_list` / `unity_bridge_select` when multiple candidates exist

## 🔐 Authentication, Permissions, and Logs

The Bridge listens only on `127.0.0.1` and generates a random token:

```text
Library/UnityMcp/bridge.token
```

The MCP Server reads this token automatically and sends it in the `X-Unity-Mcp-Token` header. The Bridge also rejects requests with an `Origin` header, non-`application/json` content, and non-loopback `Host` headers to mitigate browser CSRF and DNS rebinding. Request bodies are limited to 10 MB, and `/command` is limited to 200 requests per second.

If you must use an older MCP Server, disable `Require Auth Token` in `Tools > Unity MCP` as a temporary workaround.

The `Tools > Unity MCP` window provides these toggles:

- `Allow Scene Object Delete`
- `Allow Asset Delete`
- `Allow Asset Write` (`prefab.create`, `prefab.apply`, `material.setProperty`, `scene.saveAs`, `asset.createFolder`)
- `Allow Script Write`
- `Require Auth Token`

These switches only restrict the MCP Bridge command entry points. They are not a global security boundary for Codex, shell access, the Unity UI, or the filesystem.

Bridge log:

```text
Library/UnityMcp/bridge.log
```

`/health` serves a cached snapshot maintained on the Unity main thread, so it stays responsive even when a long command or modal dialog blocks the Editor.

## 🛠 Common Tools

- `unity_health` — connection health check
- `unity_bridge_list` / `unity_bridge_select` — discover and switch between Bridges
- `unity_project_get_info` — Unity version and project information
- `unity_scene_get_active` / `unity_scene_open` / `unity_scene_save` — scene lifecycle management
- `unity_hierarchy_list` / `unity_gameobject_find` — hierarchy and object lookup; supports inactive objects, `instanceId`, `maxDepth`, and `limit`
- `unity_gameobject_create` — create GameObjects, including native primitives (`Cube`, `Sphere`, `Capsule`, `Cylinder`, `Plane`, `Quad`)
- `unity_transform_set` / `unity_transform_get` — world/local transform read and write; supports `instanceId`
- `unity_component_add` / `unity_component_set_property` — add components and edit properties; missing properties return available property paths
- `unity_console_get_logs` / `unity_console_clear` — query and clear Console logs and exception stacks
- `unity_viewport_screenshot` — capture SceneView, GameView, or MainCamera; Play Mode GameView uses `ScreenCapture`, and `includeBase64=true` returns MCP image content
- `unity_editor_play_mode` — Play / Stop / Pause / Step / GetState
- `unity_ui_create` — create Canvas, Button, Text, Image, and Panel; prefers TextMeshPro and falls back to UGUI Text
- `unity_bounds_get` / `unity_raycast` — composite bounds (Renderer + Collider) and physics raycasts
- `unity_material_set_property` — edit material colors, textures, and shader float properties; returns applied and skipped properties
- `unity_asset_find` / `unity_asset_refresh` — asset search with `offset` / `limit`, plus AssetDatabase refresh
- `unity_prefab_create` / `unity_prefab_instantiate` — create and instantiate prefabs; existing prefabs are not overwritten by default
- `unity_script_create` / `unity_script_attach` — create and attach MonoBehaviour scripts; identical content is treated as an idempotent retry
- Scene safety: `scene.save` returns an error for an unsaved scene; `scene.new` / `scene.open` require `discardUnsaved=true` to discard unsaved changes

For the full parameter reference, see the [Chinese usage guide](docs/mcp-usage-guide.md).

## 🧪 Development

MCP Server:

```bash
cd server
npm install
npm run typecheck
npm test
```

Unity EditMode tests:

```text
Window > General > Test Runner > EditMode > Run All
```

The test assembly requires `com.unity.test-framework`.

## 📚 Documentation

- [Full usage guide (Chinese)](docs/mcp-usage-guide.md)
- [Development status and recent fixes (Chinese)](docs/development-status.md)
- [Implementation plan (Chinese)](docs/implementation-plan.md)
- [Bridge changelog](Packages/com.yys.unity-mcp-bridge/CHANGELOG.md)

## 📄 License

MIT. See [LICENSE](LICENSE).
