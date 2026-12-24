---
id: BL-905
title: Keep a byte order mark in the file snip search --in reads as rg does
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Ripgrep/Snip.Ripgrep.UnitLibrary/InputFile.cs, Original/Ripgrep/Snip.Ripgrep.UnitTests]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-905 — Keep a byte order mark in the file snip search --in reads as rg does

## Goal

`snip search --in FILE` treats a byte order mark at the start of the file as rg 16 does.

## Context

Measured on Windows in BL-886 with a file that holds a mark, `shop/a.csv` and `shop/b.csv` in CR LF lines: `rg --sort path -l x --in FILE` reports `rg: <mark>shop/a.csv: IO error for operation on <mark>shop/a.csv: The system cannot find the path specified. (os error 3)` and exits 2; snip searches both files and exits 0. With `--in -` the two agree. `InputFile.ReadText` uses `File.ReadAllText`, which drops the mark. It also reads other files, so check `-f` and `--in0` against rg too.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: snip searches the files that were meant, where rg cannot find the first. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- A differential test compares `--in`, `--in0` and `-f` with a file that starts with a byte order mark, byte for byte, and a unit test covers each change.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for Snip.Ripgrep.UnitLibrary.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): snip searches the files that were meant, where rg cannot find the first.
