import test from "node:test";
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { fileURLToPath } from "node:url";
import { loadConfig } from "../dist/config.js";
import { BridgeError, toErrorText } from "../dist/errors.js";
import { readServerVersion } from "../dist/version.js";

const ENV_KEYS = [
  "UNITY_MCP_BRIDGE_URL",
  "UNITY_MCP_TIMEOUT_MS",
  "UNITY_MCP_AUTO_DETECT",
  "UNITY_MCP_DETECT_HOST",
  "UNITY_MCP_DETECT_PORT_START",
  "UNITY_MCP_DETECT_PORT_END",
  "UNITY_MCP_PROJECT_PATH",
  "UNITY_MCP_PROJECT_NAME",
];

test("loadConfig 使用新的默认超时并解析环境变量", () => {
  const saved = new Map(ENV_KEYS.map(key => [key, process.env[key]]));
  try {
    for (const key of ENV_KEYS) {
      delete process.env[key];
    }

    const defaults = loadConfig();
    assert.equal(defaults.bridgeUrl, "http://127.0.0.1:8765");
    assert.equal(defaults.timeoutMs, 60_000);
    assert.equal(defaults.autoDetect, true);
    assert.equal(defaults.detectPortStart, 8765);
    assert.equal(defaults.detectPortEnd, 8775);

    process.env.UNITY_MCP_TIMEOUT_MS = "12345";
    process.env.UNITY_MCP_AUTO_DETECT = "false";
    process.env.UNITY_MCP_BRIDGE_URL = "http://127.0.0.1:9000";
    process.env.UNITY_MCP_PROJECT_PATH = "F:/Project";
    process.env.UNITY_MCP_PROJECT_NAME = "Demo";

    const custom = loadConfig();
    assert.equal(custom.timeoutMs, 12345);
    assert.equal(custom.autoDetect, false);
    assert.equal(custom.bridgeUrlExplicit, true);
    assert.equal(custom.projectPath, "F:/Project");
    assert.equal(custom.projectName, "Demo");
  } finally {
    for (const [key, value] of saved) {
      if (value === undefined) {
        delete process.env[key];
      } else {
        process.env[key] = value;
      }
    }
  }
});

test("readServerVersion 与 package.json 保持一致", () => {
  const packagePath = fileURLToPath(new URL("../package.json", import.meta.url));
  const expected = JSON.parse(readFileSync(packagePath, "utf8")).version;
  assert.equal(readServerVersion(), expected);
});

test("toErrorText 输出错误码和 details", () => {
  const error = new BridgeError("OBJECT_NOT_FOUND", "GameObject not found", { path: "A/B" });
  const text = toErrorText(error);
  assert.match(text, /OBJECT_NOT_FOUND/);
  assert.match(text, /A\/B/);
  assert.equal(toErrorText(new Error("plain")), "plain");
});
