---
id: BL-546
title: Port gdu's mouse support (--mouse) into snip disk's terminal UI
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-534]
touches: [Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Input, Original/Gdu/Snip.Gdu.Tui.UnitTests/Input, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/TuiMouse.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/TuiMouseTests.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/GduTui.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Terminal/TerminalScreen.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/Terminal/TerminalScreenTests.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Listing/DirectoryBrowser.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Listing/ListingView.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Devices/DiskBrowser.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/Filtering, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md, Original/Gdu/Snip.Gdu.UnitLibrary/GduDiskRun.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduAiHelp.cs, Original/Gdu/Snip.Gdu.UnitTests/GduTuiRunTests.cs, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduScreens.cs, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/MouseInput.cs, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduMouseScreenDifferentialTests.cs, Documentation/Product/Upstreams/Gdu.md, Documentation/Planning/Decisions/ADR-0559-snip-disk-reads-the-mouse-as-tcell-does-and-acts-on-it-as-gdu-does.md, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Screen/ScreenWriter.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/TuiSession.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduUnportedOptions.cs, Original/Gdu/Snip.Gdu.UnitTests/GduUnportedOptionsTests.cs]
requirement: none
created: 2026-12-22
completed: 2026-12-27
---
# BL-546 — Port gdu's mouse support (--mouse) into snip disk's terminal UI

## Goal

With --mouse, clicks and the wheel select, open and scroll as in gdu 6.0.0.

## Context

Follows BL-276 (ADR-0196; Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md says how to add a key). gdu's internal/tui at v6.0.0 may be read (MIT); the pinned gdu 6.0.0 decides: measure it in a pseudo-terminal before pinning a text.

## Acceptance criteria

- [x] Tests pin the escape sequences that turn the mouse on and off, and a click, a double click, a right click and the wheel.
- [x] GduUnportedOptions no longer refuses --mouse.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

- touches widened beyond the input: the mouse selects in the listing and disk table, moves the focus of the filter lines and is turned off with the terminal; --mouse was the last option the UI refused, so GduDiskRun lost that check. No other task in Doing names these files.
- Behaviour and its sources: ADR-0559. Measured with mouse reports in Windows pseudo-terminals (GduMouseScreenDifferentialTests).
- Checked 2026-12-27: Test-Affected clean; Measure-CodeQuality passes Snip.Gdu.Tui.UnitLibrary and Snip.Gdu.UnitLibrary; all 104 gdu screen differential tests pass on Windows. Linux and macOS were not run here.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to keep the lanes fed from the deferred tasks
- 2026-12-27: Backlog -> Doing. Criteria at claim: 580601e1 4445c96c 96de3cbe.
- 2026-12-27: Doing -> Done. snip disk takes --mouse as gdu 6.0.0 does (ADR-0559)
