import test, { afterEach } from "node:test";
import assert from "node:assert/strict";
import { promises as fs } from "node:fs";
import os from "node:os";
import path from "node:path";
import { BridgeRegistry } from "../dist/unity/BridgeRegistry.js";

const originalFetch = globalThis.fetch;

afterEach(() => {
  globalThis.fetch = originalFetch;
});

function health(overrides = {}) {
  return {
    ok: true,
    service: "Unity MCP",
    unityVersion: "2021.3.40f1",
    bridgeUrl: "http://127.0.0.1:8765/",
    projectPath: "C:/ProjectA",
    productName: "ProjectA",
    instanceId: "instance-a",
    protocolVersion: 1,
    bridgeVersion: "0.7.1",
    authRequired: false,
    config: {},
    ...overrides,
  };
}

function jsonResponse(payload, status = 200) {
  return new Response(JSON.stringify(payload), {
    status,
    headers: { "content-type": "application/json" },
  });
}

function makeRegistry(overrides = {}) {
  return new BridgeRegistry({
    detectUrls: ["http://127.0.0.1:8765", "http://127.0.0.1:8766"],
    probeTimeoutMs: 200,
    bridgeUrl: "http://127.0.0.1:8765",
    bridgeUrlExplicit: false,
    projectPath: null,
    projectName: null,
    cwd: "C:/work",
    cwdProjectPath: null,
    ...overrides,
  });
}

test("按 projectPath 精确匹配多个 Bridge", async () => {
  globalThis.fetch = async url => {
    if (String(url).includes("8765")) {
      return jsonResponse(health({ projectPath: "C:/ProjectA", productName: "A" }));
    }
    return jsonResponse(health({ projectPath: "C:/ProjectB", productName: "B" }));
  };

  const registry = makeRegistry({ projectPath: "C:\\ProjectB" });
  const selection = await registry.resolve();
  assert.equal(selection.url, "http://127.0.0.1:8766");
  assert.equal(selection.entry?.productName, "B");
});

test("多个 Bridge 且无选择条件时返回 BRIDGE_AMBIGUOUS", async () => {
  globalThis.fetch = async url => {
    const port = String(url).includes("8765") ? 8765 : 8766;
    return jsonResponse(health({ projectPath: `C:/Project${port}`, productName: `P${port}` }));
  };

  const registry = makeRegistry();
  await assert.rejects(
    () => registry.resolve(),
    error => error.code === "BRIDGE_AMBIGUOUS" && Array.isArray(error.details.candidates) && error.details.candidates.length === 2,
  );
});

test("过滤非 Unity MCP 的 /health 响应", async () => {
  globalThis.fetch = async url => {
    if (String(url).includes("8765")) {
      return jsonResponse({ ok: true, service: "Something Else" });
    }
    return jsonResponse(health({ projectPath: "C:/ProjectB", productName: "B" }));
  };

  const registry = makeRegistry();
  const entries = await registry.list(true);
  assert.equal(entries.length, 1);
  assert.equal(entries[0].url, "http://127.0.0.1:8766");
});

test("拒绝协议版本高于 Server 的 Bridge", async () => {
  globalThis.fetch = async () => jsonResponse(health({ protocolVersion: 99 }));

  const registry = makeRegistry();
  await assert.rejects(
    () => registry.resolve(),
    error => error.code === "PROTOCOL_UNSUPPORTED" && error.details.supportedProtocolVersion === 1,
  );
});

test("authRequired 时从工程目录读取 bridge.token", async () => {
  const projectDir = await fs.mkdtemp(path.join(os.tmpdir(), "unity-mcp-registry-"));
  const tokenDir = path.join(projectDir, "Library", "UnityMcp");
  await fs.mkdir(tokenDir, { recursive: true });
  await fs.writeFile(path.join(tokenDir, "bridge.token"), "secret-token\n", "utf8");

  try {
    globalThis.fetch = async url => {
      if (String(url).includes("8765")) {
        return jsonResponse(health({ projectPath: projectDir, authRequired: true }));
      }
      return jsonResponse({ ok: false, service: "Something Else" });
    };
    const registry = makeRegistry();
    const entries = await registry.list(true);
    assert.equal(entries.length, 1);
    assert.equal(entries[0].authRequired, true);
    assert.equal(entries[0].authToken, "secret-token");
  } finally {
    await fs.rm(projectDir, { recursive: true, force: true });
  }
});

test("显式 URL 指向不支持的协议时返回 PROTOCOL_UNSUPPORTED", async () => {
  globalThis.fetch = async () => jsonResponse(health({ protocolVersion: 2 }));

  const registry = makeRegistry({
    bridgeUrlExplicit: true,
    bridgeUrl: "http://127.0.0.1:8765",
  });

  await assert.rejects(
    () => registry.resolve(),
    error => error.code === "PROTOCOL_UNSUPPORTED",
  );
});
