---
id: BL-603
title: Move csvkit's bzip2 and xz decoders into a shared library
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Documentation/Product/Upstreams/Csvkit.md, Shared/Decompression, Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary, Original/Csvkit/Snip.Csvkit.Arguments.UnitTests, Snip.slnx, CLAUDE.md, Directory.Build.props, DarkFactory/LaneRules.md, .claude/skills/new-project/SKILL.md, Documentation/Planning/Decisions/ADR-0234-bzip2-and-xz-are-decoded-as-streams-in-the-shared-snip-decompression.md, Documentation/Planning/Decisions/README.md, Tasks/Backlog/BL-526-port-the-xz-delta-and-branch-bcj-filters-for-csvkit-s-xz-inp.md]
requirement: none
created: 2026-12-22
completed: 2026-12-22
---
# BL-603 — Move csvkit's bzip2 and xz decoders into a shared library

## Goal

The hand-built bzip2, xz and LZMA decoders live in a library in Shared/, so csvkit and gdu can both use them.

## Context

BL-236 built them in Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Input/Decompression, and ADR-0004 forbids gdu to reference them there. gdu needs them for tar.bz2 and tar.xz (ADR-0215). Csvkit gives them the whole file and expects Python's error texts; gdu needs a stream read a block at a time, a cap on the xz dictionary, and only to know that the data is damaged. Settle an interface that serves both, keep Python's texts in csvkit, and use the new-project skill. BL-526 changes the same decoders.

## Acceptance criteria

- [x] The decoders and their tests are in a Shared/ library, and no copy is left under Original/Csvkit.
- [x] A bzip2 or xz file can be decompressed as a stream, without holding all its output in memory, and a test shows it.
- [x] snip csv's answers for .bz2 and .xz input, whole and damaged, are unchanged: its existing tests pass unedited but for namespaces.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

- `touches` widened: the shared layer must be allowed in `Directory.Build.props` and named in the layout lists; `Csvkit.md` says where the notices are (BL-304, which held it, is done); BL-526 names files that moved.
- ADR-0234 settles the interface: a decoder gives one stream as segments, and the port decides what follows a stream and how errors read. Csvkit keeps Python's rules and texts in `Input/Decompression`.
- `CsvkitInputFileTests` and `CompressedFileTests` changed only in their `using` lines. 23,969 whole, cut, changed and joined files gave the same answer through `CsvkitInputFile` before and after the move.
- One answer can differ, read from the code and not tested: an xz index that disagrees with the blocks and is also cut off is now `EOFError`, not corrupt data (ADR-0234).

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 294b679e b3ca6adf 4502c91f 96de3cbe.
- 2026-12-22: Doing -> Done. bzip2, xz and lzma decode as bounded streams in Shared/Decompression; snip csv reads .bz2 and .xz through it with the same answers
