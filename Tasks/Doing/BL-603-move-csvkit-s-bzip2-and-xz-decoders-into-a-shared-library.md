---
id: BL-603
title: Move csvkit's bzip2 and xz decoders into a shared library
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Shared/Decompression, Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary, Original/Csvkit/Snip.Csvkit.Arguments.UnitTests, Snip.slnx, CLAUDE.md]
requirement: none
created: 2026-12-22
completed:
---
# BL-603 — Move csvkit's bzip2 and xz decoders into a shared library

## Goal

The hand-built bzip2, xz and LZMA decoders live in a library in Shared/, so csvkit and gdu can both use them.

## Context

BL-236 built them in Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Input/Decompression, and ADR-0004 forbids gdu to reference them there. gdu needs them for tar.bz2 and tar.xz (ADR-0215). Csvkit gives them the whole file and expects Python's error texts; gdu needs a stream read a block at a time, a cap on the xz dictionary, and only to know that the data is damaged. Settle an interface that serves both, keep Python's texts in csvkit, and use the new-project skill. BL-526 changes the same decoders.

## Acceptance criteria

- [ ] The decoders and their tests are in a Shared/ library, and no copy is left under Original/Csvkit.
- [ ] A bzip2 or xz file can be decompressed as a stream, without holding all its output in memory, and a test shows it.
- [ ] snip csv's answers for .bz2 and .xz input, whole and damaged, are unchanged: its existing tests pass unedited but for namespaces.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 294b679e b3ca6adf 4502c91f 96de3cbe.
