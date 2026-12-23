---
id: BL-280
title: Port gdu's --show-disks into snip disk
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-088]
touches: [Original/Gdu/Snip.Gdu.Report.UnitLibrary/Devices, Original/Gdu/Snip.Gdu.Report.UnitTests/Devices, Original/Gdu/Snip.Gdu.UnitLibrary/GduUnportedOptions.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduAiHelp.cs]
requirement: none
created: 2026-12-18
completed:
---
# BL-280 — Port gdu's --show-disks into snip disk

## Goal

snip disk -d lists mounted disks as gdu 6.0.0 does on Linux and macOS, and gives gdu's error on Windows.

## Context

gdu is MIT (Documentation/Product/Upstreams/Gdu.md); its Go source at tag v6.0.0 may be read, and the pinned gdu 6.0.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Today snip disk answers this through GduUnportedOptions (ADR-0132, BL-088): remove its line there when it is ported, and list the option in GduAiHelp. gdu's ListDevices (internal/stdout/stdout.go) prints Device, Size, Used, Free, Used% and Mount point columns from pkg/device; on Windows gdu 6.0.0 prints 'Error: loading mount points: Only Linux platform is supported for listing devices' (measured, exit 1). Read mounts from /proc/self/mounts and statfs on Linux, and the platform's equivalent on macOS, behind a seam.

## Acceptance criteria

- [ ] snip disk -d on Windows prints gdu's error line and exits 1.
- [ ] On Linux, snip disk -d prints gdu's column layout for the mounts a fake seam supplies, pinned from the pinned gdu's output.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 04eef25b 0562de7b 96de3cbe.
