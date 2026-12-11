# Autonomous AI Agent Instructions (`unity-ai-2027`)

This repository is an autonomous AI game-development template combining **Unity 6 (URP)**, the **Official Unity CLI & Pipeline MCP** (`com.unity.pipeline`), **.NET 11 + Aspire 17** (`aspire agent mcp`), **CodeGraph MCP** (auto-refreshed on every `.NET` build), and **GitHub Actions CI** (`.github/workflows/ci.yml`).

## Repository Layout

- `UnityGame/` — Unity 6 (`6000.2.8f1`) Universal 3D (URP) project created with **Unity CLI `1.3.0`** default scaffolding (`com.unity.pipeline` `1.1.0`, `com.unity.cinemachine` `3.1.8`, `runInBackground: 1`, URP material version 10).
  - `Assets/Scripts/Backend/AspireBackendClient.cs` — Runtime client that reads `GAME_BACKEND_URL` injected by Aspire.
  - `Assets/Scripts/Editor/AgentPipelineCommands.cs` — Custom `[CliCommand]` tools (`agent_project_summary`, `agent_spawn_primitive`) exposed automatically to `unity command` and `unity mcp`.
- `src/UnityAi.AppHost/` — .NET Aspire 17 orchestrator (`AddDotnetProject` + `AddUnity` hosting integration).
- `src/UnityAi.GameBackend/` — ASP.NET Core minimal API + OpenTelemetry + HealthChecks game backend (`/api/status`, `/api/entities`, `/health`).
- `src/UnityAi.ServiceDefaults/` — Aspire OpenTelemetry, service discovery, resilience, and health-check defaults.
- `Directory.Build.props`, `Directory.Build.targets` & `global.json` — Central `.NET 11` (`net11.0`) MSBuild configuration + automatic `RefreshCodeGraph` target that initializes/syncs `.codegraph` across both `src/` and `UnityGame/Assets/**/*.cs` on every `dotnet build`.
- `.github/workflows/ci.yml` — GitHub Actions CI building `.NET 11`, running `unity projects verify` & `unity vcs doctor`, and running headless `unity test` + `unity build` via `Unity-Technologies/setup-unity-cli@v1` when Unity CI secrets are present.
- `eng/unity-cli.js` & `eng/npx-mcp.js` — Cross-platform Node wrappers resolving `unity` (PATH or Unity Hub bundle) and `npx` across Windows, macOS, and Linux.
- `.mcp.json`, `.cursor/mcp.json`, `.vscode/mcp.json` — Pre-wired MCP servers (`unity` with `--cli-tools`, `aspire`, `codegraph`, `microsoft-learn`, `context7`).
- `.agents/skills/`, `.claude/skills/`, `.cursor/skills/`, `.github/skills/` — All **37 official Unity CLI `1.3.0` skills** (`unity-cli`, `unity-pipeline`, `new-unity-project`, `create-ui`, `light-scene`, `urp-postprocessing`, `build-multiplayer-game`, `initialize-ai-navigation`, `unity-package-management`, etc.).

## Core Build & Run Commands

```bash
# Build .NET Aspire AppHost + GameBackend AND automatically refresh the CodeGraph index
dotnet build UnityAi.slnx

# Start the full stack (GameBackend + Unity Editor with GAME_BACKEND_URL injected)
aspire run

# Start Aspire in the background (non-blocking for autonomous agent sessions)
aspire start

# Start only backend services without auto-launching the Unity Editor GUI
Unity__AutoStart=false aspire run

# Run official Unity CLI (directly or via wrapper if `unity` is not on PATH)
node eng/unity-cli.js status --format json
node eng/unity-cli.js open ./UnityGame
```

## Autonomous Agent Rules & Workflows

