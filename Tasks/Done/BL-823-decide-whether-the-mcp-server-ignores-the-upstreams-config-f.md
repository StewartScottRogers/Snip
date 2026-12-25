---
id: BL-823
title: Decide whether the MCP server ignores the upstreams' config files and apply it
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Hosts/Mcp/Snip.Mcp.UnitLibrary, Hosts/Mcp/Snip.Mcp.UnitTests, Hosts/Mcp/Snip.Mcp/README.md, Hosts/Mcp/Snip.Mcp.IntegrationTests/McpServerProcess.cs, Hosts/Mcp/Snip.Mcp.IntegrationTests/SnipMcpServerUserSettingsTests.cs, Shared/UserSettings, Snip.slnx, Directory.Build.props, CLAUDE.md, DarkFactory/LaneRules.md, llms.txt, .claude/skills/new-project/SKILL.md, Documentation/Planning/Decisions, Documentation/Product/Upstreams/Bat.md, Documentation/Product/Upstreams/Fzf.md, Original/Bat/Snip.Bat.UnitLibrary/BatAssets.cs, Original/Bat/Snip.Bat.UnitLibrary/BatSystem.cs, Original/Bat/Snip.Bat.UnitLibrary/Snip.Bat.UnitLibrary.csproj, Original/Bat/Snip.Bat.UnitTests/BatCommandConfigFileTests.cs, Original/Bat/Snip.Bat.UnitTests/Cache/CustomAssetsUseTests.cs, Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Input/CsvkitToolEnvironment.cs, Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Snip.Csvkit.Arguments.UnitLibrary.csproj, Original/Csvkit/Snip.Csvkit.UnitLibrary/CsvkitProcessEnvironment.cs, Original/Csvkit/Snip.Csvkit.UnitLibrary/Snip.Csvkit.UnitLibrary.csproj, Original/Eza/Snip.Eza.UnitLibrary/EzaHost.cs, Original/Eza/Snip.Eza.UnitLibrary/Snip.Eza.UnitLibrary.csproj, Original/Fd/Snip.Fd.UnitLibrary/FdCommand.cs, Original/Fd/Snip.Fd.UnitLibrary/FdGlobalIgnoreFiles.cs, Original/Fd/Snip.Fd.UnitLibrary/FdSearch.cs, Original/Fd/Snip.Fd.UnitLibrary/Snip.Fd.UnitLibrary.csproj, Original/Fd/Snip.Fd.UnitTests/FdGlobalIgnoreFilesTests.cs, Original/Fzf/Snip.Fzf.UnitLibrary/FzfCommand.cs, Original/Fzf/Snip.Fzf.UnitLibrary/FzfFinderSystem.cs, Original/Fzf/Snip.Fzf.UnitLibrary/Snip.Fzf.UnitLibrary.csproj, Original/Gdu/Snip.Gdu.Options.UnitLibrary/GduConfigLoader.cs, Original/Gdu/Snip.Gdu.Options.UnitLibrary/Snip.Gdu.Options.UnitLibrary.csproj, Original/Gdu/Snip.Gdu.Options.UnitTests/GduConfigLoaderTests.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduEnvironment.cs, Original/Gdu/Snip.Gdu.UnitLibrary/Snip.Gdu.UnitLibrary.csproj, Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Modules/JqModuleLinker.cs, Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Snip.Jq.Evaluator.UnitLibrary.csproj, Original/Jq/Snip.Jq.Evaluator.UnitTests/Modules/JqModuleLinkerTests.cs, Original/Jq/Snip.Jq.UnitLibrary/JqSystem.cs, Original/Jq/Snip.Jq.UnitLibrary/Snip.Jq.UnitLibrary.csproj, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerRcLoader.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/Snip.Miller.Options.UnitLibrary.csproj, Original/Miller/Snip.Miller.Options.UnitTests/MillerRcLoaderTests.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerCommand.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRun.cs, Original/Miller/Snip.Miller.UnitLibrary/Snip.Miller.UnitLibrary.csproj, Original/Ripgrep/Snip.Ripgrep.UnitLibrary/RipgrepEnvironment.cs, Original/Ripgrep/Snip.Ripgrep.UnitLibrary/Snip.Ripgrep.UnitLibrary.csproj]
requirement: none
created: 2026-12-23
completed: 2026-12-25
---
# BL-823 — Decide whether the MCP server ignores the upstreams' config files and apply it

## Goal

It is decided, and true of the code, whether a call through the MCP server takes options from the upstreams' config files and option variables.

## Context

Found by BL-647. Measured in a Linux container on 2026-12-23: a config file for every user (/etc/bat/config) or the user's own changes what `snip_view` returns. With `--paging=always` in it every call ends with exit 2 (the gate refuses the pager, nothing starts), with `--bogus` every call ends with exit 2, and with `--decorations=always --style=numbers` every result gains line numbers. An agent cannot see why, and has to pass `--no-config` itself. For ignoring them: a call then means the same on every computer, and a file another user can write does not steer an agent's tools. Against: ADR-0002 (upstream-exact options), and a user may want their settings there. The same holds for ripgrep's RIPGREP_CONFIG_PATH, fzf's FZF_DEFAULT_OPTS, gdu's gdu.yaml and Miller's .mlrrc. Hosts/Mcp/Snip.Mcp/README.md says that config files cannot make a call act (ADR-0213); that stays true either way.

## Acceptance criteria

- [x] An ADR records the decision, for all the upstreams that read a config file or an option variable, and why.
- [x] Hosts/Mcp/Snip.Mcp/README.md says whether a call reads them.
- [x] If they are ignored, unit tests pin that `snip_view` returns the same with and without a config file; if not, that a refused call names what refused it.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Notes

- Decided in ADR-0440: a call reads none of them; the console and the .NET API do, as before.
- `touches` widened: files have fixed places, so nothing in the host alone can hide them, and each port asks one new shared gate
  (`Shared/UserSettings`). In the ports it is a line or two and a project reference. BL-820 has `Original/Jq/Snip.Jq.Evaluator.UnitLibrary`
  in its `touches` and also changes `JqSystem.cs`: this task changes one condition in `JqModuleLinker.cs` and one line in `JqSystem.cs`.
- Measured with every source set to a hostile value, in process and through the built server on Windows, and with real `/etc/bat/config`
  and `/etc/gdu.yaml` in a Linux container (a changing, a failing and a pager option, broken YAML, a named pipe): answers are those without them.
- fzf's `FZF_DEFAULT_COMMAND` was never reached through the server, whose calls always have a text as standard input.
- An unknown `TZ` still fails a `snip_data` call: the time zone is not a setting of the upstream (ADR-0440).

## Log

- 2026-12-23: Created.
- 2026-12-25: Backlog -> Doing. Criteria at claim: 50c1034b 25a0ecdf e8c69e0e 8374a2f7.
- 2026-12-25: Doing -> Done. A call through the MCP server takes its options from its arguments alone (ADR-0440).
