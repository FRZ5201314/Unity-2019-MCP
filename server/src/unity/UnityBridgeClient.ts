import { randomUUID } from "node:crypto";
import { BridgeError } from "../errors.js";
import type { BridgeRegistry, BridgeSelection } from "./BridgeRegistry.js";
import type { UnityBridgeRequest, UnityBridgeResponse } from "./UnityBridgeTypes.js";

/**
 * 只读命令：连接失败时允许自动重试一次。
 * 写命令（创建、删除、保存、播放模式等）不自动重试，避免响应丢失后重复执行。
 */
const READ_ONLY_COMMANDS = new Set([
  "bridge.getConfig",
  "bridge.getLogPath",
  "project.getInfo",
  "scene.getActive",
  "scene.getDirty",
  "hierarchy.list",
  "gameObject.find",
  "transform.get",
  "component.list",
  "component.get",
  "component.getProperty",
  "asset.find",
  "asset.load",
  "console.getLogs",
  "physics.bounds",
  "physics.raycast",
]);

export function isReadOnlyCommand(command: string): boolean {
  return READ_ONLY_COMMANDS.has(command);
}

export class UnityBridgeClient {
  private readonly registry: BridgeRegistry;
  private readonly timeoutMs: number;
  private currentSelection: BridgeSelection | null = null;
  private resolvePromise: Promise<BridgeSelection> | null = null;

  public constructor(registry: BridgeRegistry, timeoutMs: number) {
    this.registry = registry;
    this.timeoutMs = timeoutMs;
  }

  public async health(): Promise<unknown> {
    const selection = await this.ensureSelection();
    try {
      return await this.fetchJson(`${selection.url}/health`, { method: "GET" });
    } catch (error) {
      if (!(error instanceof BridgeError)) {
        throw error;
      }
      try {
        await this.refreshSelection();
        const next = await this.ensureSelection();
        return await this.fetchJson(`${next.url}/health`, { method: "GET" });
      } catch {
        throw error;
      }
    }
  }

  public async command<T>(command: string, params: Record<string, unknown> = {}): Promise<T> {
    const request: UnityBridgeRequest = {
      id: randomUUID(),
      command,
      params,
    };

    let selection = await this.ensureSelection();
    try {
      return await this.sendCommand<T>(selection, request);
    } catch (error) {
      if (!(error instanceof BridgeError)) {
        throw error;
      }

      // token 在域重载后会轮换；请求尚未被执行，可以安全刷新 token 后重试一次。
      if (error.code === "AUTH_TOKEN_MISSING" || error.code === "UNAUTHORIZED") {
        await this.refreshSelection();
        selection = await this.ensureSelection();
        return await this.sendCommand<T>(selection, request);
      }

      if (error.code !== "BRIDGE_UNAVAILABLE") {
        throw error;
      }

      // 连接失败时刷新选择，让下一次命令能定位到新端口；写命令不重发。
      await this.refreshSelection();
      if (!isReadOnlyCommand(command)) {
        throw error;
      }

      selection = await this.ensureSelection();
      return await this.sendCommand<T>(selection, request);
    }
  }

  public async listBridges(): Promise<unknown[]> {
    const entries = await this.registry.list(true);
    const current = this.currentSelection;
    return entries.map(entry => ({
      url: entry.url,
      projectPath: entry.projectPath,
      productName: entry.productName,
      instanceId: entry.instanceId,
      unityVersion: entry.unityVersion,
      protocolVersion: entry.protocolVersion,
      bridgeVersion: entry.bridgeVersion,
      authRequired: entry.authRequired,
      isCurrent: current ? current.url === entry.url : false,
    }));
  }

  public async selectBridge(filter: { url?: string; projectPath?: string; projectName?: string; instanceId?: string }): Promise<unknown> {
    const selection = await this.registry.select(filter);
    this.currentSelection = selection;
    return this.describeSelection(selection, selection.reason);
  }

  public async describeCurrent(): Promise<unknown> {
    const selection = await this.ensureSelection();
    return this.describeSelection(selection, selection.reason);
  }

