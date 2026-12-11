#!/usr/bin/env node
/**
 * Cross-platform npx wrapper so MCP servers (codegraph, context7, etc.) work
 * identically on Windows (without cmd /c breaks on macOS/Linux) and Unix,
 * with zero Node DEP0190 shell-concatenation warnings.
 */
const { spawn } = require("node:child_process");
const fs = require("node:fs");
const path = require("node:path");

const nodeDir = path.dirname(process.execPath);
const candidates = [
  path.join(nodeDir, "node_modules", "npm", "bin", "npx-cli.js"),
  path.join(nodeDir, "..", "lib", "node_modules", "npm", "bin", "npx-cli.js")
];

const npxCliJs = candidates.find((p) => fs.existsSync(p));

const child = npxCliJs
  ? spawn(process.execPath, [npxCliJs, ...process.argv.slice(2)], {
      stdio: "inherit"
    })
  : process.platform === "win32"
    ? spawn(process.env.ComSpec || "cmd.exe", ["/d", "/s", "/c", "npx", ...process.argv.slice(2)], {
        stdio: "inherit"
      })
    : spawn("npx", process.argv.slice(2), {
        stdio: "inherit"
      });

child.on("exit", (code, signal) => {
  if (signal) {
    process.kill(process.pid, signal);
  } else {
    process.exit(code ?? 0);
  }
});
