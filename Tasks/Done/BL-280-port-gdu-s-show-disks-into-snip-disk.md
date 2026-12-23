---
id: BL-280
title: Port gdu's --show-disks into snip disk
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-088]
touches: [Original/Gdu/Snip.Gdu.Report.UnitLibrary/Devices, Original/Gdu/Snip.Gdu.Report.UnitTests/Devices, Original/Gdu/Snip.Gdu.UnitLibrary/GduUnportedOptions.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduAiHelp.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduDiskRun.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduEnvironment.cs, Original/Gdu/Snip.Gdu.UnitLibrary/CLAUDE.md, Original/Gdu/Snip.Gdu.Report.UnitLibrary/CLAUDE.md, Original/Gdu/Snip.Gdu.UnitTests/GduCommandTests.cs, Original/Gdu/Snip.Gdu.UnitTests/GduTestMachine.cs, Original/Gdu/Snip.Gdu.UnitTests/GduUnportedOptionsTests.cs, Original/Gdu/Snip.Gdu.UnitTests/GduShowDisksTests.cs, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduDifferentialTests.cs, Documentation/Planning/Decisions/README.md, Documentation/Planning/Decisions/ADR-0132-gdu-command-wiring-and-the-options-it-does-not-port-yet.md, Documentation/Planning/Decisions/ADR-0235-snip-disk-lists-mounted-disks-as-gdu-does-and-stays-interruptible-while-a-mount-is-silent.md, Documentation/Product/Upstreams/Gdu.md]
requirement: none
created: 2026-12-18
completed: 2026-12-22
---
# BL-280 — Port gdu's --show-disks into snip disk

## Goal

snip disk -d lists mounted disks as gdu 6.0.0 does on Linux and macOS, and gives gdu's error on Windows.

## Context

gdu is MIT (Documentation/Product/Upstreams/Gdu.md); its Go source at tag v6.0.0 may be read, and the pinned gdu 6.0.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Today snip disk answers this through GduUnportedOptions (ADR-0132, BL-088): remove its line there when it is ported, and list the option in GduAiHelp. gdu's ListDevices (internal/stdout/stdout.go) prints Device, Size, Used, Free, Used% and Mount point columns from pkg/device; on Windows gdu 6.0.0 prints 'Error: loading mount points: Only Linux platform is supported for listing devices' (measured, exit 1). Read mounts from /proc/self/mounts and statfs on Linux, and the platform's equivalent on macOS, behind a seam.

## Acceptance criteria

- [x] snip disk -d on Windows prints gdu's error line and exits 1.
- [x] On Linux, snip disk -d prints gdu's column layout for the mounts a fake seam supplies, pinned from the pinned gdu's output.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

- 2026-12-22: `touches` widened to the command's wiring (GduDiskRun, GduEnvironment), its tests and the documents; no other task in Doing names them.
- gdu 6.0.0 reads `/proc/self/mountinfo`, not `/proc/self/mounts`; ADR-0235 holds what was measured, how a silent mount behaves, and what macOS's unmeasured answer rests on.
- The disk screen of the terminal UI is BL-639; the table's colours at a terminal are BL-308's.

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 04eef25b 0562de7b 96de3cbe.
- 2026-12-22: Doing -> Done. snip disk -d lists the mounted disks as gdu 6.0.0 does on Linux, by gdu's source on macOS (unmeasured), and gives gdu's error on Windows; the terminal UI's disk screen is BL-639.
