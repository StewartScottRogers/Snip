---
id: BL-944
title: Show control characters in file names as text when snip duplicates writes to a terminal
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-732]
touches: [Original/Duff/Snip.Duff.Verification.UnitLibrary, Original/Duff/Snip.Duff.Verification.UnitTests, Original/Duff/Snip.Duff.UnitLibrary/DuffCommand.cs, Original/Duff/Snip.Duff.UnitLibrary/DuffMessages.cs, Original/Duff/Snip.Duff.UnitTests, Documentation/Product/Upstreams/Duff.md, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-24
completed:
---
# BL-944 — Show control characters in file names as text when snip duplicates writes to a terminal

## Goal

At a terminal, a file name cannot send `snip duplicates`'s user an escape sequence or forge a line. To a pipe or a file every byte stays duff's.

## Context

Decided in ADR-0415; found while deciding it (BL-732) by reading the code: `ClusterReport.WriteFiles` writes each path as it is, and nothing in the port asks whether the output is a terminal. duff has no release binary, so read duff 0.5.2's source (its licence is recorded) for whether it prints names raw too.

At a terminal, each control character of a name but a tab (C0, DEL, C1) is to be written as `snip find` writes it: `\x1B`, `\x0A`, `\x9B`. That goes for the report, also with `-e` and `-0`, and, when standard error itself is a terminal, for the paths in warnings and errors. The header of `-f` is the user's own text and stays. So do format and bidirectional characters.

## Acceptance criteria

- [ ] With a fake terminal, unit tests pin a name with ESC, a line feed, DEL and U+009B in a cluster, with `-e` and with `-0`.
- [ ] Unit tests pin that names keep every byte when the output is not a terminal, and that a `-f` header with ESC is unchanged at one.
- [ ] A unit test pins a warning about such a path, with standard error a terminal and not one.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.
- [ ] The line for this command in `KnownDifferences.txt` that names this task, and the page under `Documentation/Product/Upstreams`, say what now happens.

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-25: Backlog -> Doing. Criteria at claim: d140d2d4 c02730e8 5c51b9df 45a3a303 4ee1942c.
