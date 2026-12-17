---
id: BL-124
title: Compose Snip.Eza.Render's names, colours and layouts into one renderer that reproduces eza 0.23.5's bytes
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-092, BL-125, BL-126, BL-127, BL-121, BL-122, BL-123]
touches: [Original/Eza/Snip.Eza.Render.UnitLibrary/EntryListRenderer.cs, Original/Eza/Snip.Eza.Render.UnitLibrary/Rendering, Original/Eza/Snip.Eza.Render.UnitLibrary/RenderSettings.cs, Original/Eza/Snip.Eza.Render.UnitTests/Rendering, Original/Eza/Snip.Eza.Render.UnitLibrary/CLAUDE.md]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-124 — Compose Snip.Eza.Render's names, colours and layouts into one renderer that reproduces eza 0.23.5's bytes

## Goal

Snip.Eza.Render prints a list of entries in eza 0.23.5's one-line, grid, long and grid-details layouts with names, colours and icons combined, ready for EzaCommand (BL-097).

## Context

eza is EUPL-1.2 (Documentation/Product/Upstreams/Eza.md, BL-023): never read eza's or exa's source; work only from the pinned eza 0.23.5 binary's behaviour and its documentation (eza --help, man/eza.1.md, man/eza_colors.5.md). The binary decides the right answer (ADR-0002); measure before pinning output. BCL only. Eza.md holds the option, exit code and environment variable inventory. Split from BL-096; its sibling parts live in disjoint subfolders of Snip.Eza.Render.UnitLibrary (Colours BL-120, Grid BL-121, Names BL-122, Long BL-123) and BL-124 composes them. Take settings as plain constructor or method parameters (no reference to Snip.Eza.Options) so the parts build in parallel. This is the remainder of BL-096: compose BL-120 to BL-123 behind one entry point (EntryListRenderer with RenderSettings) and update the project's CLAUDE.md.

## Acceptance criteria

- [x] One-line, grid (-G, -x, -w, COLUMNS) and long (-l with every column option and --no-* suppression, -h header) layouts reproduce the measured eza 0.23.5 bytes through the composed renderer, with colours, icons, classify marks, quoting and hyperlinks combined, pinned by unit tests under Snip.Eza.Render.UnitTests/Rendering.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Eza.Render.UnitLibrary passes every gate.

## Notes

- Widened `touches` with `Original/Eza/Snip.Eza.Render.UnitLibrary/Rendering` (no task in Doing on origin/work/dark-factory names it): the renderer's helper types (EntryLayout, ListedEntry, LongCells, PermissionsCell, PaintedSpans) each get their own file there, one public type per file.
- Plan: `EntryListRenderer(RenderSettings, TimeProvider).Render(entries)` paints names through `NameCell` with `ColourScheme.FileNameStyle`, lays one-line and grid out through `GridOutput`, and builds the long view's styled cells (`Rendering/LongCells`) for `LongOutput`. Recorded in ADR-0082.
- Measured eza 0.23.5 (Windows x64) on a.txt (5 B), big.rs (2,048 B) and the directory sub: `-ld`, `-ldhB`, `-ldh --color=never`, `-ldO`, `-ld --no-permissions --no-filesize --no-time`, `-ldG -w 80`, `-dF --icons -w 30`, `-dx -w 20`, `-d1 --classify=always`, `-d1 --icons --hyperlink`, plus `EZA_COLORS` with every key distinct to name each permission and size key. Measured the Linux x86_64 release (the copy BL-123 left under WSL Ubuntu at ~/eza0235) for Unix permissions, special bits, devices, pipes, links, user and group: a file's `.` is uncoloured, the device comma is `xx`, and only a file's user `s` is `su` (every other special bit `sf`), which differs from eza_colors(5).
- `eza -l` with no path argument printed nothing on Windows (exit 0) while `eza -l <files>` and `eza -l <dir>` work; measured with explicit arguments and `-d`. Worth checking in BL-098's differential cases.
- Choices: the Git and security-context cells come from the caller on `ListedEntry` (the Git part is separate); `in` (inode) colour taken from eza_colors(5), not measured. A custom `hd` header colour is not applied yet (`LongTable` writes a fixed underline): filed as BL-223.
- Tests: new classes EntryListRendererTests, LongCellsTests, PermissionsCellTests and PaintedSpansTests in Snip.Eza.Render.UnitTests/Rendering (713 tests in the project, all green); solution build clean, every fast test project green; Measure-CodeQuality.ps1 -Library Snip.Eza.Render.UnitLibrary: 0 failing members. Tests are platform-neutral (fixed TimeProvider in UTC, path strings only, no disk).

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: dcd4694e 4ecbba08.
- 2026-12-17: Doing -> Done. EntryListRenderer composes names, colours, icons and the one-line, grid, long and grid-details layouts into eza 0.23.5's measured bytes
