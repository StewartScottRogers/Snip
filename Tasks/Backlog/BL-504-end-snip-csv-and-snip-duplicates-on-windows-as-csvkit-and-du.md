---
id: BL-504
title: End snip csv and snip duplicates on Windows as csvkit and duff do when the reader of their output has gone
priority: Low
assignee: Claude
pipeline: direct
depends-on: [BL-492]
touches: [Hosts/Snip/Snip.Console/ClosedOutputPipe.cs, Hosts/Snip/Snip.Console.UnitTests/ClosedOutputPipeTests.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-504 — End snip csv and snip duplicates on Windows as csvkit and duff do when the reader of their output has gone

## Goal

On Windows `snip csv` and `snip duplicates` end with the exit code and message of csvkit and duff once the program reading their output has gone.

## Context

BL-492 ended every command as its upstream does (ADR-0184), measured on the pinned binaries. csvkit and duff have none, so on Windows both keep exit 0, which is not measured. csvkit restores SIGPIPE's default where there is one, so off Windows 141 stands; on Windows Python raises OSError instead and csvkit's exception handler may print it. duff has no official Windows build.

## Acceptance criteria

- [ ] What csvkit at the pinned version does on Windows with `csvcut -c 1 big.csv | head -1` is measured and recorded in ADR-0184, and `ClosedOutputPipeTests` pins it.
- [ ] duff's answer is measured, on Linux at least, or ADR-0184 says why it cannot be.

## Notes

## Log

- 2026-12-22: Created.
