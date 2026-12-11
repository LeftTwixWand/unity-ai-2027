# Unity AI 2027 — Autonomous Agent Game Dev Template

A zero-friction, fork-and-build starter repository engineered for **autonomous AI coding agents** (Claude Code, Cursor, VS Code Copilot, Codex, Antigravity, Windsurf) building **Unity 6** games backed by **.NET Aspire 17**.

Fork this repo, open it in your AI coding agent, and start prompting game features immediately — scene control, live C# evaluation, unfocused Play-mode frame verification, distributed backend telemetry, and semantic call-graph indexing are all pre-wired out of the box.

---

## What's Inside

| Layer | Official Tooling | Purpose |
|---|---|---|
| **Game Engine** | **Unity 6 (`6000.2.8f1`) URP** + `com.unity.pipeline` (`1.1.0`) + `com.unity.cinemachine` (`3.1.8`) | Clean Universal 3D (URP) project (`UnityGame/`) scaffolded with Unity CLI `1.3.0` (`runInBackground: 1`, URP v10, Force-Text YAML, Git LFS). |
| **Unity MCP & CLI** | **Official Unity CLI `1.3.0` (`unity mcp --cli-tools`)** | Replaces legacy community WebSocket relays with Unity's official Rust stdio MCP server (exposing both offline CLI tools and live Editor Pipeline tools) + direct `unity command` / `eval` / `recompile` / `test` automation. |
| **Orchestration & Telemetry** | **.NET 11 + Aspire 17 (`aspire agent mcp`)** | Launches `UnityAi.GameBackend` + the Unity Editor (`AddUnity`) on `.NET 11` with `GAME_BACKEND_URL` auto-injected and live OpenTelemetry logs/traces exposed via MCP. |
| **Semantic Code Graph** | **CodeGraph MCP (`@colbymchenry/codegraph`)** | Full symbol/caller/impact graph across **both** `.NET` backend services and `UnityGame/Assets/**/*.cs`, **automatically refreshed on every `dotnet build`** via `Directory.Build.props` & `Directory.Build.targets`. |
| **Live Docs MCP** | **Microsoft Learn MCP + Context7 MCP** | Up-to-date official documentation lookup for .NET, Aspire, C#, and libraries. |
| **Embedded Agent Skills** | `.agents/`, `.claude/`, `.cursor/`, `.github/`, `CLAUDE.md`, `AGENTS.md` | All **37 official Unity CLI `1.3.0` skills** (`unity-cli`, `unity-pipeline`, `create-ui`, `light-scene`, `urp-postprocessing`, etc.), Aspire skills marketplace config, and strict Play-mode verification loops. |
| **GitHub Actions CI** | **`.github/workflows/ci.yml`** (`Unity-Technologies/setup-unity-cli@v1`) | Zero-secret `.NET 11` build + `unity projects verify` + `unity vcs doctor` on every fork/PR, plus full headless Unity test & Linux64 player builds when Unity service-account/license secrets are added. |

---

## Architecture

```text
unity-ai-2027/
├── UnityGame/                                   # Unity 6 (URP) Project
│   ├── Assets/
│   │   ├── Scenes/SampleScene.unity
│   │   └── Scripts/
│   │       ├── Backend/AspireBackendClient.cs   # Reads GAME_BACKEND_URL injected by Aspire
│   │       └── Editor/AgentPipelineCommands.cs  # Custom [CliCommand] tools exposed to Unity CLI & MCP
│   ├── Packages/manifest.json                   # Includes official com.unity.pipeline
│   └── ProjectSettings/
├── src/
│   ├── UnityAi.AppHost/                         # .NET Aspire 17 AppHost (AddDotnetProject + AddUnity)
│   ├── UnityAi.GameBackend/                     # ASP.NET Core Game API (/api/status, /api/entities, /health)
│   └── UnityAi.ServiceDefaults/                 # OpenTelemetry, Resilience, HealthChecks, ServiceDiscovery
├── eng/
│   ├── unity-cli.js                             # Cross-platform Unity CLI resolver (PATH + Unity Hub fallback)
│   └── npx-mcp.js                               # Cross-platform npx launcher for Windows/macOS/Linux MCP
├── Directory.Build.props                        # CodeGraph MSBuild settings + strict .NET 11 defaults
├── Directory.Build.targets                      # RefreshCodeGraph target (auto-indexes src/ + UnityGame/Assets/)
├── global.json                                  # Pins .NET 11 SDK (11.0.100+ rollForward)
├── .github/workflows/ci.yml                     # Official Unity CLI + .NET 11 GitHub Actions CI pipeline
├── .mcp.json                                    # Claude Code / CLI MCP configuration
├── .cursor/mcp.json                             # Cursor MCP configuration
├── .vscode/mcp.json                             # VS Code / GitHub Copilot MCP configuration
├── CLAUDE.md / AGENTS.md                        # Autonomous agent workflow & Play-mode verification rules
└── UnityAi.slnx                                 # .NET Solution
```

---

## Prerequisites

