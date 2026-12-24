---
id: BL-639
title: Show the disk screen of gdu's --show-disks in snip disk's terminal UI
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-280]
touches: [Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Devices, Original/Gdu/Snip.Gdu.Tui.UnitTests/Devices, Original/Gdu/Snip.Gdu.UnitLibrary/GduTuiRun.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduUnportedOptions.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduAiHelp.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-639 — Show the disk screen of gdu's --show-disks in snip disk's terminal UI

## Goal

On Linux and macOS, `snip disk -d` at a terminal without `-n` shows gdu 6.0.0's disk screen, from which a disk is chosen and scanned, instead of answering not yet ported (exit 2).

## Context

BL-280 (ADR-0235) ported the table of the non-interactive mode; `IMountedDiskReader` in `Snip.Gdu.Report/Devices` gives the disks and is in `GduEnvironment.MountedDisks`. gdu's screen is `ListDevices` (`internal/tui/actions.go`), `showDevices` and `getDeviceUsagePart` (`internal/tui/show.go`), `deviceItemSelected` and the device sorting: columns Device name, Size, Used, Used part, Free, Mount point, and a footer with the total usage and the sort order. Going up from a scanned disk's root returns to it. `GduUnportedOptions.InTheTerminalUi` holds the line to remove. gdu is MIT, so its source may be read; measure the screen in a pseudo-terminal on Linux with made-up tmpfs mounts, as ADR-0235 did. Ask no mount gdu does not ask, and keep the keys working while one does not answer if gdu does.

## Acceptance criteria

- [ ] A unit test with a fake `IMountedDiskReader` pins the disk screen's rows and footer as the pinned gdu draws them.
- [ ] Unit tests pin that Enter on a disk scans its mount point, and that the sort keys order the disks as gdu does.
- [ ] `snip disk -d` at a terminal off Windows no longer answers not yet ported, and `GduAiHelp` says so.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- gdu's config key `style.progress-modal.show-disk-progress-bar` (on by default) acts when a disk chosen here is scanned; nothing in Snip reads it yet (BL-547, ADR-0320).

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 181effbc 4b081f3e 55a86595 45a3a303.
