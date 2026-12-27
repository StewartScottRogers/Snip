---
id: BL-711
title: Leave out directories on another device in snip disk -x where gdu does
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-285]
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/IScanLog.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduLogFile.cs, Original/Gdu/Snip.Gdu.UnitTests/GduLogFileTests.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary, Original/Gdu/Snip.Gdu.Scanner.UnitTests, Original/Gdu/Snip.Gdu.Report.UnitLibrary/Devices/NestedMountPoints.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-711 — Leave out directories on another device in snip disk -x where gdu does

## Goal

Off Windows, `snip disk -x` leaves out a directory whose device differs from its parent's, a btrfs subvolume for one, also when it is no listed mount point, as gdu 6.0.0 does.

## Context

BL-285 (ADR-0279) logs the options, the settings, the directories scanned and what was ignored or unread. Not logged: `reading zip file` and `reading tar file` (pkg/analyze/entry.go), `reading git-annex key` (internal/annex/annex.go), the `--db` warnings (pkg/analyze/sqlite.go), and the terminal UI's `changing cwd`, `running trash command` and `rescanning`. gdu -x off Windows also logs `directory ignored, on another filesystem`, for a directory whose device differs from its parent's though it is no listed mount point (a btrfs subvolume, internal/common/filesystem.go); snip compares mount points only, so it scans such a directory. Found in the same comparison: snip reads a config file with an unknown escape in double quotes, which gdu ignores with `found unknown escape character`.

The task was narrowed on 2026-12-24 (BL-928, ADR-0395) to the one difference here that changes sizes in ordinary use: on btrfs, a snapshot below the scanned root is counted by snip and left out by gdu. The log lines that are missing are in `KnownDifferences.txt`.

## Acceptance criteria

- [ ] On Linux, a test shows that with `-x` a directory on another device is left out and logged as gdu does, and is scanned without `-x`; the comparison with the pinned gdu on a btrfs subvolume is recorded under Notes.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to work the deferred tasks, best first
- 2026-12-27: Backlog -> Doing. Criteria at claim: 5d0c2831 96de3cbe.
