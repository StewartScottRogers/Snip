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
completed:
---
# BL-095 — Port eza's --recurse and --tree traversal into Snip.Eza.Tree

## Goal

Snip.Eza.Tree walks directories for eza 0.23.5's --recurse and --tree views, with --level and --follow-symlinks, and draws the tree's branches as eza does.

## Context

eza is EUPL-1.2 (Documentation/Product/Upstreams/Eza.md, BL-023): never read eza's or exa's source; work only from the pinned eza 0.23.5 binary's behaviour and its documentation (eza --help, man/eza.1.md, man/eza_colors.5.md). The binary decides the right answer (ADR-0002); measure before pinning output. BCL only. Eza.md holds the option, exit code and environment variable inventory. Builds on Snip.Eza.Metadata (BL-092) and Snip.Eza.Sorting (BL-094): each level is filtered and sorted before it is drawn. Measured: -T . prints ., then ├── / └── branches with four-column indents; -1R prints a blank line and a 'dir:' heading per directory, joined with the platform's separator (`.\src` on Windows), so pin each platform's heading in its own OSCondition test. A walk must give a deterministic order whatever the platform's directory enumeration order.

## Acceptance criteria

- [ ] --tree output (branch glyphs, indents, the root line) matches the measured eza 0.23.5 output, with -L limiting depth, in tests over temporary directories.
- [ ] --recurse emits each directory's heading and blank lines as eza does, per platform, with -L limiting depth.
- [ ] --follow-symlinks and symbolic link loops behave as measured (tests that create links are Windows-excluded or Unix-only as needed).
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Eza.Tree.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 2711ef5a be73cac5 b44242dd 87895adc.
