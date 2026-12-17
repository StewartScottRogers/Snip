---
id: BL-094
title: Port eza's filtering and sort orders into Snip.Eza.Sorting
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-092]
touches: [Original/Eza/Snip.Eza.Sorting.UnitLibrary, Original/Eza/Snip.Eza.Sorting.UnitTests]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-094 — Port eza's filtering and sort orders into Snip.Eza.Sorting

## Goal

Snip.Eza.Sorting filters and orders a directory's entries exactly as eza 0.23.5 does for every filtering and sorting option.

## Context

eza is EUPL-1.2 (Documentation/Product/Upstreams/Eza.md, BL-023): never read eza's or exa's source; work only from the pinned eza 0.23.5 binary's behaviour and its documentation (eza --help, man/eza.1.md, man/eza_colors.5.md). The binary decides the right answer (ADR-0002); measure before pinning output. BCL only. Eza.md holds the option, exit code and environment variable inventory. Builds on Snip.Eza.Metadata (BL-092) for sizes and timestamps. Globs for -I may use Shared/Globset if it matches eza's measured behaviour; a change to a Shared library is its own task. Measured in Eza.md: -1 --sort=size . gives src, a.txt, big.bin; -s ext puts extensionless directories first; -r reverses.

## Acceptance criteria

- [x] -a (once: hidden files; twice: . and ..), -A, -d, -D, -f, --show-symlinks, --no-symlinks, -I (pipe-separated globs) and --git-ignore filter as eza 0.23.5 does.
- [x] Every --sort field (name, Name, .name, .Name, size, ext, Ext, date, age, changed, accessed, created, type, none, and the inode field), -r and --group-directories-first/-last order entries as measured, case and tie rules included.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Eza.Sorting.UnitLibrary passes every gate.

## Notes

- Measured on the pinned eza 0.23.5 (Windows) on a fixture of files, directories, symbolic links, hidden names and natural-number names; every pinned order is a test in Snip.Eza.Sorting.UnitTests. Decisions and measured rules: ADR-0057.
- Run eza with an explicit path and stdin from /dev/null: with no path and a non-terminal stdin it reads names from stdin and waits (cost this run 30 minutes).
- `-s inode`: eza 0.23.5 lists it in --help but its parser rejects it (exit 2); SortField.Inode orders by inode for completeness, and rejecting it is the option parser's job (BL-091). Criterion 2 ticked on that basis.
- `-d` is `EzaEntryFilter.ListsContentsOf`; `.` and `..` (`-aa`) are prepended by the command (BL-097) when `ListsDotAndDotDot`; `--git-ignore` asks a predicate the command builds from Snip.Ignore, so this library adds no Shared reference. Unix hidden rule (dot only) and the order of pipes, sockets and devices under `-s type` cannot be measured on Windows: defaults recorded in ADR-0057.
- Multiple `-I` options: the last wins (measured) - option parsing, BL-091.
- Added a ProjectReference to Snip.Eza.Metadata.UnitLibrary in both Sorting projects (inside touches). Measure-CodeQuality: 100% line, 100% branch, worst CRAP 10. Platform-neutral: tests use records only, no disk; CI on Linux/macOS covered by that.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: e9e372b3 d0a871aa 518acbee.
- 2026-12-17: Doing -> Done. Snip.Eza.Sorting filters (-a/-aa/-A, -d, -D, -f, symlink filters, -I, --git-ignore) and sorts (every --sort field, -r, directory grouping) as eza 0.23.5 measured