### 1. Code Intelligence First (`codegraph`)
- Before modifying unfamiliar C# scripts across `UnityGame/Assets` or `src/`, query the **CodeGraph MCP** (`codegraph_explore`, `codegraph_node`, callers/callees/impact) instead of blind text grepping.
- Every local `dotnet build` automatically runs `codegraph init` (first build) or `codegraph sync --quiet` (subsequent builds) whenever `.cs` files in `src/` or `UnityGame/Assets/` change. Pass `-p:CodeGraphRefresh=false` only if you intentionally want to skip indexing.

### 2. Driving Unity Live (`unity` CLI & Official Unity MCP)
- **Never hand-edit `.unity`, `.prefab`, or `.asset` YAML files while a Unity Editor is open or can be opened.** Always check `node eng/unity-cli.js status --format json` (or use `mcp__unity__*` tools) and mutate scenes/prefabs live via the Pipeline server.
- **Prefer direct CLI calls when shell access is available** (`node eng/unity-cli.js command ...`, `recompile`, `test`) for maximum speed and minimal token overhead; use the **`unity` MCP server** whenever structured MCP tool discovery or view capture (`capture_game_view`, `capture_scene_view`) is preferred.
- **After creating or editing Unity C# scripts**, compile and check errors immediately:
  ```bash
  node eng/unity-cli.js recompile --project-path ./UnityGame --format json
  ```
- **Recovering from Safe Mode**: If a C# compile error puts Unity into Safe Mode (`com.unity.pipeline` disabled), detect it with `node eng/unity-cli.js pipeline list --format json`, inspect `UnityGame/Logs/Editor.log` for `error CS`, fix the `.cs` file, and relaunch Unity.

### 3. Unfocused Play-Mode Verification Loop (CRITICAL)
An unfocused Unity Editor throttles `EditorApplication.update` and pauses the player loop by default, which can freeze Play mode at frame 1 while screenshots still look valid. Always follow this exact verification sequence:
1. Enable unfocused Editor ticking & background execution:
   ```bash
   node eng/unity-cli.js command set_autotick --project-path ./UnityGame
   node eng/unity-cli.js command editor_set_run_in_background --project-path ./UnityGame
   ```
2. Enter Play mode and wait for Pipeline reconnect after domain reload:
   ```bash
   node eng/unity-cli.js command editor_play --project-path ./UnityGame
   node eng/unity-cli.js status --until-ready --project-path ./UnityGame --format json
   ```
3. Prove frames are genuinely advancing (`Time.frameCount` changed):
   ```bash
   node eng/unity-cli.js command wait_for --project-path ./UnityGame -- --condition "{\"member\":\"UnityEngine.Time.frameCount\",\"op\":\"changed\"}" --timeout_s 10
   ```
4. Capture Game/Scene view, read console logs, and test gameplay/backend calls.
5. Exit Play mode when done:
   ```bash
   node eng/unity-cli.js command editor_stop --project-path ./UnityGame
   ```

### 4. Extending Unity Tools for Agents (`[CliCommand]`)
When building game systems (procedural level generators, save-state loaders, combat simulators, asset importers), expose deterministic Editor actions in `UnityGame/Assets/Scripts/Editor/` using `[CliCommand]` and `[CliArg]` (`using Unity.Pipeline.Commands;`). After `unity recompile`, your new command is immediately callable via `unity command <name>` and surfaced through `unity mcp`.

### 5. Aspire Runtime Observability (`aspire` MCP)
- Whenever `aspire run` or `aspire start` is active, use the **Aspire MCP** tools (`list_resources`, `list_console_logs`, `list_structured_logs`, `list_traces`, `execute_resource_command`) to verify:
  - `game-backend` is `Running` and healthy (`/health`).
  - `unity-game` has `GAME_BACKEND_URL` and `UNITY_PROJECT_PATH` injected.
  - Distributed traces and structured logs show zero unhandled exceptions across Unity -> Backend HTTP/WebSocket traffic.

### 6. Unity-Aware Version Control
- Asset serialization is locked to **Force Text** and `.gitattributes` configures Git LFS + LF line endings for Unity YAML assets.
- Audit repository health anytime with:
  ```bash
  node eng/unity-cli.js vcs doctor ./UnityGame --format json
  ```
