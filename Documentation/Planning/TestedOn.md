# What a release was tested on

Point 4 of ohreallymedia's `Standards/Compatibility.md`. A release's tag holds this file as it then was, so keep it true
before each numbered release: change a line only for something that was run.

| Part | Tested on | How |
|---|---|---|
| `snip-mcp` | MCP over standard input and output, on GitHub's latest Ubuntu, Windows and macOS runners | `ci.yml`, `integration.yml` |
| Hooks in `.claude/` | Claude Code 2.1.358 on Windows (2027-01-01), in everyday sessions | by use |
| Hooks' fault handling | PowerShell on GitHub's latest Ubuntu, Windows and macOS runners | `hook-tests.yml` |

Not tested: the hooks inside Claude Code on Linux or macOS, and a daily real start against the newest Claude Code
(point 6; left out until AgentJig.Claude's test kit covers it, BL-1057).
