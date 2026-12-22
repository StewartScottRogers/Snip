---
id: BL-360
title: Walk the directory tree for fzf's default candidates in Snip.Fzf.Source
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-359, BL-390]
touches: [Original/Fzf/Snip.Fzf.Source.UnitLibrary/Walking, Original/Fzf/Snip.Fzf.Source.UnitTests/Walking, Original/Fzf/Snip.Fzf.Source.UnitLibrary/Snip.Fzf.Source.UnitLibrary.csproj]
requirement: none
created: 2026-12-18
completed:
---
# BL-360 — Walk the directory tree for fzf's default candidates in Snip.Fzf.Source

## Goal

`FzfWalkerSource` lists files and directories under the current directory (or `--walker-root`) as fzf's built-in walker does when standard input is a terminal and `FZF_DEFAULT_COMMAND` is unset.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002). Translate `src/reader.go`'s walker and `--walker=file,dir,follow,hidden`, `--walker-root`, `--walker-skip` (typed by BL-390's `FzfWalkerSettings`) over `Snip.Walk` (Shared/Walk; add a project reference; read `Shared/Walk/Snip.Walk.UnitLibrary/CLAUDE.md` first and do not change Snip.Walk, file a task if it lacks something). Measure on the pinned fzf: output path form (`./` stripped, directories with a trailing separator?), order (sorted or arrival), the default skipped names (`.git`, `node_modules` are `--walker-skip`'s default), hidden files off by default, symlinks, unreadable directories, and Windows separators. Take the file system through the Walk library's seam so units use a scripted tree.

## Acceptance criteria

- [ ] Tests in `Snip.Fzf.Source.UnitTests/Walking` pin the listing of a scripted tree for each `--walker` flag combination, `--walker-skip`, a root other than the current directory, and an unreadable directory, with each expectation measured on the pinned fzf (comment the command and date).
- [ ] `dotnet build Snip.Fzf.Source.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Source.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Source.UnitLibrary` passes every gate.

## Notes

BCL survey: `System.IO.Stream`, `System.IO.Pipelines` is not needed, `System.Threading.Channels` for chunks, `System.Text.Encoding.UTF8`; the stream is injected so units use `MemoryStream`.

## Log

- 2026-12-18: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: 92dff9ae 6c290f6d.
