---
id: BL-071
title: Wire snip duplicates: DuffCommand composes the duff parts
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-021, BL-069, BL-070]
touches: [Original/Duff/Snip.Duff.UnitLibrary, Original/Duff/Snip.Duff.UnitTests, Documentation/Product/Upstreams/Duff.md]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-071 — Wire snip duplicates: DuffCommand composes the duff parts

## Goal

snip duplicates takes duff 0.5.2's options and prints its output and exit codes, through Console, Api and Mcp.

## Context

duff 0.5.2 is zlib-licensed and its source may be read and translated (Original/Duff/Snip.Duff.UnitLibrary/CLAUDE.md). No pinned binary exists: the oracle is the 0.5.2 source tag (ADR-0032), inventory in Documentation/Product/Upstreams/Duff.md. Source: https://github.com/elmindreda/duff/tree/0.5.2/src DuffCommand (Original/Duff/Snip.Duff.UnitLibrary/DuffCommand.cs) still answers through NotYetPorted.Report. It parses duff's getopt string 0HLPad:ef:hl:pqrtvz, collects operands or stdin names (-0), walks directories with -r (-a hidden, -H/-L/-P symlinks, skipping non-regular files with duff's warnings, -q), and composes Grouping (BL-069) and Verification (BL-070). Platform-dependent behaviour (hard links, symlinks, hidden files) is pinned per platform.

## Acceptance criteria

- [x] DuffCommand parses every duff 0.5.2 option, bundled and with attached or separate arguments, and prints duff's -h and -v text and exit 0.
- [x] An unknown option, a missing argument, an unsupported -d digest or %d with -t prints duff's text and exits 1; an invalid -l prints duff's warning and carries on.
- [x] With no operand, file names are read from stdin (null-terminated with -0); directories are skipped with duff's warning unless -r is given.
- [x] IsPorted is true and AiHelp documents every option and exit code; snip --ai-help shows it.
- [x] Snip.Duff.UnitLibrary meets the 100% line and branch coverage, complexity and CRAP gates.

## Notes
- Plan: translate duff 0.5.2 `main` (duff.c) and `process_args`/`process_path`/`stat_path`/`process_directory` (duffdriver.c), `read_path`/`kill_trailing_slashes` (duffutil.c) into `DuffOptionParser`, `DuffPathCollector` and `DuffCommand`; group with Grouping's `DuffCandidateGrouper` (it already does `-t` byte comparison) and print with Verification's `ClusterReport`. Source read from the 0.5.2 tag (ADR-0032; zlib licence recorded).
- Decisions (ADR-0042): glibc `getopt` rules and diagnostics (operands anywhere, `--`, `duff: invalid option -- 'x'`, `duff: option requires an argument -- 'd'`); own `IDuffFileSystem` seam, `lstat`/`stat` through the runtime's `SystemNative_LStat`/`SystemNative_Stat` on Linux and macOS, `FileInfo` plus `Snip.Walk`'s `DiskWalkFileSystem.Follow` for identity on Windows (adds a reference to `Shared/Walk/Snip.Walk.UnitLibrary`, not a change to it); errors print C `strerror` text.
- Kept duff 0.5.2 quirks: a followed link to a directory is skipped silently; an invalid `-l` warns even under `-q`; an unknown file type prints `duff: This cannot happen` and exits 1.
- Added `Documentation/Product/Upstreams/Duff.md` to touches: its sentence "parsing stops at the first operand" described POSIX getopt, not the glibc behaviour the port follows; no task in Doing names it.
- Measured: no pinned duff binary exists (ADR-0015), so no differential case was added; `snip duplicates` run by hand on two equal temp files printed the default digest header and both names, exit 0; `-x` printed the getopt diagnostic and usage, exit 1.
- Gates: Measure-CodeQuality for Snip.Duff.UnitLibrary: 100% line, 100% branch, worst CRAP 10, 0 failing. Snip.Duff.UnitTests 71 passed; full fast suite green; `snip --ai-help` lists duplicates as ported and `snip --ai-help duplicates` prints the section.
- Platform: the disk tests use a temp directory with symbolic links (as Snip.Walk's unit tests do) and assert only kinds, sizes and identities the same on every platform; output paths join with `/` everywhere.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: fa53184a b0f934f0 8daf9432 687191c4 e47c8251.
- 2026-12-17: Doing -> Done. snip duplicates takes duff 0.5.2's options and prints its clusters, warnings and exit codes through Console, Api and Mcp
