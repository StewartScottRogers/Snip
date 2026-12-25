---
id: BL-944
title: Show control characters in file names as text when snip duplicates writes to a terminal
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-732]
touches: [Original/Duff/Snip.Duff.Verification.UnitLibrary, Original/Duff/Snip.Duff.Verification.UnitTests, Original/Duff/Snip.Duff.UnitLibrary, Original/Duff/Snip.Duff.UnitTests, Conformance/Duff/Snip.Conformance.Duff.IntegrationTests, Documentation/Product/Upstreams/Duff.md, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-24
completed: 2026-12-25
---
# BL-944 — Show control characters in file names as text when snip duplicates writes to a terminal

## Goal

At a terminal, a file name cannot send `snip duplicates`'s user an escape sequence or forge a line. To a pipe or a file every byte stays duff's.

## Context

Decided in ADR-0415; found while deciding it (BL-732) by reading the code: `ClusterReport.WriteFiles` writes each path as it is, and nothing in the port asks whether the output is a terminal. duff has no release binary, so read duff 0.5.2's source (its licence is recorded) for whether it prints names raw too.

At a terminal, each control character of a name but a tab (C0, DEL, C1) is to be written as `snip find` writes it: `\x1B`, `\x0A`, `\x9B`. That goes for the report, also with `-e` and `-0`, and, when standard error itself is a terminal, for the paths in warnings and errors. The header of `-f` is the user's own text and stays. So do format and bidirectional characters.

## Acceptance criteria

- [x] With a fake terminal, unit tests pin a name with ESC, a line feed, DEL and U+009B in a cluster, with `-e` and with `-0`.
- [x] Unit tests pin that names keep every byte when the output is not a terminal, and that a `-f` header with ESC is unchanged at one.
- [x] A unit test pins a warning about such a path, with standard error a terminal and not one.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.
- [x] The line for this command in `KnownDifferences.txt` that names this task, and the page under `Documentation/Product/Upstreams`, say what now happens.

## Notes

- duff 0.5.2 prints names raw: read in `report_cluster` and `warning`, and measured at a pseudo-terminal on Linux.
- `touches` was widened after checking that no other task in Doing names these files: every warning goes through the new `DuffMessageWriter`, which the option parser and the path collector use, and `DuffTerminalDifferentialTests` (Linux, against duff) and `WindowsConsoleNamesTests` run at real pseudo-terminals.
- Arguments that an error quotes, as in `-d` and `-l`, are shown as text too (ADR-0415, rule 3).
- No shared library holds this text form: `snip find` has its own, which also escapes invisible characters, and a port may not use another port (ADR-0004).
- A name on Linux that is not UTF-8 is not found, before and after this task: BL-963. So its bytes reach no pipe yet.

## Log

- 2026-12-24: Created.
- 2026-12-25: Backlog -> Doing. Criteria at claim: d140d2d4 c02730e8 5c51b9df 45a3a303 4ee1942c.
- 2026-12-25: Doing -> Done. At a terminal, snip duplicates writes control characters in names and messages as text; output and standard error are asked about separately.
