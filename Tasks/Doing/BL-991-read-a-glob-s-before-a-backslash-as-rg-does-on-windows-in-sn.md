---
id: BL-991
title: Read a glob's ** before a backslash as rg does on Windows in snip search
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-451]
touches: [Original/Ripgrep/Snip.Ripgrep.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.UnitTests, Original/Ripgrep/Snip.Ripgrep.Options.UnitLibrary/FileTypes/FileTypeTable.cs, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitLibrary/Preprocessing, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitTests/Preprocessing]
requirement: none
created: 2026-12-27
completed:
---
# BL-991 — Read a glob's ** before a backslash as rg does on Windows in snip search

## Goal

On Windows, `snip search` reads `**\` in a glob as `**/`, as rg 16.0.0 does, in ignore files, `-g`, `--iglob`, `--pre-glob` and `--type-add`.

## Context

ADR-0518. BL-451 added the switch (`GlobOptions`, `GitignoreGlob.Parse`, `IgnoreOptions`: `BackslashIsSeparatorBesideDoubleStar`)
and `snip find` sets it on Windows; its Notes hold the measurements. Set it from `RipgrepEnvironment.IsWindows` in:
`Selecting/IgnoreSettings`, `Selecting/WalkedIgnoreRules.ReadAlone` (copy it to the options it builds), `Selecting/OverrideGlobs`
(both its strict `Glob.Parse` and `GitignoreGlob.Parse`; `RipgrepRun` passes the platform), `Preprocessing/PreprocessorGlobs` (both
parses; `PreprocessedInputOpener` passes the platform) and `FileTypes/FileTypeTable.Build`, which already turns escapes off on Windows.

## Acceptance criteria

- [ ] On Windows, `snip search --files` with `**\` as an ignore-file line, and with `-g '!**\'`, leaves every file out and reports no error, in unit tests.
- [ ] `--pre-glob` and `--type-add` read `**\` as `**/` on Windows, in unit tests; on Linux and macOS `-g '**\'` stays an error.
- [ ] Measure-CodeQuality.ps1 passes for the changed libraries.

## Notes

## Log

- 2026-12-27: Created.
- 2026-12-27: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to keep the lanes fed from the deferred tasks
- 2026-12-27: Removed the dependency on BL-755: it was there for overlapping folders, and BL-755's code is pushed (29df9d1d); what keeps it in Deferred does not touch this task.
- 2026-12-27: Backlog -> Doing. Criteria at claim: 781a9381 8bc61cdd 33b7f596.
