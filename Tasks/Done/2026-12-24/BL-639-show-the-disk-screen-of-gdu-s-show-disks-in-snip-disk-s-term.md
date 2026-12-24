---
id: BL-639
title: Show the disk screen of gdu's --show-disks in snip disk's terminal UI
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-280]
touches: [Original/Gdu/Snip.Gdu.Tui.UnitLibrary, Original/Gdu/Snip.Gdu.Tui.UnitTests, Original/Gdu/Snip.Gdu.Report.UnitLibrary/Devices, Original/Gdu/Snip.Gdu.Report.UnitTests/Devices, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/ScanOptions.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/DirectoryScanner.cs, Original/Gdu/Snip.Gdu.Scanner.UnitTests/DirectoryScannerTests.cs, Original/Gdu/Snip.Gdu.UnitLibrary, Original/Gdu/Snip.Gdu.UnitTests, Documentation/Product/Upstreams/Gdu.md, Documentation/Planning/Decisions/ADR-0356-snip-disk-shows-gdu-s-disk-screen-and-keeps-every-action-on-the-disk-shown.md]
requirement: none
created: 2026-12-22
completed: 2026-12-24
---
# BL-639 — Show the disk screen of gdu's --show-disks in snip disk's terminal UI

## Goal

On Linux and macOS, `snip disk -d` at a terminal without `-n` shows gdu 6.0.0's disk screen, from which a disk is chosen and scanned, instead of answering not yet ported (exit 2).

## Context

BL-280 (ADR-0235) ported the table of the non-interactive mode; `IMountedDiskReader` in `Snip.Gdu.Report/Devices` gives the disks and is in `GduEnvironment.MountedDisks`. gdu's screen is `ListDevices` (`internal/tui/actions.go`), `showDevices` and `getDeviceUsagePart` (`internal/tui/show.go`), `deviceItemSelected` and the device sorting: columns Device name, Size, Used, Used part, Free, Mount point, and a footer with the total usage and the sort order. Going up from a scanned disk's root returns to it. `GduUnportedOptions.InTheTerminalUi` holds the line to remove. gdu is MIT, so its source may be read; measure the screen in a pseudo-terminal on Linux with made-up tmpfs mounts, as ADR-0235 did. Ask no mount gdu does not ask, and keep the keys working while one does not answer if gdu does.

## Acceptance criteria

- [x] A unit test with a fake `IMountedDiskReader` pins the disk screen's rows and footer as the pinned gdu draws them.
- [x] Unit tests pin that Enter on a disk scans its mount point, and that the sort keys order the disks as gdu does.
- [x] `snip disk -d` at a terminal off Windows no longer answers not yet ported, and `GduAiHelp` says so.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- `touches` was widened: the screen lies in the session, the listing view and the command's wiring; a chosen disk's scan leaves out the file systems
  mounted below it, which needs the mount table (Report) and a scan option (Scanner). No other task in Doing names Gdu.
- gdu's config key `style.progress-modal.show-disk-progress-bar` (on by default) acts when a disk chosen here is scanned; `GduTuiRun` now reads it (ADR-0356).

- Measured with gdu 6.0.0 on Linux over made-up tmpfs mounts: the same keys gave the same screens, colours included, but for keys not ported (i, E),
  the count of marked items (BL-765) and where ADR-0356 differs. Not measured: macOS, and a mount that does not answer (tests with fakes).
- Gdu differential tests: Windows 231 passed, 0 failed, 43 skipped; Linux 227 passed, 5 failed (the known BL-166 rows), 42 skipped.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 181effbc 4b081f3e 55a86595 45a3a303.
- 2026-12-24: Doing -> Done. snip disk -d shows gdu's disk screen off Windows and scans the chosen disk (23ef332f, ADR-0356). macOS and a silent mount were not measured.
