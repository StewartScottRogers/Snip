---
id: BL-526
title: Port the xz Delta and branch (BCJ) filters for csvkit's .xz input
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-236]
touches: [Shared/Decompression/Snip.Decompression.UnitLibrary, Shared/Decompression/Snip.Decompression.UnitTests, Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Input/Decompression, Original/Csvkit/Snip.Csvkit.Arguments.UnitTests/Input/Decompression]
requirement: none
created: 2026-12-22
completed: 2026-12-24
---
# BL-526 — Port the xz Delta and branch (BCJ) filters for csvkit's .xz input

## Goal

A csvkit tool reads a `.xz` file whose blocks use the Delta filter (ID 0x03) or a branch filter (x86, PowerPC, IA-64, ARM, ARM-Thumb, SPARC, ARM64, RISC-V: IDs 0x04 to 0x0B) before LZMA2, instead of raising `NotImplementedError`.

## Context

BL-236 decodes blocks that use LZMA2 alone; `XzBlockHeader.ReadFilters` in `Snip.Decompression` (BL-603, ADR-0234) throws `CompressedDataException.UnsupportedFilter` for the others, which csvkit turns into `NotImplementedError`. Port them from liblzma 5.8.4's `src/liblzma/delta/` and `src/liblzma/simple/` (0BSD, recorded in `Documentation/Product/Upstreams/Csvkit.md`). A filter works on the decoded bytes, so it can change each segment `Lzma2Decoder` gives in `XzDecoder.DecodeBlock`, before the integrity check. A segment can be the window that later matches copy from: filter a copy. Python reads these files through `lzma.open`. Few CSV files use them. ADR-0091 names the gap; update it.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: refused with a message, and hardly any CSV file is packed so. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- Unit tests decompress a fixture `xz` wrote with `--delta` and one with each branch filter, chained filters included.
- Unit tests pin `_lzma.LZMAError: Invalid or unsupported options` for a filter whose properties liblzma refuses.
- `XzStreamTests.Decode_DeltaOrBranchFilter_IsNotImplementedYet` is replaced and ADR-0091 no longer names the gap.
- Snip.Csvkit.Arguments.UnitLibrary meets the coverage and complexity gates.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): refused with a message, and hardly any CSV file is packed so.
