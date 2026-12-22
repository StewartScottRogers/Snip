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
completed: 2026-12-18
---
# BL-357 — Add Snip.Fzf.Process: the child process seam, shell choice and FZF_ environment

## Goal

`Original/Fzf/Snip.Fzf.Process.UnitLibrary` exists with `IFzfProcessRunner` (run a shell command with an environment and optional standard input, capture or inherit its streams, cancel it), the shell and quoting rules, and the `FZF_*` variables the finder exports to its children.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002). Add the projects with `.claude/skills/new-project/SKILL.md`. fzf runs `--preview`, `execute`, `reload`, `transform` and `FZF_DEFAULT_COMMAND` through the user's shell: `$SHELL -c` on Unix (default `sh`), `cmd.exe /s /c` on Windows, or the `--with-shell` command (its words split as `FzfShellWords` does); translate `src/proc.go`, `src/proc_unix.go` and `src/proc_windows.go` for this, including how fzf quotes an argument it inserts (Unix single quotes with `'\\''`, Windows `^` escapes: read the source and measure on the pinned binary) and the kill of the child's process group or tree on cancel. Export `FZF_LINES`, `FZF_COLUMNS`, `FZF_TOTAL_COUNT`, `FZF_MATCH_COUNT`, `FZF_SELECT_COUNT`, `FZF_POS`, `FZF_QUERY`, `FZF_PROMPT`, `FZF_ACTION`, `FZF_KEY`, `FZF_PORT` (not set: ADR-0161), `FZF_PREVIEW_LINES`, `FZF_PREVIEW_COLUMNS`, `FZF_DEFAULT_COMMAND` as the 0.76.0 man page lists them (Fzf.md, Environment variables). Provide `ScriptedProcessRunner` for other parts' tests and `SystemProcessRunner` (excluded from coverage with a justification, covered by an Integration test in a `Snip.Fzf.Process.IntegrationTests` project if you add one, or by the pty differential tests).

## Acceptance criteria

- [x] Tests in `Snip.Fzf.Process.UnitTests/Running` pin the shell command line chosen for Linux, macOS and Windows environments (platform injected), a `--with-shell` value, argument quoting for awkward text (quotes, spaces, `$`, newline), and the exact `FZF_*` set for a given state.
- [x] `ScriptedProcessRunner` records commands and returns scripted results, with a test.
- [x] `dotnet build Snip.Fzf.Process.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Process.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Process.UnitLibrary` passes every gate.

## Notes

BCL survey: `System.Diagnostics.Process` / `ProcessStartInfo` (the only way to run a child; it sits behind `IFzfProcessRunner` so units use a scripted runner), `System.Text.Encoding`, `Environment.GetEnvironmentVariable` behind an injected reader. Choosing the shell and the quoting is fzf's own behaviour, hand-built; starting the real process is platform code kept behind the seam and excluded from coverage with a justification, as `ChildProcessRunner` does in the conformance harness.

Measured 2026-12-18 with fzf 0.76.0: the Linux binary in WSL under `script` (a logging `$SHELL` and `--with-shell` recorded argv; `env | grep ^FZF_` from `execute` and `--preview`), and the Windows `fzf.exe` from PowerShell (a logging program named `cmd*`/`pwsh*`/`powershell*`/`NU.exe`/other recorded its command line). Git Bash rewrites `SHELL` for native programs (`SHELL=powershell` reached fzf.exe as a path), so Windows was measured from PowerShell. Findings pinned in the tests: Unix `$SHELL -c`, `sh -c` when unset or empty; `--with-shell` split by go-shellwords (quotes honoured, stops at unquoted `;`, falls back to `$SHELL -c` on a parse error or blank). Windows `cmd` gets `/s/c "command"` raw; `powershell`/`pwsh` get `-NoProfile -Command` (prefix match is case-sensitive: `PWSH` gets `-c`); `--with-shell` is split on whitespace only. Quoting per shell matches `QuoteEntry`/`escapeArg`. The `FZF_*` set is far larger than the task's list (labels, `FZF_IDLE_TIME*`, `FZF_DIRECTION`, `FZF_INPUT_STATE`, `FZF_CURRENT_ITEM`, `FZF_CLICK_*`, `FZF_PREVIEW_TOP/LEFT`, and `LINES`/`COLUMNS` for a preview): all exported as measured. `FZF_DEFAULT_COMMAND` is read, not exported (it reaches children only through the inherited environment); `FZF_PORT`/`FZF_SOCK` are never set (ADR-0161).
`--with-shell` on Unix uses its own go-shellwords translation (`FzfShellWordsParser`) rather than `Snip.Fzf.Options`' `FzfShellWords`, which is internal and does not stop at `;&|<>` or treat `	`/`
`/`(` as go-shellwords does; `FZF_DEFAULT_OPTS` may share that gap (not measured here). Known BCL differences (no process group, kill the tree instead; Windows argv0) are in the library's CLAUDE.md. `SystemProcessRunner` was smoke-run by hand on Windows (cmd, merge stderr, stream, start failure, cancel in ~600 ms, stdin bytes); no IntegrationTests project was added (outside touches): the pty differential tests (BL-384 to BL-387) exercise it.

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 858d0ec4 1fbc5531 a8ff950a.
- 2026-12-18: Doing -> Done. Snip.Fzf.Process exists: shell choice, quoting and FZF_ environment pinned from fzf 0.76.0 on Linux and Windows, scripted and system runners, every gate green
