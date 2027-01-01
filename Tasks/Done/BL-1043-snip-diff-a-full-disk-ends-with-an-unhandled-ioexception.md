---
id: BL-1043
title: snip diff > a full disk ends with an unhandled IOException
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Shared/StandardStreams, Hosts/Snip/Snip.Console, Hosts/Snip/Snip.Console.UnitTests, Documentation/Planning/Decisions, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-31
completed: 2026-12-31
---
# BL-1043 — snip diff > a full disk ends with an unhandled IOException

## Goal

`snip diff`, and any other command writing through `Snip.StandardStreams`, ends with a message and exit code 2 when its standard output cannot be written, not with a crash.

## Context

Found in BL-1035 on Linux: `snip diff a b > /dev/full` aborts (exit code 134) with an unhandled `System.IO.IOException: No space left on device` from `Shared/StandardStreams/Snip.StandardStreams.UnitLibrary/UnixStandardDescriptor.cs`. It does so with and without `-l`. Other commands were not tried. Measure what the pinned upstreams write first.

## Acceptance criteria

- [x] With standard output on `/dev/full`, `snip diff` ends with exit code 2 and the words the pinned diff writes, and no .NET stack trace.

## Notes

- `touches` widened and Diff dropped (no other task in Doing): every command crashed, and only the console host gives a command the real descriptor, so one catch there covers them all (ADR-0598).
- Measured on Linux with standard output on `/dev/full` for every command and pinned upstream; diff 3.12 says `diff: standard output: No space left on device` and exits 2. The others keep their upstream's exit code (0, 1, 2 or 120), not 2.
- Standard error that cannot be written is now dropped too; it crashed before. A broken pipe ends as before (compared, both builds).
- `snip search` catches the failure itself and stays quiet: BL-1044.

## Log

- 2026-12-31: Created.
- 2026-12-31: Backlog -> Doing. Criteria at claim: d267a5b9.
- 2026-12-31: Doing -> Done. Every command ends with its upstream's words and exit code when standard output cannot be written; snip diff with exit code 2 (ADR-0598). snip search's quiet search is BL-1044.
