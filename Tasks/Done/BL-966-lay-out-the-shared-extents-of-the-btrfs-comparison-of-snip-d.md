---
id: BL-966
title: Lay out the shared extents of the btrfs comparison of snip disk the same way every time
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduSharedExtentsDifferentialTests.cs, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/ClonedFiles.cs]
requirement: none
created: 2026-12-25
completed: 2026-12-26
---
# BL-966 — Lay out the shared extents of the btrfs comparison of snip disk the same way every time

## Goal

`ExclusiveSize_SharedExtents_IsWhatTheFileSystemSays` fails only when snip, gdu or the file system disagree, not when btrfs stores a file in more pieces than expected.

## Context

Integration run 51781619336 at 7b7aae2d, Linux, row `btrfs`: for `middle/original` the test expected `0+1024` (exclusive + shared KiB), and `filefrag`, gdu and snip all
answered `56+968`. So all three agree and the fixed expectation is wrong for that layout: on btrfs an extent counts as shared as a whole, and the file was in two extents, the first of
56 KiB, probably because the kernel began to write the file out while the test was still writing it (not confirmed). The other files of the tree passed. The test came with 73a6a00a
(2026-12-24) and this is its first such failure in the logs kept. The job stays green, but a merge to `master` needs a log without a failed test.

## Acceptance criteria

- [x] The Notes say what makes btrfs split the file, shown by making it happen on purpose in a container or on a loop device.
- [x] The fixture gives every original one extent, or the expectation follows the extents the fixture really has; either way a wrong answer of snip still fails the test, shown by a planted fault.
- [x] The test passes at least 100 times in a row on btrfs, some of them while the disk is busy, and still passes on XFS and on the temporary disk; it is not retried or skipped.
- [x] dotnet build is clean and the fast tests are green.

## Notes

- 2026-12-26: **What splits the file:** writeback in the middle of the write. Each sync, of any program, that runs while a file is being written makes btrfs allocate what is dirty so far
  as an extent of its own. Shown on a btrfs loop disk: 448 KiB, `sync`, 56 KiB, `sync`, the rest, `sync` gives extents of 448, 56 and 520 KiB; after 64 KiB at 448 KiB were changed in a
  clone, `filefrag` says the 56 KiB extent of the original is not shared and the other two are: `56+968`, the CI run's answer. The same three writes into a file whose 1 MiB was reserved
  first (`fallocate`) give one extent of 1024 KiB, all shared. Which program synced in the CI run is not known.
- 2026-12-26: **Fix:** `ClonedFiles.Write` reserves the whole length of a new file first on Linux; the compressed files go through `ClonedFiles.Fill`, which reserves nothing. The failure
  message of the expectation test now holds the `filefrag` listing.
- 2026-12-26: **Measured** in a container of the `snip-upstream-tests` image (kernel 6.18) with the pinned gdu 6.0.0: `ExclusiveSize_SharedExtents_IsWhatTheFileSystemSays` passed 110 runs in
  a row on btrfs and XFS, 50 of them beside a `sync -f` loop and two loops writing the btrfs disk. Both tests passed 3 runs with the temporary directory on btrfs and 3 on XFS; on the
  container's own temporary disk, which cannot clone, the `temporary` rows are Inconclusive, as before. Planted fault (4 KiB missing from each shared extent in `ExtentMapRequest`): the
  `xfs` and `btrfs` rows failed, with `middle/original` in one extent. APFS was not run; on macOS the fixture reserves nothing, as before.
  `Test-Affected.ps1`: build clean, format clean, no fast test project affected (the change is in an Integration test project only).

- 2026-12-25: begun and handed back within ten minutes, because the computer had to reboot; no test was changed. Findings, on a 1 GiB btrfs loop disk made as in `integration.yml`, kernel 6.18:
  - A sync or fsync in the middle of the write splits the file: `dd bs=56K count=1`, `sync`, then the rest with `conv=fsync,notrunc` gives extents of 56 and 968 KiB; one `dd bs=1M conv=fsync` gives one.
  - That alone does not give the answer of the CI run: after 64 KiB at 448 KiB were changed in the clone, both extents of the original were still shared. For `56+968` the 56 KiB must lie inside the
    overwritten 448 to 512 KiB, so there were probably at least three extents. What split the file in CI is not proven: 300 buffered writes of 1 MiB beside a loop of `sync -f` gave no split.
  - Direct I/O does not help: 3 of 300 writes with `oflag=direct` were split.
  - Draft, never built or tested: `ClonedFiles.Write` makes a new file (`FileMode.CreateNew`) and reserves its whole length first on Linux (`FileStreamOptions.PreallocationSize`), which should be one extent
    however the data arrives. The files under `compressed/` need a second method that opens the empty file and reserves nothing, because reserved space should keep btrfs from compressing. Let the failure
    message hold `DescribeExtentsAsync(tree.Root)` too. `ClonedFiles.cs` is in `touches` for this.
  - From reading only: of the expected sizes just the originals of `first`, `middle` and `last` depend on the layout; `ExclusiveSize_SharedExtents_MatchesGdu` expects no fixed size.
  - Setup: the `snip-upstream-tests` image, privileged, with `/lib/modules` mounted and `btrfs-progs`, `xfsprogs` and `kmod` installed; `mount -o loop,nosuid,nodev` as CI does.

## Log

- 2026-12-25: Created.
- 2026-12-25: Backlog -> Doing. Criteria at claim: b6e783c7 48aa3c6f 3a991279 afa6a2f6.
- 2026-12-25: Doing -> Backlog. Handed back before any change: the computer had to reboot. The findings are in Notes.
- 2026-12-26: Backlog -> Doing. Criteria at claim: b6e783c7 48aa3c6f 3a991279 afa6a2f6.
- 2026-12-26: Doing -> Done. Each original of the shared-extents fixture now has its space reserved first, so btrfs gives it one extent; 110 runs in a row passed, a planted fault still fails.
