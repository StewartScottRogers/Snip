---
id: BL-523
title: Read start:reload in place of standard input under snip fuzzy -f
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-383]
touches: [Original/Fzf/Snip.Fzf.UnitLibrary, Original/Fzf/Snip.Fzf.UnitTests/FzfFilterModeTests.cs, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Execution/FzfStartReload.cs, CommandLine/Composition/Snip.Composition.UnitTests/AllWithoutSideEffectsTests.cs, Conformance/Fzf/Snip.Conformance.Fzf.IntegrationTests/FzfDifferentialTests.cs, Conformance/Fzf/Snip.Conformance.Fzf.IntegrationTests/Interactive/FzfFilterAtTerminalTests.cs, Documentation/Product/Upstreams/Fzf.md]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-523 — Read start:reload in place of standard input under snip fuzzy -f

## Goal

With `-f`, a `reload` or `reload-sync` bound to `start` gives the candidates in place of standard input, as fzf does.

## Context

Measured on fzf 0.76.0 (Linux, 2026-12-22): `fzf -f x --bind 'start:reload:printf "x1\ny\n"' < file` prints `x1` and exits 0; `snip fuzzy -f x` with the same options reads the file. fzf's `Run` (`src/core.go`) calls `extractReloadOnStart` in both modes, but under `-f` it replaces no placeholder and passes no `FZF_*` variables. `FzfStartReload` in `Snip.Fzf.Finder.UnitLibrary/Execution` finds the command for the finder; `FzfFirstCandidates` in `Snip.Fzf.UnitLibrary` shows how a command is run through the shell. Under `-f` fzf also reads `FZF_DEFAULT_COMMAND` or walks the directory when standard input is a terminal: measure that too. BL-501 decides which commands an MCP call may run.

## Acceptance criteria

- [x] Tests in `FzfFilterModeTests` pin, against measured fzf output, `-f` with `start:reload`, with two reloads on `start` (the last counts), with `{q}` in the command, and the source when standard input is a terminal.
- [x] `Measure-CodeQuality.ps1 -Library Snip.Fzf.UnitLibrary` passes every gate.

## Notes

- `FzfFilterCandidates` reads what `-f` filters: the last `reload` or `reload-sync` on `start`, else standard input, at a terminal
  `FZF_DEFAULT_COMMAND` or the directory walker. The command goes to the shell as written, through `IFzfProcessRunner`, so
  `SideEffectGate` is asked before it starts. BL-501 (ADR-0213) had decided that an MCP call may not run it; two cases of
  `AllWithoutSideEffectsTests` run it under the refusing gate with the real runner: exit 2, and nothing ran.
- Widened `touches`: `FzfStartReload` became public to be shared with the finder; the shell choice and the walker's creation moved to
  `FzfFinderSystem`, used by both modes; differential and MCP tests; `Fzf.md`. No other task in Doing named them.
- Measured on 2026-12-23, fzf 0.76.0 and `snip fuzzy` giving the same output, exit code and standard error: 58 cases on Linux (11 with a
  terminal as standard input), 26 on Windows (`cmd`, `powershell`, an MSYS `bash`). On Linux SIGINT and SIGTERM leave the command running
  under both (exit 130 and 143). Not compared: macOS, a terminal as standard input on Windows, and Ctrl-C on Windows.
- Difference left: under `--no-sort` fzf prints each match as it is read, snip at the end of the input (BL-749).
- No ADR: every behaviour is fzf's own.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 80caa3d5 6e1d076c.
- 2026-12-23: Doing -> Done. snip fuzzy -f reads start:reload, FZF_DEFAULT_COMMAND and the directory walker where fzf does.
