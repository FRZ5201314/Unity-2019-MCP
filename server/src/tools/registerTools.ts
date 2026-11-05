import type { McpServer } from "@modelcontextprotocol/sdk/server/mcp.js";
import type { UnityBridgeClient } from "../unity/UnityBridgeClient.js";
import { toErrorText } from "../errors.js";
import {
  assetCreateFolderSchema,
  assetFindSchema,
  assetPathSchema,
  bridgeSelectSchema,
  componentPropertyGetSchema,
  componentPropertySetSchema,
  componentSchema,
  consoleGetLogsSchema,
  editorPlayModeSchema,
  emptySchema,
  gameObjectCreateSchema,
  gameObjectRenameSchema,
  hierarchyListSchema,
  materialSetPropertySchema,
  objectRefSchema,
  physicsBoundsSchema,
  physicsRaycastSchema,
  prefabCreateSchema,
  prefabInstantiateSchema,
  sceneNewSchema,
  sceneOpenSchema,
  sceneSaveAsSchema,
  scriptAttachSchema,
  scriptCreateSchema,
  transformSetSchema,
  uiCreateSchema,
  viewportScreenshotSchema,
} from "./schemas.js";

type ToolSchema = Parameters<McpServer["tool"]>[2];

export function registerTools(server: McpServer, bridge: UnityBridgeClient): void {
  register(server, "unity_health", "Check whether the Unity Editor bridge is reachable.", emptySchema, async () => bridge.health());
  register(server, "unity_bridge_list", "List all Unity bridges discovered on the configured port range.", emptySchema, async () => bridge.listBridges());
  register(server, "unity_bridge_select", "Bind the current MCP session to a specific Unity bridge.", bridgeSelectSchema, async args => bridge.selectBridge(args));
  register(server, "unity_bridge_current", "Get the Unity bridge currently bound to this MCP session.", emptySchema, async () => bridge.describeCurrent());
  register(server, "unity_bridge_get_config", "Get Unity bridge safety configuration.", emptySchema, async () => bridge.command("bridge.getConfig"));
  register(server, "unity_bridge_get_log_path", "Get Unity bridge log file path.", emptySchema, async () => bridge.command("bridge.getLogPath"));
  register(server, "unity_project_get_info", "Get Unity version and current project information.", emptySchema, async () => bridge.command("project.getInfo"));
  register(server, "unity_scene_get_active", "Get the active Unity scene.", emptySchema, async () => bridge.command("scene.getActive"));
  register(server, "unity_scene_new", "Create a new Unity scene.", sceneNewSchema, async args => bridge.command("scene.new", args));
  register(server, "unity_scene_open", "Open a Unity scene asset.", sceneOpenSchema, async args => bridge.command("scene.open", args));
  register(server, "unity_scene_save", "Save the active Unity scene.", emptySchema, async () => bridge.command("scene.save"));
  register(server, "unity_scene_save_as", "Save the active Unity scene to a path.", sceneSaveAsSchema, async args => bridge.command("scene.saveAs", args));
  register(server, "unity_scene_get_dirty", "Check whether the active Unity scene has unsaved changes.", emptySchema, async () => bridge.command("scene.getDirty"));
  register(server, "unity_hierarchy_list", "List GameObjects in the active scene hierarchy.", hierarchyListSchema, async args => bridge.command("hierarchy.list", args));
  register(server, "unity_gameobject_create", "Create a GameObject in the active scene.", gameObjectCreateSchema, async args => bridge.command("gameObject.create", args));
  register(server, "unity_gameobject_delete", "Delete a GameObject by hierarchy path or instanceId.", objectRefSchema, async args => bridge.command("gameObject.delete", args));
  register(server, "unity_gameobject_find", "Find a GameObject by hierarchy path or instanceId (inactive objects included).", objectRefSchema, async args => bridge.command("gameObject.find", args));
  register(server, "unity_gameobject_rename", "Rename a GameObject by hierarchy path or instanceId.", gameObjectRenameSchema, async args => bridge.command("gameObject.rename", args));
  register(server, "unity_transform_get", "Get a GameObject transform by hierarchy path or instanceId.", objectRefSchema, async args => bridge.command("transform.get", args));
  register(server, "unity_transform_set", "Set a GameObject transform by hierarchy path or instanceId.", transformSetSchema, async args => bridge.command("transform.set", args));
  register(server, "unity_component_list", "List components on a GameObject.", objectRefSchema, async args => bridge.command("component.list", args));
  register(server, "unity_component_add", "Add a component to a GameObject.", componentSchema, async args => bridge.command("component.add", args));
  register(server, "unity_component_remove", "Remove a component from a GameObject.", componentSchema, async args => bridge.command("component.remove", args));
  register(server, "unity_component_get", "Get a component on a GameObject.", componentSchema, async args => bridge.command("component.get", args));
  register(server, "unity_component_get_property", "Get a SerializedProperty value from a component.", componentPropertyGetSchema, async args => bridge.command("component.getProperty", args));
  register(server, "unity_component_set_property", "Set a SerializedProperty value on a component.", componentPropertySetSchema, async args => bridge.command("component.setProperty", args));
  register(server, "unity_script_create", "Create a C# MonoBehaviour script under Assets.", scriptCreateSchema, async args => bridge.command("script.create", args));
  register(server, "unity_script_attach", "Attach a compiled script component to a GameObject.", scriptAttachSchema, async args => bridge.command("script.attach", args));
  register(server, "unity_asset_refresh", "Refresh the Unity AssetDatabase.", emptySchema, async () => bridge.command("asset.refresh"));
  register(server, "unity_asset_find", "Find assets with an AssetDatabase filter.", assetFindSchema, async args => bridge.command("asset.find", args));
  register(server, "unity_asset_load", "Load asset metadata by path.", assetPathSchema, async args => bridge.command("asset.load", args));
  register(server, "unity_asset_create_folder", "Create a folder under Assets.", assetCreateFolderSchema, async args => bridge.command("asset.createFolder", args));
  register(server, "unity_asset_delete", "Delete an asset under Assets.", assetPathSchema, async args => bridge.command("asset.delete", args));
  register(server, "unity_prefab_create", "Create a prefab asset from a scene GameObject.", prefabCreateSchema, async args => bridge.command("prefab.create", args));
  register(server, "unity_prefab_instantiate", "Instantiate a prefab asset into the active scene.", prefabInstantiateSchema, async args => bridge.command("prefab.instantiate", args));
  register(server, "unity_prefab_apply", "Apply a prefab instance back to its prefab asset.", objectRefSchema, async args => bridge.command("prefab.apply", args));
  register(server, "unity_console_get_logs", "Get recent console logs from Unity Editor.", consoleGetLogsSchema, async args => bridge.command("console.getLogs", args));
  register(server, "unity_console_clear", "Clear Unity Editor console logs.", emptySchema, async () => bridge.command("console.clear"));
  register(server, "unity_viewport_screenshot", "Capture a screenshot from SceneView, GameView or MainCamera. Set includeBase64=true to receive an MCP image block.", viewportScreenshotSchema, async args => bridge.command("viewport.screenshot", args));
  register(server, "unity_editor_play_mode", "Control Unity Editor play mode (play, stop, pause, unpause, step, getState).", editorPlayModeSchema, async args => bridge.command("editor.playMode", args));
  register(server, "unity_ui_create", "Create standard UI elements (Canvas, Button, Text, Image, Panel).", uiCreateSchema, async args => bridge.command("ui.create", args));
  register(server, "unity_bounds_get", "Get composite world-space bounds of a GameObject.", physicsBoundsSchema, async args => bridge.command("physics.bounds", args));
  register(server, "unity_raycast", "Cast a physics ray in the scene.", physicsRaycastSchema, async args => bridge.command("physics.raycast", args));
  register(server, "unity_material_set_property", "Set properties on a Material asset or GameObject renderer.", materialSetPropertySchema, async args => bridge.command("material.setProperty", args));
}

