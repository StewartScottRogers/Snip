---
id: BL-649
title: Keep the xz bomb test from failing on a busy PC
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Shared/Decompression/Snip.Decompression.UnitTests/DecompressionBombTests.cs]
requirement: none
created: 2026-12-23
completed: 2026-12-23
---
# BL-649 — Keep the xz bomb test from failing on a busy PC

## Goal

`Xz_BlockOfOver125MillionBytes_TakesLittleMemory` gives the same answer however busy the PC is.

## Context

While BL-614 was integrated with other lanes running, the test failed once: 1,029,160 bytes allocated on the thread, against an upper bound of 1,000,000. It passed 3 of 3 runs alone and in the next full run. The cause was not looked for.

## Acceptance criteria

- [x] The Notes name what allocated the extra bytes, and the test no longer depends on it while it still fails for a decoder that holds the whole text.

## Notes

- The decoder allocates about 407,000 bytes every time, whatever the JIT settings. `GC.GetAllocatedBytesForCurrentThread` counted more beside other tests: each garbage collection they caused added about 6 KB, most likely the unused rest of the thread's allocation buffer (eight runs: 42 to 118 collections, 551,368 to 1,079,136 bytes).
- With `[DoNotParallelize]` on the class, eight runs of the project gave 407,112 to 415,128 bytes. The limits are unchanged, far below the 125 MB a decoder that holds the whole text would allocate.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 026a5cb2.
- 2026-12-23: Doing -> Done. The xz bomb test runs alone and counts the same bytes however busy the PC is
