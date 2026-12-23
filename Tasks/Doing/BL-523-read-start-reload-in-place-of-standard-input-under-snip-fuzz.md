---
id: BL-523
title: Read start:reload in place of standard input under snip fuzzy -f
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-383]
touches: [Original/Fzf/Snip.Fzf.UnitLibrary/FzfFilterMode.cs, Original/Fzf/Snip.Fzf.UnitTests/FzfFilterModeTests.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-523 — Read start:reload in place of standard input under snip fuzzy -f

## Goal

With `-f`, a `reload` or `reload-sync` bound to `start` gives the candidates in place of standard input, as fzf does.

## Context

Measured on fzf 0.76.0 (Linux, 2026-12-22): `fzf -f x --bind 'start:reload:printf "x1\ny\n"' < file` prints `x1` and exits 0; `snip fuzzy -f x` with the same options reads the file. fzf's `Run` (`src/core.go`) calls `extractReloadOnStart` in both modes, but under `-f` it replaces no placeholder and passes no `FZF_*` variables. `FzfStartReload` in `Snip.Fzf.Finder.UnitLibrary/Execution` finds the command for the finder; `FzfFirstCandidates` in `Snip.Fzf.UnitLibrary` shows how a command is run through the shell. Under `-f` fzf also reads `FZF_DEFAULT_COMMAND` or walks the directory when standard input is a terminal: measure that too. BL-501 decides which commands an MCP call may run.

## Acceptance criteria

- [ ] Tests in `FzfFilterModeTests` pin, against measured fzf output, `-f` with `start:reload`, with two reloads on `start` (the last counts), with `{q}` in the command, and the source when standard input is a terminal.
- [ ] `Measure-CodeQuality.ps1 -Library Snip.Fzf.UnitLibrary` passes every gate.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 80caa3d5 6e1d076c.
