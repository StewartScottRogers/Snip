---
id: BL-361
title: Read fzf's candidates from FZF_DEFAULT_COMMAND and reload commands in Snip.Fzf.Source
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-359, BL-357]
touches: [Original/Fzf/Snip.Fzf.Source.UnitLibrary/Commands, Original/Fzf/Snip.Fzf.Source.UnitTests/Commands, Original/Fzf/Snip.Fzf.Source.UnitLibrary/Snip.Fzf.Source.UnitLibrary.csproj, Original/Fzf/Snip.Fzf.Source.UnitLibrary/CLAUDE.md]
requirement: none
created: 2026-12-18
completed: 2026-12-21
---
# BL-361 — Read fzf's candidates from FZF_DEFAULT_COMMAND and reload commands in Snip.Fzf.Source

## Goal

`FzfCommandSource` runs a shell command through `IFzfProcessRunner` and streams its standard output as candidates, for `FZF_DEFAULT_COMMAND`, `reload` and `reload-sync`, with fzf's replace, keep and cancel rules.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002). Translate the reload handling of `src/core.go` and `src/terminal.go` over BL-357's runner seam: the old items stay until the first new item arrives (`reload`) or until the command ends (`reload-sync`), a new reload cancels the running one, a command failing leaves what it printed, `FZF_DEFAULT_COMMAND` is used only when standard input is a terminal (the wiring task decides that; this task takes a command), its standard error goes to the terminal, and `--read0`, `--sync` apply. Reuse `FzfStreamSource` (BL-359) for reading its output.

## Acceptance criteria

- [x] Tests in `Snip.Fzf.Source.UnitTests/Commands` using `ScriptedProcessRunner` pin: items from a command, `reload` keeping old items until the first new one, `reload-sync` replacing at the end, a second reload cancelling the first, a failing command, and `--read0` output.
- [x] `dotnet build Snip.Fzf.Source.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Source.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Source.UnitLibrary` passes every gate.

## Notes

BCL survey: `System.IO.Stream`, `System.IO.Pipelines` is not needed, `System.Threading.Channels` for chunks, `System.Text.Encoding.UTF8`; the stream is injected so units use `MemoryStream`.

- Interface for BL-374 and BL-381: `FzfCommandSource(IFzfProcessRunner, FzfShell, FzfReadSettings, TimeProvider)` with
  `Start`, `Reload` and `ReloadSync` taking an `FzfSourceCommand` (text, environment, temporary files to dispose), one
  long `RunAsync`, and `Updates`, a channel of `FzfCandidateUpdate` (chunks, `ReplacesItems`, `EndsCommand`,
  `FailedCommand`). Its rules and the measurements are in the project's `CLAUDE.md`, "Commands".
- The Context says the command's standard error goes to the terminal. fzf 0.76.0 sends it to the null device (measured
  2026-12-21 with `readlink /proc/self/fd/2` as the command; `readFromCommand` never sets `Stderr`), so it is discarded
  here (ADR-0002: the pinned binary decides).
- `--sync` holds only the first command: under it, a plain `reload` still shows records as they arrive (measured).
- `touches` gained the library's `CLAUDE.md`, for the new area's rules; no task in Doing touches it.

## Log

- 2026-12-18: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: 5401055f 6c290f6d.
- 2026-12-21: Doing -> Done. FzfCommandSource streams candidates from a command with fzf's reload, reload-sync, cancel and failure rules
