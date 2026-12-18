---
id: BL-400
title: Check snip csv's end-to-end tests against csvkit 2.2.0's own test files
priority: High
assignee: Claude
pipeline: port
depends-on: [BL-156]
touches: [Original/Csvkit/Snip.Csvkit.UnitTests/CsvkitCommandTests.cs]
requirement: none
created: 2026-12-18
completed:
---
# BL-400 — Check snip csv's end-to-end tests against csvkit 2.2.0's own test files

## Goal

Every end-to-end expectation in `CsvkitCommandTests` is traced to a line of csvkit 2.2.0's own test files or source, not to memory.

## Context

BL-156 pinned the outputs of all eleven tools on recreated `examples/dummy.csv` and `dummy3.csv` "as far as I recall" csvkit's tests, without re-reading them. CLAUDE.md forbids expected bytes written from memory. csvkit has no binary, so the oracle is csvkit 2.2.0's `tests/` and `examples/` (MIT, already recorded). Fetch them over HTTPS (reading is fine; never run Python).

## Acceptance criteria

- [ ] Each test case in `Original/Csvkit/Snip.Csvkit.UnitTests/CsvkitCommandTests.cs` cites the csvkit 2.2.0 test or source line its expected output comes from, and the fixture files match csvkit's `examples/` byte for byte.
- [ ] Any expectation that differed from csvkit's is corrected; if snip's output was then wrong, a failing test and a filed task record it (the Log lists both, or says none differed).

## Notes

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: fbda0d0e ec458674.
