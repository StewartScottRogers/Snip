---
id: BL-542
title: Port gdu's copy path key (y) into snip disk's terminal UI
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-534]
touches: [Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/CopyPathAction.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/Actions/CopyPathActionTests.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/KeyActionCatalogue.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Processes/ChildProcessRequest.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Processes/SystemChildProcesses.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/Processes/SystemChildProcessesTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-22
completed: 2026-12-27
---
# BL-542 — Port gdu's copy path key (y) into snip disk's terminal UI

## Goal

y copies the selected item's path to the clipboard as gdu 6.0.0 does.

## Context

Follows BL-276 (ADR-0196; Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md says how to add a key). gdu's internal/tui at v6.0.0 may be read (MIT); the pinned gdu 6.0.0 decides: measure it in a pseudo-terminal before pinning a text. Measure how gdu copies (a program or an escape sequence) on each platform.

## Acceptance criteria

- [x] Tests pin what is sent for a path with spaces and non-ASCII letters, and the message shown.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

- touches widened to Processes/ (no task in Doing names it): `Run` read the output to its end, which `xclip` never gives, since the process it leaves behind holds it; `ChildProcessRequest.DiscardsOutput` waits for the program alone, and the input is sent as the bytes of the path.
- Measured gdu 6.0.0 and then snip on Linux in containers with stand-in programs: same program, arguments, input and messages. Windows (`clip`) and macOS (`pbcopy`) are from gdu's clipboard.go, not measured.
- A path with control characters is not copied, unlike gdu (ADR-0532).

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to work more deferred tasks
- 2026-12-27: Backlog -> Doing. Criteria at claim: 9cac9999 96de3cbe.
- 2026-12-27: Doing -> Done. y in snip disk copies the path of the row under the cursor through gdu's clipboard programs; a path with control characters is refused (ADR-0532).
