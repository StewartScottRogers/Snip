---
id: BL-360
title: Walk the directory tree for fzf's default candidates in Snip.Fzf.Source
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-359, BL-390]
touches: [Original/Fzf/Snip.Fzf.Source.UnitLibrary/Walking, Original/Fzf/Snip.Fzf.Source.UnitTests/Walking, Original/Fzf/Snip.Fzf.Source.UnitLibrary/Snip.Fzf.Source.UnitLibrary.csproj, Original/Fzf/Snip.Fzf.Source.UnitLibrary/CLAUDE.md, Original/Fzf/Snip.Fzf.Source.UnitLibrary/Commands]
requirement: none
created: 2026-12-18
completed: 2026-12-21
---
# BL-360 — Walk the directory tree for fzf's default candidates in Snip.Fzf.Source

## Goal

`FzfWalkerSource` lists files and directories under the current directory (or `--walker-root`) as fzf's built-in walker does when standard input is a terminal and `FZF_DEFAULT_COMMAND` is unset.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002). Translate `src/reader.go`'s walker and `--walker=file,dir,follow,hidden`, `--walker-root`, `--walker-skip` (typed by BL-390's `FzfWalkerSettings`) over `Snip.Walk` (Shared/Walk; add a project reference; read `Shared/Walk/Snip.Walk.UnitLibrary/CLAUDE.md` first and do not change Snip.Walk, file a task if it lacks something). Measure on the pinned fzf: output path form (`./` stripped, directories with a trailing separator?), order (sorted or arrival), the default skipped names (`.git`, `node_modules` are `--walker-skip`'s default), hidden files off by default, symlinks, unreadable directories, and Windows separators. Take the file system through the Walk library's seam so units use a scripted tree.

## Acceptance criteria

- [x] Tests in `Snip.Fzf.Source.UnitTests/Walking` pin the listing of a scripted tree for each `--walker` flag combination, `--walker-skip`, a root other than the current directory, and an unreadable directory, with each expectation measured on the pinned fzf (comment the command and date).
- [x] `dotnet build Snip.Fzf.Source.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Source.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Source.UnitLibrary` passes every gate.

## Notes

BCL survey: `System.IO.Stream`, `System.IO.Pipelines` is not needed, `System.Threading.Channels` for chunks, `System.Text.Encoding.UTF8`; the stream is injected so units use `MemoryStream`.

- Interface for the finder (BL-383): `FzfWalkerSource(FzfWalkerSettings, FzfReadSettings, FzfWalkerSystem, TimeProvider)`,
  `RunAsync` and `Updates`, a channel of the same `FzfCandidateUpdate` as `FzfCommandSource`'s; the system comes from
  `FzfWalkerSystem.ForThisProcess`. `RunAsync` ends with the walk. Rules and measurements: the project's `CLAUDE.md`, "Walking".
- The Context says hidden files are off by default. In fzf 0.76.0 `hidden` is on by default, and turning it off leaves out
  only directories whose name starts with `.` (measured); the pinned binary decides (ADR-0002).
- Paths go to `FzfCommandOutput` through a `System.IO.Pipelines` pipe as records that end at NUL, so chunks, the publish
  interval and `--sync` have one implementation. The survey above did not expect a pipe; it is in the framework.
- `Snip.Walk` reports a Windows junction as a link; fzf lists it as a file. The reparse tag is read here, without
  changing Snip.Walk. BL-344 needs the same fact for gdu.
- Compared with `fzf.exe` on a real Windows tree with links and junctions and on this repository (7,214 paths): the same
  paths, sorted. On Linux the expectations were measured, but this code was not run there; CI runs its tests.
- `touches` gained the library's `CLAUDE.md` (the new area's rules) and `Commands` (documentation comments of the two
  types the walker shares); no task in Doing touches them.

## Log

- 2026-12-18: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: 92dff9ae 6c290f6d.
- 2026-12-21: Doing -> Done. FzfWalkerSource lists files and directories as fzf's built-in walker does, for every --walker flag, --walker-skip and --walker-root
