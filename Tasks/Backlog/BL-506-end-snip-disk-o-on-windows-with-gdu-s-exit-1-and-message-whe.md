---
id: BL-506
title: End snip disk -o - on Windows with gdu's exit 1 and message when the reader of its output has gone
priority: Low
assignee: Claude
pipeline: direct
depends-on: [BL-492]
touches: [Original/Gdu/Snip.Gdu.UnitLibrary, Original/Gdu/Snip.Gdu.UnitTests]
requirement: none
created: 2026-12-22
completed:
---
# BL-506 — End snip disk -o - on Windows with gdu's exit 1 and message when the reader of its output has gone

## Goal

On Windows `snip disk -n -o - dir`, piped to a program that stops reading, exits 1 with gdu's message.

## Context

Found by BL-492. The pinned gdu, exporting a directory of 4,000 long names with `-n -o - many` to a reader that takes one byte, exits 1 on Windows with `Error: scanning dir: write /dev/stdout: The pipe has been ended.` on standard error; every other gdu output exits 0 there. `snip` exits 0 and says nothing: `ClosedOutputPipe` in Snip.Console knows the command but not its options (ADR-0184). `Snip.StandardStreams`' `OutputPipeClosedException` is an `IOException` with the system's own words as its message, so the port can catch it around the export. Off Windows gdu dies of SIGPIPE, and `snip disk` already ends with 141.

## Acceptance criteria

- [ ] A unit test in Snip.Gdu.UnitTests pins the message and exit 1 for an export whose writer fails with an `IOException` on Windows, and that off Windows the exception reaches the host.
- [ ] The command above, run on Windows, gives gdu's exit code and message; the bytes are recorded here.

## Notes

## Log

- 2026-12-22: Created.
