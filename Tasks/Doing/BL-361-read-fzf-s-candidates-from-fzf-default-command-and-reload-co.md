---
id: BL-361
title: Read fzf's candidates from FZF_DEFAULT_COMMAND and reload commands in Snip.Fzf.Source
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-359, BL-357]
touches: [Original/Fzf/Snip.Fzf.Source.UnitLibrary/Commands, Original/Fzf/Snip.Fzf.Source.UnitTests/Commands, Original/Fzf/Snip.Fzf.Source.UnitLibrary/Snip.Fzf.Source.UnitLibrary.csproj]
requirement: none
created: 2026-12-18
completed:
---
# BL-361 — Read fzf's candidates from FZF_DEFAULT_COMMAND and reload commands in Snip.Fzf.Source

## Goal

`FzfCommandSource` runs a shell command through `IFzfProcessRunner` and streams its standard output as candidates, for `FZF_DEFAULT_COMMAND`, `reload` and `reload-sync`, with fzf's replace, keep and cancel rules.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002). Translate the reload handling of `src/core.go` and `src/terminal.go` over BL-357's runner seam: the old items stay until the first new item arrives (`reload`) or until the command ends (`reload-sync`), a new reload cancels the running one, a command failing leaves what it printed, `FZF_DEFAULT_COMMAND` is used only when standard input is a terminal (the wiring task decides that; this task takes a command), its standard error goes to the terminal, and `--read0`, `--sync` apply. Reuse `FzfStreamSource` (BL-359) for reading its output.

## Acceptance criteria

- [ ] Tests in `Snip.Fzf.Source.UnitTests/Commands` using `ScriptedProcessRunner` pin: items from a command, `reload` keeping old items until the first new one, `reload-sync` replacing at the end, a second reload cancelling the first, a failing command, and `--read0` output.
- [ ] `dotnet build Snip.Fzf.Source.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Source.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Source.UnitLibrary` passes every gate.

## Notes

BCL survey: `System.IO.Stream`, `System.IO.Pipelines` is not needed, `System.Threading.Channels` for chunks, `System.Text.Encoding.UTF8`; the stream is injected so units use `MemoryStream`.

## Log

- 2026-12-18: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: 5401055f 6c290f6d.
