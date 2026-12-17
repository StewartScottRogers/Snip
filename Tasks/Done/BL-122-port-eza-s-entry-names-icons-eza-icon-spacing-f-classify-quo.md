---
id: BL-122
title: Port eza's entry names (--icons, EZA_ICON_SPACING, -F/--classify, quoting, --no-quotes, --hyperlink, --absolute) into Snip.Eza.Render
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-092, BL-125, BL-126]
touches: [Original/Eza/Snip.Eza.Render.UnitLibrary/Names, Original/Eza/Snip.Eza.Render.UnitTests/Names]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-122 — Port eza's entry names (--icons, EZA_ICON_SPACING, -F/--classify, quoting, --no-quotes, --hyperlink, --absolute) into Snip.Eza.Render

## Goal

Snip.Eza.Render.UnitLibrary/Names renders one entry's name cell as eza 0.23.5 does: icon, classify mark, quoting, hyperlink and absolute path.

## Context

eza is EUPL-1.2 (Documentation/Product/Upstreams/Eza.md, BL-023): never read eza's or exa's source; work only from the pinned eza 0.23.5 binary's behaviour and its documentation (eza --help, man/eza.1.md, man/eza_colors.5.md). The binary decides the right answer (ADR-0002); measure before pinning output. BCL only. Eza.md holds the option, exit code and environment variable inventory. Split from BL-096; its sibling parts live in disjoint subfolders of Snip.Eza.Render.UnitLibrary (Colours BL-120, Grid BL-121, Names BL-122, Long BL-123) and BL-124 composes them. Take settings as plain constructor or method parameters (no reference to Snip.Eza.Options) so the parts build in parallel. Icon tables are measured from the binary, never copied from eza's repository. Uses BL-120's colour choice for the name and icon.

## Acceptance criteria

- [x] --icons (always, auto, never) with EZA_ICON_SPACING, -F/--classify (always, auto, never), quoting of names with spaces and --no-quotes, --hyperlink and --absolute (on, follow, off) print as measured, pinned by unit tests.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Eza.Render.UnitLibrary passes every gate.

## Notes

- Plan: one file per part under Names/ - `DisplayWhen`/`DisplayWhenChoice` (always/auto/never), `AbsoluteMode`, `IconSpacing` (EZA_ICON_SPACING, exit 3 messages), `NameQuoting`, `ClassifyMark`, `FileHyperlink` (OSC 8), `NameWidth`, `Icons/FileIcon` with three measured tables (`IconsByExtension`, `IconsByFileName`, `IconsByDirectoryName`), and `NameCell.Render(EntryName, NameSettings, AnsiStyle)` returning a `GridCell`. Settings are plain parameters; no reference to Snip.Eza.Options. Decisions recorded in ADR-0064.
- Measured with the pinned eza.exe 0.23.5 on Windows (output to a pipe): quoting ('...' for a space, "..." for a `'`, nothing else quotes); `-F` marks `/` and `@` (grid); icon colour = name background as foreground, else name foreground; hyperlink = `file://` + resolved path without `\\?\`, space and non-ASCII percent-encoded; absolute on/follow paths quoted as a whole; EZA_ICON_SPACING is a u32 with optional `+`, parsed only for --icons always/auto. The icon table came from about 800 probe names (one file or directory each), keeping only entries that differ from the fallback.
- Not measurable on Windows, so taken from the `ls -F` convention eza documents: `*` for executables, `|` pipes, `=` sockets; hyperlink form on Linux (`file:///path`). Names with `"` or control characters are left to a Linux measurement.
- Symbolic link targets (`name -> target`) are filed as BL-136; the composer (BL-124) prepends the directory prefix of a path given on the command line.
- Platform: tests use `/`-separated paths and literal strings only, no file system; CI on Linux and macOS is covered by keeping the change platform-neutral and the fast tests green here.
- Gates: dotnet build clean, all fast tests green (Snip.Eza.Render.UnitTests 503+), Measure-CodeQuality.ps1 -Library Snip.Eza.Render.UnitLibrary: 100% line, 100% branch, 0 failing members, worst CRAP 10.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 8c458d4e 4ecbba08.
- 2026-12-17: Doing -> Done. Snip.Eza.Render.Names renders an entry's name cell (icons with a measured table, EZA_ICON_SPACING, -F, quoting, --no-quotes, --hyperlink, --absolute) as eza 0.23.5 does