function register(
  server: McpServer,
  name: string,
  description: string,
  schema: ToolSchema,
  handler: (args: Record<string, unknown>) => Promise<unknown>,
): void {
  server.tool(name, description, schema, async args => {
    try {
      const result = await handler(args);
      return buildToolResult(result);
    } catch (error) {
      return {
        isError: true,
        content: [
          {
            type: "text",
            text: toErrorText(error),
          },
        ],
      };
    }
  });
}

/**
 * 截图工具在 includeBase64=true 时会返回 base64 字段。
 * 这里把它转换成 MCP image content，便于多模态客户端直接查看；文本部分去掉 base64 避免重复占用上下文。
 */
function buildToolResult(result: unknown) {
  if (isImageResult(result)) {
    const { base64, mimeType, ...metadata } = result;
    return {
      content: [
        { type: "text" as const, text: JSON.stringify(metadata, null, 2) },
        { type: "image" as const, data: base64, mimeType: typeof mimeType === "string" ? mimeType : "image/png" },
      ],
    };
  }

  return {
    content: [
      {
        type: "text" as const,
        text: JSON.stringify(result, null, 2),
      },
    ],
  };
}

function isImageResult(value: unknown): value is Record<string, unknown> & { base64: string; mimeType?: unknown } {
  return value !== null && typeof value === "object" && typeof (value as { base64?: unknown }).base64 === "string" && (value as { base64: string }).base64.length > 0;
}
