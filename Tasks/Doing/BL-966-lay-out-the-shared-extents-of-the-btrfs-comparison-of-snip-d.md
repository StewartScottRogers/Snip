---
id: BL-966
title: Lay out the shared extents of the btrfs comparison of snip disk the same way every time
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduSharedExtentsDifferentialTests.cs]
requirement: none
created: 2026-12-25
completed:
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

- [ ] The Notes say what makes btrfs split the file, shown by making it happen on purpose in a container or on a loop device.
- [ ] The fixture gives every original one extent, or the expectation follows the extents the fixture really has; either way a wrong answer of snip still fails the test, shown by a planted fault.
- [ ] The test passes at least 100 times in a row on btrfs, some of them while the disk is busy, and still passes on XFS and on the temporary disk; it is not retried or skipped.
- [ ] dotnet build is clean and the fast tests are green.

## Notes

## Log

- 2026-12-25: Created.
- 2026-12-25: Backlog -> Doing. Criteria at claim: b6e783c7 48aa3c6f 3a991279 afa6a2f6.
