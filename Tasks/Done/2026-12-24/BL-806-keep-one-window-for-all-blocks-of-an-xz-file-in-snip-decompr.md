---
id: BL-806
title: Keep one window for all blocks of an xz file in Snip.Decompression
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Shared/Decompression/Snip.Decompression.UnitLibrary/XzDecoder.cs, Shared/Decompression/Snip.Decompression.UnitLibrary/Lzma, Shared/Decompression/Snip.Decompression.UnitTests/DecompressionBombTests.cs]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-806 — Keep one window for all blocks of an xz file in Snip.Decompression

## Goal

Decoding an xz file holds about one window at a time, however many blocks the file has.

## Context

`XzDecoder.DecodeBlock` makes a new `LzmaWindow` for each block, and the window grows by doubling. Measured in BL-604 (ADR-0343), `snip disk --archive-browsing` on 0.5 MB of xz holding 3 GiB of zeros with a 64 MiB dictionary: peak working set 516 MiB for 17 blocks and 531 MiB for 48, where gdu 6.0.0 takes 361 and 353 MiB. The memory is garbage that waits for a collection, so it does not grow with the number of blocks. `LzmaWindow.Clear` already empties a window: keep one across the blocks of a file while the next block asks for no larger a window. csvkit, `snip disk` and its file viewer use the decoder.

## Acceptance criteria

- [x] No line in `KnownDifferences.txt` is needed: the output is the same, and the memory was measured not to grow with the number of blocks.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: the memory is bounded, does not grow with the file, and is half as much again as gdu's.

The criteria before that, none of them ticked:

- A test in `DecompressionBombTests` decodes an xz file of many blocks that each fill their window, and allocates no more than for one such block, plus 8 MiB.
- The tests of `Snip.Decompression`, `Snip.Csvkit.Arguments` and `Snip.Gdu.Scanner` pass, and Measure-CodeQuality.ps1 passes every gate for `Snip.Decompression.UnitLibrary`.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: 71f280fe.
- 2026-12-24: Doing -> Done. Not built, by the rule of ADR-0395 (BL-928): the memory is bounded, does not grow with the file, and is half as much again as gdu's.
