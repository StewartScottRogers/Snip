---
id: BL-677
title: Measure snip disk --exclusive-size against gdu on shared extents and on macOS
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-282]
touches: [Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduSharedExtentsDifferentialTests.cs, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/ClonedFiles.cs, .github/workflows/integration.yml, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduSizeMeasureDifferentialTests.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/CLAUDE.md, Documentation/Planning/Decisions/ADR-0264-snip-disk-measures-exclusive-size-after-the-walk-and-opens-no-link-pipe-or-device.md]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-677 — Measure snip disk --exclusive-size against gdu on shared extents and on macOS

## Goal

snip disk --exclusive-size is compared with the pinned gdu on files that share extents on Linux (btrfs or XFS) and on APFS clones on macOS.

## Context

BL-282 ported it (ADR-0264) and compared it with gdu only where no extents are shared: a container needs extra privileges to mount a btrfs or XFS disk, and no Mac was there. The parsing of shared extents and of `getattrlist` answers is unit tested with hand-built buffers. A test can clone with the FICLONE ioctl or `cp --reflink=always`, and on macOS with `clonefile` or `cp -c`, and end Inconclusive where the temporary directory cannot clone; the macOS CI runner is APFS.

## Acceptance criteria

- [x] A differential test clones a file, changes part of the clone, and compares the listing and the `shsize` of `-o` with the pinned gdu; it ends Inconclusive where the disk cannot clone.
- [x] ADR-0264 states what was measured on Linux with shared extents and on macOS, or that it still is not.
- [x] dotnet build is clean and the fast tests are green.

## Notes

- Touches widened: `integration.yml` mounts the XFS and btrfs disks on the Linux runner, `ClonedFiles.cs` makes the clones, and two texts said that shared extents are unmeasured.
- Measured on commit 73a6a00a by the Linux job of Integration run 51571478506: the four XFS and btrfs rows passed; the two `temporary` rows were skipped, as the runner's own disk cannot clone. Gdu tests there: 260 passed, 5 failed (the `--archive-browsing` exports of BL-166), 52 skipped.
- No macOS job has run the test: BL-870 reads that result, and BL-869 asks for gdu on that job.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 548d0872 011f7126 afa6a2f6.
- 2026-12-24: Doing -> Done. Measured on XFS and btrfs on GitHub's Linux runner; macOS still not measured, BL-870 and BL-869.
