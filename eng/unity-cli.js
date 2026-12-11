#!/usr/bin/env node
/**
 * Cross-platform wrapper for the official Unity CLI (`unity`).
 * Prioritizes `UNITY_CLI_PATH`, `PATH`, and standalone `unity self-update` installs
 * (`%LOCALAPPDATA%\Unity\bin\unity.exe`, `~/.unity/bin/unity`, Homebrew) over older
 * Unity Hub bundled binaries so agents always run the newest CLI (1.3.0+).
 */
const { spawn, spawnSync } = require("node:child_process");
const fs = require("node:fs");
const os = require("node:os");
const path = require("node:path");

function resolveUnityCli() {
  if (process.env.UNITY_CLI_PATH && fs.existsSync(process.env.UNITY_CLI_PATH)) {
    return process.env.UNITY_CLI_PATH;
  }

  const probeCmd = process.platform === "win32" ? "where" : "which";
  const probe = spawnSync(probeCmd, ["unity"], { encoding: "utf8" });
  if (probe.status === 0 && probe.stdout) {
    const firstMatch = probe.stdout.split(/\r?\n/).map((s) => s.trim()).find(Boolean);
    if (firstMatch && fs.existsSync(firstMatch)) {
      return firstMatch;
    }
  }

  const home = os.homedir();
  const localAppData = process.env.LOCALAPPDATA || path.join(home, "AppData", "Local");
  const programFiles = process.env.ProgramFiles || "C:\\Program Files";

  const candidates =
    process.platform === "win32"
      ? [
          path.join(localAppData, "Unity", "bin", "unity.exe"),
          path.join(home, ".unity", "bin", "unity.exe"),
          path.join(localAppData, "Unity", "CLI", "bin", "unity.exe"),
          path.join(programFiles, "Unity Hub", "resources", "unity.exe"),
          path.join(localAppData, "Programs", "Unity Hub", "resources", "unity.exe")
        ]
      : process.platform === "darwin"
        ? [
            path.join(home, ".local", "bin", "unity"),
            path.join(home, ".unity", "bin", "unity"),
            "/opt/homebrew/bin/unity",
            "/usr/local/bin/unity",
            "/Applications/Unity Hub.app/Contents/Resources/unity"
          ]
        : [
            path.join(home, ".local", "bin", "unity"),
            path.join(home, ".unity", "bin", "unity"),
            "/usr/local/bin/unity",
            "/usr/bin/unity"
          ];

  for (const candidate of candidates) {
    if (fs.existsSync(candidate)) {
      return candidate;
    }
  }

  console.error(
    "Error: Official Unity CLI ('unity') not found.\n" +
      "Install it via:\n" +
      "  Windows:     irm https://unity.com/install.ps1 | iex\n" +
      "  macOS/Linux: curl -fsSL https://unity.com/install.sh | bash"
  );
  process.exit(1);
}

const binary = resolveUnityCli();
const repoRoot = path.resolve(__dirname, "..");
const unityProjectPath = path.join(repoRoot, "UnityGame");

const env = {
  ...process.env,
  UNITY_PROJECT_PATH: process.env.UNITY_PROJECT_PATH || unityProjectPath
};

const child = spawn(binary, process.argv.slice(2), {
  stdio: "inherit",
  env
});

child.on("exit", (code, signal) => {
  if (signal) {
    process.kill(process.pid, signal);
  } else {
    process.exit(code ?? 0);
  }
});
