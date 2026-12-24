---
id: BL-855
title: Match a gitignore pattern without an anchor against a path's last names in snip disk as gdu does
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/Filters, Original/Gdu/Snip.Gdu.Scanner.UnitTests/Filters, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduIgnoreFileDifferentialTests.cs]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-855 — Match a gitignore pattern without an anchor against a path's last names in snip disk as gdu does

## Goal

`snip disk -G` leaves out exactly the directories gdu 6.0.0 leaves out when a pattern holds a class, and takes little longer when the file has thousands of patterns.

## Context

Found by BL-671. gdu 6.0.0 matches a pattern without an anchor, `**` or a backslash against the last names of the path (`internal/ignore/pattern.go` and `gitignoreTail` in `internal/common/gitignore.go`, MIT), and only the others with one regular expression. snip makes a regular expression of all of them. Measured on Windows:

- `x[!a]keep` in a `-G` file, with the directory `t2/x/keep`: gdu keeps the directory, snip leaves it out, as the class matches the separator.
- 5,000 patterns such as `name1*` over 300 directories took gdu 0.4 seconds and snip 4.6 (Release).

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: a negated class beside a separator is rare in an ignore file, and thousands of patterns take seconds. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- A differential case with `x[!a]keep` and a directory `x/keep` matches gdu on Windows and on Linux.
- Single names and `*suffix` patterns are matched without a regular expression, and unit tests pin which patterns go which way.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): a negated class beside a separator is rare in an ignore file, and thousands of patterns take seconds.
