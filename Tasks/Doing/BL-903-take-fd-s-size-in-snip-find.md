---
id: BL-903
title: Take fd's --size in snip find
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fd/Snip.Fd.Options.UnitLibrary, Original/Fd/Snip.Fd.Options.UnitTests, Original/Fd/Snip.Fd.Filters.UnitLibrary, Original/Fd/Snip.Fd.Filters.UnitTests]
requirement: none
created: 2026-12-24
completed:
---
# BL-903 — Take fd's --size in snip find

## Goal

`snip find` takes fd 10.5.2's `-S`/`--size`.

## Context

Noticed by Snippy: `snip find --sise 1k x .` suggests `--size`, as fd does, but `--size` answers `not yet ported from fd`. No task on the board covered it. fd reads `[+-]NUM[UNIT]`, takes the option several times, and has units in powers of 1000 (`k`) and of 1024 (`ki`).

## Acceptance criteria

- [ ] Differential tests compare `-S` and `--size` with fd 10.5.2: `+`, `-` and exact, each unit in both cases, several at once, folders and links, 0, sizes past 64 bits, and each malformed value with its message and exit code.
- [ ] Notes list every other option in `FdOptionCatalogue` that is still not ported, each with its task; one without a task gets one.
- [ ] Fd.md and `snip --ai-help find` describe the option.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 28beb271 2e74e2e0 5f014965 8374a2f7.
