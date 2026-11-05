# Unity MCP Bridge Package

**English** | [简体中文](README.zh-CN.md)

Unity Editor Bridge for Unity MCP.

Supports Unity 2019.4 LTS and newer.

## Install from Git

In your Unity project:

1. Open `Window > Package Manager`.
2. Click `+`.
3. Choose `Add package from git URL...`.
4. Paste one of the following URLs:

```text
https://github.com/FRZ5201314/UnityEditorMCP.git?path=/Packages/com.yys.unity-mcp-bridge
```

```text
https://gitee.com/furanzhang/unity-editor-mcp.git?path=/Packages/com.yys.unity-mcp-bridge
```

**No tag is required.** Without a tag, Unity Package Manager follows the repository's default branch. Unity Package Manager requires Git to be installed and available in `PATH`. To pin a release, append a tag such as `#v0.8.0`. If you publish new commits or change branches, use Package Manager's update action or remove/re-add the package to refresh the cached Git package.

After import, the Bridge starts automatically with the Editor and listens on:

```text
http://127.0.0.1:8765
```

Open `Tools > Unity MCP` to view status, start/stop the Bridge, inspect logs, manage screenshots, and change permission/auth settings.

## Local Development

To develop against this repository, use `Add package from disk...` and select:

```text
<repo-path>\Packages\com.yys.unity-mcp-bridge\package.json
```

## Dependencies

This package declares no extra Unity package dependencies and does not require a specific JSON library.

To avoid conflicts with existing `JsonDotNet`, `Newtonsoft.Json`, or other JSON DLLs in the target project, the Bridge uses a lightweight built-in JSON implementation for MCP messages.

## Notes

- This package contains only the Unity Editor Bridge; the Node.js MCP Server lives in `server/` at the repository root.
- Unity Editor APIs run on the Unity main thread.
- The Bridge tries ports `8765-8775` when the preferred port is occupied. AssetImportWorker processes skip Bridge startup to avoid duplicate listeners.
- Bridge logs are written to `Library/UnityMcp/bridge.log`, with the PID on every line.
- `/health` returns `projectPath`, `productName`, `instanceId`, `protocolVersion`, `bridgeVersion`, and `authRequired` for multi-project routing and compatibility checks.
- The Bridge generates and validates `Library/UnityMcp/bridge.token` by default. The MCP Server reads it automatically and sends it in the `X-Unity-Mcp-Token` header.
- The Bridge rejects requests with an `Origin` header, non-`application/json` content, and non-loopback `Host` headers. Request bodies are limited to 10 MB, and `/command` is limited to 200 requests per second.
- `Tools > Unity MCP` exposes `Allow Scene Object Delete`, `Allow Asset Delete`, `Allow Asset Write`, `Allow Script Write`, and `Require Auth Token`.
- These permissions only restrict MCP Bridge command entry points; they are not a global security boundary for Codex, shell access, the Unity UI, or the filesystem.
- `Allow Scene Object Delete` controls `gameObject.delete` and `component.remove`; `Allow Asset Delete` controls `asset.delete`; `Allow Asset Write` controls `prefab.create`, `prefab.apply`, `material.setProperty`, `scene.saveAs`, and `asset.createFolder`; `Allow Script Write` controls `script.create`.
- Script compilation triggers a Unity domain reload; the Bridge restores its listener automatically after the reload.
- Scripts can only be created under `Assets/` and must end with `.cs`. Paths are normalized and `..` / absolute paths are rejected.
- `script.create` imports the script and requests compilation. Identical content is treated as an idempotent retry.
- `script.attach` waits for the target component type to become available. `compileTimeoutMs` defaults to 20 seconds (maximum 30 seconds).
- Scene tools support new/open/save-as and dirty checks. `scene.save` returns an error for an unsaved scene; `scene.new` / `scene.open` refuse dirty scenes unless `discardUnsaved=true`.
- GameObject tools support empty objects and native primitives (`Cube`, `Sphere`, `Capsule`, `Cylinder`, `Plane`, `Quad`), rename, and hierarchy lookup. Lookup includes inactive objects and supports `instanceId`.
- Console tools (`console.getLogs`, `console.clear`) keep a ring buffer and support filtering by log level.
- Viewport tools (`viewport.screenshot`) capture SceneView, GameView, or MainCamera. In Play Mode, GameView prefers `ScreenCapture`, which can include Screen Space Overlay UI. In Edit Mode it falls back to camera rendering, which does not include Overlay UI or SceneView gizmos.
- Editor mode tools (`editor.playMode`) support Play, Stop, Pause, Unpause, Step, and GetState.
- UI tools (`ui.create`) support Canvas, Button, Text, Image, and Panel, prefer TextMeshPro and the new Input System, and fall back to UGUI Text when TMP has no default font.
- Physics tools support composite bounds (`physics.bounds`, Renderer + Collider) and raycasts (`physics.raycast`).
- Material tools (`material.setProperty`) edit colors, textures, and shader float properties, returning applied and skipped properties.
- Prefab tools create prefabs from scene objects, instantiate prefabs, and apply instance changes. Existing prefabs are not overwritten by default.
- Asset tools support search with `offset`/`limit`, metadata loading, folder creation, and deletion under `Assets/`.
- Inspector property tools support basic `SerializedProperty` read/write and return available property paths when a property is missing.
- `Tests/Editor` contains EditMode tests. Install `com.unity.test-framework` and run them from the Unity Test Runner.
