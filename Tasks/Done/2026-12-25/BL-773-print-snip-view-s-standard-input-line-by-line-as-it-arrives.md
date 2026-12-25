---
id: BL-773
title: Print snip view's standard input line by line as it arrives
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.UnitLibrary, Original/Bat/Snip.Bat.UnitTests, Original/Bat/Snip.Bat.Paging.UnitLibrary, Original/Bat/Snip.Bat.Paging.UnitTests, Original/Bat/Snip.Bat.Options.UnitLibrary/BatOptions.cs, Conformance/Bat, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Product/Upstreams/Bat.md, Documentation/Planning/Decisions, Hosts/Api/Snip.Api.UnitLibrary/SnipClient.cs, Shared/Cancellation/Snip.Cancellation.UnitLibrary/CLAUDE.md]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-773 — Print snip view's standard input line by line as it arrives

## Goal

snip view prints each line of standard input when it arrives, as bat 0.27.0 does, so a pipe that never ends can be followed.

## Context

Measured on 2026-12-23 (BL-555): with a line written, a pause of a second and another line, bat -pp --color=always writes the first line before the second is there. snip view reads all of standard input first, so tail -f file | snip view shows nothing. bat still reads ahead to choose the syntax and to see whether the content is binary: measure how much.

## Acceptance criteria

- [x] A unit test with an input that hands over one line at a time sees each line printed before the next is asked for.
- [x] Cancelling the call while it waits for input ends the run.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- Touches widened: the lines are split in Snip.Bat.Paging, and the rest are doc comments, documents and list lines. No other task in Doing names them.
- bat reads ahead no more than the first read or the first line; the whole measurement is in Bat.md, "Standard input as it arrives", the decisions in ADR-0432.
- Fixed on the spot, in the same code: `-u` prints pieces, a second `-` goes on after `-r`, and input that cannot be read is reported instead of ending snip with an exception.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 20d00b70 a9cd0fdc 45a3a303.
- 2026-12-24: Doing -> Done. snip view prints each line of standard input as it arrives, stops reading after -r as bat 0.27.0 does, and ends when it is cancelled while it waits.
