import { readFileSync } from "node:fs";
import { fileURLToPath } from "node:url";

/**
 * 从 server/package.json 读取版本号，避免 MCP initialize 返回的版本与 npm 包版本脱节。
 * dist/version.js 与 package.json 的相对位置固定为 ../package.json。
 */
export function readServerVersion(): string {
  try {
    const packagePath = fileURLToPath(new URL("../package.json", import.meta.url));
    const parsed = JSON.parse(readFileSync(packagePath, "utf8")) as { version?: unknown };
    return typeof parsed.version === "string" && parsed.version.length > 0 ? parsed.version : "0.0.0";
  } catch {
    return "0.0.0";
  }
}
