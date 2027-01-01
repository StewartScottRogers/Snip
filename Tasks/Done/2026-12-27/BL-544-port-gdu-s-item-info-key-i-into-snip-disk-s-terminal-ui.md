---
id: BL-544
title: Port gdu's item info key (i) into snip disk's terminal UI
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-534]
touches: [Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/ItemInfo, Original/Gdu/Snip.Gdu.Tui.UnitTests/Actions/ItemInfo, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/KeyActionCatalogue.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduItemInfoScreenDifferentialTests.cs, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduScreenDifferentialTests.cs, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduScreens.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-22
completed: 2026-12-27
---
# BL-544 — Port gdu's item info key (i) into snip disk's terminal UI

## Goal

i shows gdu 6.0.0's box about the selected item.

## Context

Follows BL-276 (ADR-0196; Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md says how to add a key). gdu's internal/tui at v6.0.0 may be read (MIT); the pinned gdu 6.0.0 decides: measure it in a pseudo-terminal before pinning a text.

## Acceptance criteria

- [x] Tests pin the box for a file, a directory, a symbolic link and a hard link.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

- `touches` widened for the screen differential cases (no task in Doing names these files), the folder table of the project's CLAUDE.md and one KnownDifferences line.
- Measured on the pinned gdu 6.0.0: Windows pseudo-terminal (file, directory, `/..` row, keys while shown, a low terminal), compared by `GduItemInfoScreenDifferentialTests`; and by hand on Linux in a container under tmux (hard links, symbolic link with `--show-symlink-target`), which the unit tests pin. On the `/..` row the box is about the directory above.
- The paths under `Hard-linked files:` are shown literally, where gdu reads colour tags in them. No name or target can send the terminal a control character (`StyledText.Append`).

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to work more deferred tasks
- 2026-12-27: Backlog -> Doing. Criteria at claim: f9afbaa0 96de3cbe.
- 2026-12-27: Doing -> Done. i shows gdu 6.0.0's Item info box in snip disk's terminal UI
