import test, { afterEach, beforeEach } from "node:test";
import assert from "node:assert/strict";
import { UnityBridgeClient, isReadOnlyCommand } from "../dist/unity/UnityBridgeClient.js";

const originalFetch = globalThis.fetch;
let calls;

beforeEach(() => {
  calls = [];
});

afterEach(() => {
  globalThis.fetch = originalFetch;
});

function makeEntry(overrides = {}) {
  return {
    url: "http://127.0.0.1:9999",
    projectPath: "C:/Project",
    productName: "Project",
    instanceId: "instance",
    unityVersion: "2021.3.40f1",
    protocolVersion: 1,
    bridgeVersion: "0.7.1",
    authRequired: false,
    authToken: null,
    rawHealth: { ok: true, service: "Unity MCP" },
    ...overrides,
  };
}

function makeRegistry(entry) {
  const selection = { url: entry.url, reason: "test", entry };
  return {
    resolve: async () => selection,
    list: async () => [entry],
    select: async () => selection,
  };
}

function successResponse(result) {
  return new Response(JSON.stringify({ ok: true, id: "request", result, error: null }), {
    status: 200,
    headers: { "content-type": "application/json" },
  });
}

test("authRequired 时发送 X-Unity-Mcp-Token", async () => {
  globalThis.fetch = async (url, init) => {
    calls.push({ url: String(url), init });
    return successResponse({ ok: true });
  };

  const client = new UnityBridgeClient(makeRegistry(makeEntry({ authRequired: true, authToken: "secret" })), 5000);
  await client.command("project.getInfo");

  assert.equal(calls.length, 1);
  assert.equal(calls[0].init.headers["x-unity-mcp-token"], "secret");
});

test("缺少 token 时直接返回 AUTH_TOKEN_MISSING 且不发请求", async () => {
  globalThis.fetch = async (url, init) => {
    calls.push({ url: String(url), init });
    return successResponse({});
  };

  const client = new UnityBridgeClient(makeRegistry(makeEntry({ authRequired: true, authToken: null })), 5000);
  await assert.rejects(
    () => client.command("project.getInfo"),
    error => error.code === "AUTH_TOKEN_MISSING",
  );
  assert.equal(calls.length, 0);
});

test("写命令超时不自动重试", async () => {
  globalThis.fetch = async () => {
    calls.push("call");
    const error = new Error("The operation was aborted");
    error.name = "AbortError";
    throw error;
  };

  const client = new UnityBridgeClient(makeRegistry(makeEntry()), 5000);
  await assert.rejects(
    () => client.command("gameObject.create"),
    error => error.code === "COMMAND_TIMEOUT",
  );
  assert.equal(calls.length, 1);
});

test("写命令连接失败不自动重试", async () => {
  globalThis.fetch = async () => {
    calls.push("call");
    throw new TypeError("fetch failed");
  };

  const client = new UnityBridgeClient(makeRegistry(makeEntry()), 5000);
  await assert.rejects(
    () => client.command("gameObject.create"),
    error => error.code === "BRIDGE_UNAVAILABLE",
  );
  assert.equal(calls.length, 1);
});

test("只读命令连接失败自动重试一次", async () => {
  globalThis.fetch = async () => {
    calls.push("call");
    if (calls.length === 1) {
      throw new TypeError("fetch failed");
    }
    return successResponse({ unityVersion: "2021.3.40f1" });
  };

  const client = new UnityBridgeClient(makeRegistry(makeEntry()), 5000);
  const result = await client.command("project.getInfo");
  assert.equal(calls.length, 2);
  assert.equal(result.unityVersion, "2021.3.40f1");
});

test("HTTP 5xx 携带结构化错误时保留原始错误码且不重试", async () => {
  globalThis.fetch = async () => {
    calls.push("call");
    return new Response(JSON.stringify({ ok: false, error: { code: "OPERATION_FAILED", message: "boom" } }), {
      status: 500,
      headers: { "content-type": "application/json" },
    });
  };

  const client = new UnityBridgeClient(makeRegistry(makeEntry()), 5000);
  await assert.rejects(
    () => client.command("project.getInfo"),
    error => error.code === "OPERATION_FAILED" && error.message === "boom",
  );
  assert.equal(calls.length, 1);
});

test("UNAUTHORIZED 时刷新 token 并重试一次", async () => {
  let requestCount = 0;
  globalThis.fetch = async () => {
    calls.push("call");
    requestCount += 1;
    if (requestCount === 1) {
      return new Response(JSON.stringify({ ok: false, error: { code: "UNAUTHORIZED", message: "bad token" } }), {
        status: 200,
        headers: { "content-type": "application/json" },
      });
    }
    return successResponse({ retried: true });
  };

  const client = new UnityBridgeClient(makeRegistry(makeEntry({ authRequired: true, authToken: "old-token" })), 5000);
  const result = await client.command("gameObject.create");
  assert.equal(calls.length, 2);
  assert.deepEqual(result, { retried: true });
});

test("只读命令列表符合预期", () => {
  assert.equal(isReadOnlyCommand("project.getInfo"), true);
  assert.equal(isReadOnlyCommand("hierarchy.list"), true);
  assert.equal(isReadOnlyCommand("gameObject.create"), false);
  assert.equal(isReadOnlyCommand("scene.save"), false);
  assert.equal(isReadOnlyCommand("script.create"), false);
});
