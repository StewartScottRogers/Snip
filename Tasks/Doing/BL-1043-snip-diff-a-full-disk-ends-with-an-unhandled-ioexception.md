---
id: BL-1043
title: snip diff > a full disk ends with an unhandled IOException
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Diff/Snip.Diff.UnitLibrary, Original/Diff/Snip.Diff.UnitTests, Shared/StandardStreams]
requirement: none
created: 2026-12-31
completed:
---
# BL-1043 — snip diff > a full disk ends with an unhandled IOException

## Goal

`snip diff`, and any other command writing through `Snip.StandardStreams`, ends with a message and exit code 2 when its standard output cannot be written, not with a crash.

## Context

Found in BL-1035 on Linux: `snip diff a b > /dev/full` aborts (exit code 134) with an unhandled `System.IO.IOException: No space left on device` from `Shared/StandardStreams/Snip.StandardStreams.UnitLibrary/UnixStandardDescriptor.cs`. It does so with and without `-l`. Other commands were not tried. Measure what the pinned upstreams write first.

## Acceptance criteria

- [ ] With standard output on `/dev/full`, `snip diff` ends with exit code 2 and the words the pinned diff writes, and no .NET stack trace.

## Notes

## Log

- 2026-12-31: Created.
- 2026-12-31: Backlog -> Doing. Criteria at claim: d267a5b9.