  private async sendCommand<T>(selection: BridgeSelection, request: UnityBridgeRequest): Promise<T> {
    const init: RequestInit = {
      method: "POST",
      headers: buildCommandHeaders(selection),
      body: JSON.stringify(request),
    };

    const response = await this.fetchJson<UnityBridgeResponse<T>>(`${selection.url}/command`, init);
    if (!response.ok) {
      throw new BridgeError(
        response.error?.code ?? "OPERATION_FAILED",
        response.error?.message ?? "Unity bridge command failed.",
        response.error?.details,
      );
    }

    return response.result as T;
  }

  private describeSelection(selection: BridgeSelection, reason: string): Record<string, unknown> {
    return {
      url: selection.url,
      reason,
      projectPath: selection.entry?.projectPath ?? null,
      productName: selection.entry?.productName ?? null,
      instanceId: selection.entry?.instanceId ?? null,
      unityVersion: selection.entry?.unityVersion ?? null,
      protocolVersion: selection.entry?.protocolVersion ?? null,
      bridgeVersion: selection.entry?.bridgeVersion ?? null,
      authRequired: selection.entry?.authRequired ?? false,
    };
  }

  private async ensureSelection(): Promise<BridgeSelection> {
    if (this.currentSelection) {
      return this.currentSelection;
    }
    if (!this.resolvePromise) {
      this.resolvePromise = this.registry.resolve();
    }
    try {
      this.currentSelection = await this.resolvePromise;
      return this.currentSelection;
    } finally {
      this.resolvePromise = null;
    }
  }

  private async refreshSelection(): Promise<void> {
    this.currentSelection = null;
    this.resolvePromise = this.registry.resolve(true);
    try {
      this.currentSelection = await this.resolvePromise;
    } finally {
      this.resolvePromise = null;
    }
  }

  private async fetchJson<T = unknown>(url: string, init: RequestInit): Promise<T> {
    const controller = new AbortController();
    const timeout = setTimeout(() => controller.abort(), this.timeoutMs);

    try {
      const response = await fetch(url, { ...init, signal: controller.signal });
      if (!response.ok) {
        const bridgeError = await readErrorResponse(response);
        if (bridgeError) {
          throw bridgeError;
        }
        throw new BridgeError("BRIDGE_HTTP_ERROR", `Unity bridge returned HTTP ${response.status}.`);
      }

      return (await response.json()) as T;
    } catch (error) {
      if (error instanceof BridgeError) {
        throw error;
      }

      if (isAbortError(error)) {
        throw new BridgeError(
          "COMMAND_TIMEOUT",
          `Timed out after ${this.timeoutMs}ms waiting for Unity bridge at ${url}. The command may still be running in Unity; check the Unity Console before retrying.`,
        );
      }

      const message = error instanceof Error ? error.message : String(error);
      throw new BridgeError(
        "BRIDGE_UNAVAILABLE",
        `Could not reach Unity bridge at ${url}. Open the Unity project and start the bridge from the Tools > Unity MCP window. ${message}`,
      );
    } finally {
      clearTimeout(timeout);
    }
  }
}

function buildCommandHeaders(selection: BridgeSelection): Record<string, string> {
  const headers: Record<string, string> = { "content-type": "application/json" };
  const entry = selection.entry;
  if (!entry?.authRequired) {
    return headers;
  }

  if (!entry.authToken) {
    const tokenPath = entry.projectPath
      ? `${entry.projectPath.replace(/\\/g, "/")}/Library/UnityMcp/bridge.token`
      : "Library/UnityMcp/bridge.token";
    throw new BridgeError(
      "AUTH_TOKEN_MISSING",
      `Unity bridge requires an auth token, but it could not be read from ${tokenPath}. Ensure the Unity Bridge and MCP Server are updated together, then restart the bridge or disable "Require Auth Token" in Tools > Unity MCP.`,
    );
  }

  headers["x-unity-mcp-token"] = entry.authToken;
  return headers;
}

async function readErrorResponse(response: Response): Promise<BridgeError | null> {
  try {
    const payload = (await response.json()) as { error?: { code?: unknown; message?: unknown; details?: unknown } };
    const code = typeof payload.error?.code === "string" ? payload.error.code : null;
    const message = typeof payload.error?.message === "string" ? payload.error.message : null;
    if (code && message) {
      return new BridgeError(code, message, payload.error?.details);
    }
  } catch {
    // 非 JSON 错误响应交给调用方使用通用 HTTP 错误码。
  }
  return null;
}

function isAbortError(error: unknown): boolean {
  return typeof error === "object" && error !== null && (error as { name?: unknown }).name === "AbortError";
}
