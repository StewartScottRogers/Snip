---
id: BL-956
title: Expand wildcards in snip view's arguments on Windows as bat does
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.UnitLibrary, Original/Bat/Snip.Bat.UnitTests, Conformance/Bat/Snip.Conformance.Bat.IntegrationTests, Shared/ProgramStart, Original/Miller/Snip.Miller.UnitLibrary, Original/Miller/Snip.Miller.UnitTests/WindowsCommandLineTests.cs, Hosts/Api/Snip.Api.UnitTests/SnipClientWildcardTests.cs, Hosts/Mcp/Snip.Mcp.UnitTests/SnipToolCatalogueWildcardTests.cs, Documentation/Product/Upstreams/Bat.md, THIRD-PARTY-NOTICES.txt]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-956 — Expand wildcards in snip view's arguments on Windows as bat does

## Goal

On Windows, `snip view *.txt` from `cmd.exe` or PowerShell prints every file that matches, as bat 0.27.0 does.

## Context

Found by BL-825. `cmd.exe` and PowerShell pass `*.txt` on as it is. Measured on Windows on 2026-12-24 in a folder with a.rs and a.txt: `bat a*? a.txt` prints a.rs, a.txt and a.txt, exit 0; `snip view a*? a.txt` prints a.txt and `'a*?': The filename, directory name, or volume label syntax is incorrect. (os error 123)`, exit 1. `snip data` does this already for mlr (ADR-0399, `MillerWindowsArguments`): only for the snip executable, never for the .NET API or the MCP server. bat may use other rules than mlr (the Rust crate wild; confirm its licence before reading its source), so measure quotes, `[a-z]`, `**`, hidden files, order, options such as `--style=*`, and patterns that match nothing. A port may not reference another (ADR-0004), so shared code goes in `Shared`.

## Acceptance criteria

- [x] A differential test on Windows compares `snip view` with bat for a pattern that matches several files, one that matches none, and a quoted one.
- [x] Unit tests pin that a wildcard given through the .NET API or the MCP server stays a name like any other.
- [x] `Documentation/Product/Upstreams/Bat.md` says what is expanded and when; `dotnet build` is clean, the fast tests are green and `Measure-CodeQuality.ps1` passes for the changed libraries.

## Notes

- `touches` was widened: `WindowsCommandLine` moved from the Miller port to `Shared/ProgramStart`, because two ports need it (ADR-0004); BL-720, which names the whole of `Original/Miller`, changes none of the same files. The API and MCP tests, the licence notices and the documents came with it.
- ADR-0433: the search is bat's, but a match never becomes an option, standard input or the `cache` subcommand, because following bat there lets a file name choose the program that is started.
- Measured on Windows: 113 command lines against bat (six differ, as ADR-0433 and `KnownDifferences.txt` say), and `cmd.exe`, PowerShell and Git Bash, a folder of 20,000 files and a junction that leads back.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: e3551aaa 601b553c 655fc0cc.
- 2026-12-24: Doing -> Done. snip view expands wildcards on Windows as bat does, checked against bat.exe
