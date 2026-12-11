#!/usr/bin/env node
/**
 * Serialized CodeGraph refresh runner for parallel MSBuild (`dotnet build`).
 * Uses an atomic directory lock (with live PID check so stale locks clear instantly)
 * and skips duplicate syncs across sibling MSBuild projects in the same build.
 */
const { spawnSync } = require("node:child_process");
const fs = require("node:fs");
const path = require("node:path");

const repoRoot = path.resolve(process.argv[2] || path.join(__dirname, ".."));
const indexDir = path.join(repoRoot, ".codegraph");
const dbPath = path.join(indexDir, "codegraph.db");
const stampPath = path.join(indexDir, "msbuild-refresh.stamp");
const lockDir = path.join(repoRoot, ".codegraph.msbuild.lock");
const pidFile = path.join(lockDir, "pid");
const invokedAtMs = Date.now();

function sleepSync(ms) {
  Atomics.wait(new Int32Array(new SharedArrayBuffer(4)), 0, 0, ms);
}

function isProcessAlive(pid) {
  if (!Number.isInteger(pid) || pid <= 0) {
    return false;
  }
  try {
    process.kill(pid, 0);
    return true;
  } catch (err) {
    return err && err.code === "EPERM";
  }
}

function acquireLock(timeoutMs = 30000) {
  const deadline = Date.now() + timeoutMs;
  while (Date.now() < deadline) {
    try {
      fs.mkdirSync(lockDir);
      fs.writeFileSync(pidFile, String(process.pid));
      return true;
    } catch (err) {
      if (err && err.code === "EEXIST") {
        try {
          if (fs.existsSync(pidFile)) {
            const ownerPid = Number(fs.readFileSync(pidFile, "utf8").trim());
            if (!isProcessAlive(ownerPid)) {
              fs.rmSync(lockDir, { recursive: true, force: true });
              continue;
            }
          } else {
            const stat = fs.statSync(lockDir);
            if (Date.now() - stat.mtimeMs > 5000) {
              fs.rmSync(lockDir, { recursive: true, force: true });
              continue;
            }
          }
        } catch {
          // Lock was just released
        }
        sleepSync(150);
        continue;
      }
      return false;
    }
  }
  return false;
}

function releaseLock() {
  try {
    fs.rmSync(lockDir, { recursive: true, force: true });
  } catch {
    // Ignore cleanup race
  }
}

if (!acquireLock()) {
  process.exit(0);
}

try {
  if (fs.existsSync(stampPath)) {
    const stampStat = fs.statSync(stampPath);
    if (stampStat.mtimeMs >= invokedAtMs - 2000) {
      process.exit(0);
    }
  }

  const npxWrapper = path.join(__dirname, "npx-mcp.js");
  const subArgs = fs.existsSync(dbPath)
    ? ["-y", "@colbymchenry/codegraph@latest", "sync", "--quiet", repoRoot]
    : ["-y", "@colbymchenry/codegraph@latest", "init", repoRoot];

  const res = spawnSync(process.execPath, [npxWrapper, ...subArgs], {
    cwd: repoRoot,
    stdio: "inherit"
  });

  if (res.status === 0) {
    fs.mkdirSync(indexDir, { recursive: true });
    fs.writeFileSync(stampPath, new Date().toISOString() + "\n");
  }

  process.exit(res.status ?? 0);
} finally {
  releaseLock();
}
