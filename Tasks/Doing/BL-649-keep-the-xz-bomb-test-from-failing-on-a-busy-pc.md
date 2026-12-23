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
completed:
---
# BL-649 — Keep the xz bomb test from failing on a busy PC

## Goal

`Xz_BlockOfOver125MillionBytes_TakesLittleMemory` gives the same answer however busy the PC is.

## Context

While BL-614 was integrated with other lanes running, the test failed once: 1,029,160 bytes allocated on the thread, against an upper bound of 1,000,000. It passed 3 of 3 runs alone and in the next full run. The cause was not looked for.

## Acceptance criteria

- [ ] The Notes name what allocated the extra bytes, and the test no longer depends on it while it still fails for a decoder that holds the whole text.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 026a5cb2.
