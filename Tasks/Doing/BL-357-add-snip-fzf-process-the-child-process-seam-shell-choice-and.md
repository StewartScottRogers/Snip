---
id: BL-357
title: Add Snip.Fzf.Process: the child process seam, shell choice and FZF_ environment
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Snip.slnx, Original/Fzf/Snip.Fzf.Process.UnitLibrary/Snip.Fzf.Process.UnitLibrary.csproj, Original/Fzf/Snip.Fzf.Process.UnitLibrary/CLAUDE.md, Original/Fzf/Snip.Fzf.Process.UnitLibrary/Running, Original/Fzf/Snip.Fzf.Process.UnitTests/Snip.Fzf.Process.UnitTests.csproj, Original/Fzf/Snip.Fzf.Process.UnitTests/Running]
requirement: none
created: 2026-12-18
completed:
---
# BL-357 — Add Snip.Fzf.Process: the child process seam, shell choice and FZF_ environment

## Goal

`Original/Fzf/Snip.Fzf.Process.UnitLibrary` exists with `IFzfProcessRunner` (run a shell command with an environment and optional standard input, capture or inherit its streams, cancel it), the shell and quoting rules, and the `FZF_*` variables the finder exports to its children.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002). Add the projects with `.claude/skills/new-project/SKILL.md`. fzf runs `--preview`, `execute`, `reload`, `transform` and `FZF_DEFAULT_COMMAND` through the user's shell: `$SHELL -c` on Unix (default `sh`), `cmd.exe /s /c` on Windows, or the `--with-shell` command (its words split as `FzfShellWords` does); translate `src/proc.go`, `src/proc_unix.go` and `src/proc_windows.go` for this, including how fzf quotes an argument it inserts (Unix single quotes with `'\\''`, Windows `^` escapes: read the source and measure on the pinned binary) and the kill of the child's process group or tree on cancel. Export `FZF_LINES`, `FZF_COLUMNS`, `FZF_TOTAL_COUNT`, `FZF_MATCH_COUNT`, `FZF_SELECT_COUNT`, `FZF_POS`, `FZF_QUERY`, `FZF_PROMPT`, `FZF_ACTION`, `FZF_KEY`, `FZF_PORT` (not set: ADR-0161), `FZF_PREVIEW_LINES`, `FZF_PREVIEW_COLUMNS`, `FZF_DEFAULT_COMMAND` as the 0.76.0 man page lists them (Fzf.md, Environment variables). Provide `ScriptedProcessRunner` for other parts' tests and `SystemProcessRunner` (excluded from coverage with a justification, covered by an Integration test in a `Snip.Fzf.Process.IntegrationTests` project if you add one, or by the pty differential tests).

## Acceptance criteria

- [ ] Tests in `Snip.Fzf.Process.UnitTests/Running` pin the shell command line chosen for Linux, macOS and Windows environments (platform injected), a `--with-shell` value, argument quoting for awkward text (quotes, spaces, `$`, newline), and the exact `FZF_*` set for a given state.
- [ ] `ScriptedProcessRunner` records commands and returns scripted results, with a test.
- [ ] `dotnet build Snip.Fzf.Process.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Process.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Process.UnitLibrary` passes every gate.

## Notes

BCL survey: `System.Diagnostics.Process` / `ProcessStartInfo` (the only way to run a child; it sits behind `IFzfProcessRunner` so units use a scripted runner), `System.Text.Encoding`, `Environment.GetEnvironmentVariable` behind an injected reader. Choosing the shell and the quoting is fzf's own behaviour, hand-built; starting the real process is platform code kept behind the seam and excluded from coverage with a justification, as `ChildProcessRunner` does in the conformance harness.

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 858d0ec4 1fbc5531 a8ff950a.
