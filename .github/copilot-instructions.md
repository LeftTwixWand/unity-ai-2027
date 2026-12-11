Follow the instructions in [CLAUDE.md](../../CLAUDE.md) when working in this repository.

Key tools configured for this workspace (`.vscode/mcp.json` / `.mcp.json`):
- **`unity` MCP** (`unity mcp` + `com.unity.pipeline`): Drive the live Unity Editor, run `[CliCommand]` tools, evaluate C#, recompile scripts, and verify Play mode.
- **`aspire` MCP** (`aspire agent mcp`): Inspect running `.NET Aspire` resources (`game-backend`, `unity-game`), logs, distributed traces, and health checks.
- **`codegraph` MCP** (`@colbymchenry/codegraph`): Query semantic symbol graphs across both `src/` and `UnityGame/Assets/` (automatically refreshed on `dotnet build`).
