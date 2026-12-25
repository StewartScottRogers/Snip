---
id: BL-819
title: Write snip data's held output sooner than after 16 million characters
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerOutput.cs, Original/Miller/Snip.Miller.UnitTests/MillerOutputTests.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-819 — Write snip data's held output sooner than after 16 million characters

## Goal

Several `snip data` runs in one process hold little output each, with the bytes and exit codes of mlr unchanged.

## Context

Found by BL-810. `MillerOutput.LargestHeldLength` is 16 million characters, and writing them makes a second copy: some 64 MB for each run. 16 MCP calls at once that each passed the limit of ADR-0348 took the server to 882 MB, against 436 MB for 16 `snip json` calls that returned as much as they may. Find out why so much is held (the order of records, printed text and errors, as mlr has it) and lower it as far as the order allows, or write the held text without the copy.

## Acceptance criteria

- [ ] A unit test pins the new longest held length, and the differential tests of `snip data` pass.
- [ ] The memory of 16 such calls at once is measured before and after and recorded in Notes.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-25: Backlog -> Doing. Criteria at claim: 06cbdbb6 08a485bc 45a3a303.