1. **Unity 6 Editor (`6000.2+`) & Official Unity CLI** (bundled with Unity Hub `3.22+` or standalone):
   ```powershell
   # Windows
   irm https://unity.com/install.ps1 | iex

   # macOS / Linux
   curl -fsSL https://unity.com/install.sh | bash
   ```
   Sign in and confirm an active license (Personal, Pro, or Enterprise):
   ```bash
   node eng/unity-cli.js auth status
   node eng/unity-cli.js license list
   ```
2. **.NET 11 SDK** & **Aspire CLI (`17.0+`)**:
   ```powershell
   # Windows
   irm https://aspire.dev/install.ps1 | iex

   # macOS / Linux
   curl -sSL https://aspire.dev/install.sh | bash
   ```
3. **Node.js 20+** (for `npx` CodeGraph MCP and cross-platform CLI wrappers) & **Git LFS** (`git lfs install`).

---

## Quick Start (Fork & Build with Agents)

### 1. Clone your fork & install any missing Unity Editor version
```bash
git clone https://github.com/<your-username>/unity-ai-2027.git
cd unity-ai-2027

# Optional: automatically ensures the exact Editor version from ProjectVersion.txt is installed
node eng/unity-cli.js projects require ./UnityGame
```

### 2. Build the backend & initialize the CodeGraph index
```bash
dotnet build UnityAi.slnx
```
> Building the solution compiles `UnityAi.AppHost` and `UnityAi.GameBackend` **and** triggers the `RefreshCodeGraph` MSBuild target in `Directory.Build.targets`, indexing all C# symbols across `src/` and `UnityGame/Assets/`.

### 3. Run the full stack via Aspire
```bash
aspire run
```
Aspire launches:
- **`game-backend`** — ASP.NET Core service with OpenTelemetry & health checks.
- **`unity-game`** — Opens `UnityGame` in the matching Unity Editor with `GAME_BACKEND_URL` and `UNITY_PROJECT_PATH` injected automatically. *(Set `Unity__AutoStart=false` if you prefer starting Unity manually from the Aspire Dashboard or `node eng/unity-cli.js open ./UnityGame`.)*

### 4. Open your AI Coding Agent
Open the `unity-ai-2027` root folder in **Claude Code**, **Cursor**, **VS Code**, **Codex**, or **Antigravity**. All MCP servers (`unity`, `aspire`, `codegraph`, `microsoft-learn`, `context7`) and agent skills load automatically.

Try asking your agent:
- *"Use CodeGraph to inspect the repository architecture, then create a third-person player controller in Unity, spawn a floor and obstacles in `SampleScene` using the live Unity Editor, sync player position to `UnityAi.GameBackend`, and verify frames advance in Play mode and telemetry arrives in Aspire."*

---

## Customizing Agent Tools (`[CliCommand]`)

Any static method in `UnityGame/Assets/Scripts/Editor/` decorated with `[CliCommand]` (from `com.unity.pipeline`) automatically becomes a first-class tool in both `unity command` and `unity mcp` after `unity recompile`:

```csharp
using Unity.Pipeline.Commands;
using UnityEngine;

public static class LevelGenCommands
{
    [CliCommand("generate_arena", "Procedurally generate a test arena in the active scene")]
    public static string GenerateArena([CliArg("size", "Arena width/depth")] int size = 20)
    {
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "ArenaFloor";
        floor.transform.localScale = new Vector3(size / 10f, 1f, size / 10f);
        return $"Generated {size}x{size} arena.";
    }
}
```

Test it from terminal or agent:
```bash
node eng/unity-cli.js recompile --project-path ./UnityGame
node eng/unity-cli.js command generate_arena --project-path ./UnityGame -- --size 40
```

---

## GitHub Actions CI (`.github/workflows/ci.yml`)

Unity officially supports GitHub Actions via **`Unity-Technologies/setup-unity-cli@v1`** and **`unity ci init`**. The included workflow runs two stages:

1. **Zero-Secret Verification (runs automatically on every fork, push, and PR):**
   - Installs the **.NET 11 SDK** (`global.json`) and compiles `UnityAi.slnx` in `Release` mode with warnings-as-errors.
   - Installs the official `unity` CLI and runs `unity projects verify ./UnityGame` (missing/orphan `.meta` files, duplicate GUIDs, conflict markers, manifest validity) and `unity vcs doctor ./UnityGame` (Force-Text YAML, Git LFS rules, `.gitignore`, UPM lockfile).
2. **Full Headless Unity Test & `StandaloneLinux64` Build (auto-activates when secrets are set):**
   Add the following in **GitHub Settings → Secrets and variables → Actions** to enable full Editor test runs (`unity test`) and player builds (`unity build`) with `Library/` caching (`unity cache key`) and seat return (`unity license return`):
   - `UNITY_SERVICE_ACCOUNT_ID` & `UNITY_SERVICE_ACCOUNT_SECRET` *(from Unity Cloud → Administration → Service accounts)*
   - `UNITY_LICENSE_SERIAL` *(Unity Pro/Enterprise serial)* **or** repository variable `UNITY_LICENSE_SERVER` *(floating license server URL; note Unity's licensing backend does not allow unattended Unity Personal activation via service accounts in headless CI)*.

To regenerate or shard tests across parallel CI runners later:
```bash
node eng/unity-cli.js ci init --project-path ./UnityGame --provider github --shards 4 --dry-run
```

---

## License

MIT
