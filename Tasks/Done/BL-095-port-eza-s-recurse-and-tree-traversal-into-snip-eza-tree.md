---
id: BL-095
title: Port eza's --recurse and --tree traversal into Snip.Eza.Tree
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-092, BL-094]
touches: [Original/Eza/Snip.Eza.Tree.UnitLibrary, Original/Eza/Snip.Eza.Tree.UnitTests]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-095 — Port eza's --recurse and --tree traversal into Snip.Eza.Tree

## Goal

Snip.Eza.Tree walks directories for eza 0.23.5's --recurse and --tree views, with --level and --follow-symlinks, and draws the tree's branches as eza does.

## Context

eza is EUPL-1.2 (Documentation/Product/Upstreams/Eza.md, BL-023): never read eza's or exa's source; work only from the pinned eza 0.23.5 binary's behaviour and its documentation (eza --help, man/eza.1.md, man/eza_colors.5.md). The binary decides the right answer (ADR-0002); measure before pinning output. BCL only. Eza.md holds the option, exit code and environment variable inventory. Builds on Snip.Eza.Metadata (BL-092) and Snip.Eza.Sorting (BL-094): each level is filtered and sorted before it is drawn. Measured: -T . prints ., then ├── / └── branches with four-column indents; -1R prints a blank line and a 'dir:' heading per directory, joined with the platform's separator (`.\src` on Windows), so pin each platform's heading in its own OSCondition test. A walk must give a deterministic order whatever the platform's directory enumeration order.

## Acceptance criteria

- [x] --tree output (branch glyphs, indents, the root line) matches the measured eza 0.23.5 output, with -L limiting depth, in tests over temporary directories.
- [x] --recurse emits each directory's heading and blank lines as eza does, per platform, with -L limiting depth.
- [x] --follow-symlinks and symbolic link loops behave as measured (tests that create links are Windows-excluded or Unix-only as needed).
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Eza.Tree.UnitLibrary passes every gate.

## Notes

- Plan: `EzaTreeWalker` and `EzaRecursionWalker` walk one argument each over `IEzaDirectorySource` (filter, then sort, per directory); `EzaRecursionLayout` writes `-1 -R` headings and blank lines; `FileSystemDirectorySource` reads the disk in ordinal name order with a metadata reader passed in (BL-119 supplies the real one, BL-097 wires it). ADR-0058 records every measured rule.
- Measured on eza 0.23.5 (Windows): `-T -L N` shows depth <= N; `-1R -L N` lists a directory at depth d only when d + 2 <= N (`-L1` and `-L2` list the argument alone); headings `r\b:`, `r/b\d:` for argument `r/b`; links are walked only with `--follow-symlinks`, and eza then follows a loop until `-L` stops it and never returns without `-L` (Snip stops at a link back into the walk there: ADR-0058).
- Several arguments are left to BL-097: `-T` sorts all arguments together, `-R` puts file arguments first; root and file argument display (`r\b`) is the renderer's.
- Platform: headings pinned per OS (OSCondition); link tests end Inconclusive where links cannot be created; identities compared to each other, never to `GetFullPath`, so macOS `/var` -> `/private/var` holds. CI on Linux and macOS: kept platform-neutral, fast tests green here.
- Gates: dotnet build clean, fast tests green, Measure-CodeQuality -Library Snip.Eza.Tree.UnitLibrary: 100% line, 100% branch, 0 failing members.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 2711ef5a be73cac5 b44242dd 87895adc.
- 2026-12-17: Doing -> Done. Snip.Eza.Tree walks --tree and --recurse as eza 0.23.5 does, with -L and --follow-symlinks
