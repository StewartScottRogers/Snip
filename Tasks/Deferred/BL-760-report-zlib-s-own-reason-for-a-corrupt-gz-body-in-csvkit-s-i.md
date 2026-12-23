---
id: BL-760
title: Report zlib's own reason for a corrupt .gz body in csvkit's input layer
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-527]
touches: [Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Input/Decompression, Original/Csvkit/Snip.Csvkit.Arguments.UnitTests/Input/Decompression]
requirement: none
created: 2026-12-23
completed:
---
# BL-760 — Report zlib's own reason for a corrupt .gz body in csvkit's input layer

## Goal

A `.gz` file with a corrupt body ends in the `zlib.error` text Python prints, such as `invalid block type`.

## Context

`GzipFileDecoder` (BL-527, ADR-0091) inflates with `DeflateStream`, whose `InvalidDataException` does not say what zlib found, so snip
prints `zlib.error: Error -3 while decompressing data: invalid data` for every fault. Python prints zlib's `strm->msg` in its place.
A hand-built inflater would give the text, and would make the second pass that finds a body's end unnecessary. Confirm and record
zlib's licence before reading its `inflate.c`.

## Acceptance criteria

- [ ] A unit test for each message zlib's `inflate.c` gives for a raw deflate body pins snip's `zlib.error` text and cites the source.
- [ ] Snip.Csvkit.Arguments.UnitLibrary meets the coverage and complexity gates.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
