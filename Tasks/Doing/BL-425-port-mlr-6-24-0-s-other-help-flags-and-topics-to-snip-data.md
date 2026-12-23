---
id: BL-425
title: Port mlr 6.24.0's other help flags and topics to snip data
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-176]
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerHelp.cs, Original/Miller/Snip.Miller.UnitTests/MillerHelpTests.cs]
requirement: none
created: 2026-12-18
completed:
---
# BL-425 — Port mlr 6.24.0's other help flags and topics to snip data

## Goal

snip data -L, -f, -F, -k, -K, the colour lists, help topics and the other help terminals print mlr 6.24.0's bytes.

## Context

BL-176 ported --version, --bare-version, -h/--help, -l, version, help, help verb and verb --help. The rest answer 'snip data: mlr X is not yet ported from Miller.' with exit 2 (MillerHelp, ADR-0168). Measure each with the pinned mlr 6.24.0, using timeout and </dev/null (mlr -L waits on stdin otherwise). help verb on an unported verb prints the earlier usages and then exits 2: fold it in once the verb lands. Split this task if the function help (-f, -F, -k, -K) needs its own library.

## Acceptance criteria

- [ ] snip data -L, -f, -F, -k, -K and help topics each give mlr 6.24.0's stdout and exit code, pinned by unit tests.

## Notes

## Log

- 2026-12-18: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 5e73c001.
