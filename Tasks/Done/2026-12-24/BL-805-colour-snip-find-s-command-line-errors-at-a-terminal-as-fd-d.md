---
id: BL-805
title: Colour snip find's command line errors at a terminal as fd does
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fd/Snip.Fd.Options.UnitLibrary/FdUsageErrors.cs, Original/Fd/Snip.Fd.UnitLibrary/FdCommand.cs, Original/Fd/Snip.Fd.UnitLibrary/Help/FdInformationTexts.cs]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-805 — Colour snip find's command line errors at a terminal as fd does

## Goal

When fd 10.5.2 colours a command line error, `snip find` prints the same bytes on standard error.

## Context

Measured on 2026-12-23 (BL-795) with the pinned fd on Windows and `CLICOLOR_FORCE=1`: for `--nope`, `error:` is bold red, the wrong argument
yellow, `tip:` and the suggestion green, `Usage:` bold and underlined, and the program name and the `--help` of the last line bold.
`snip find` prints these errors plain. `FdInformationTexts` already decides the colour of the help by clap's rule (ADR-0338), but for standard
output; whether standard error is a terminal is what counts here, which is still to be measured. Other errors (a missing or invalid value, a
conflict) were not measured in colour. BL-775 is the same work for `snip view`.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only the colour of errors differs. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- Differential tests with `CLICOLOR_FORCE=1` compare an unknown option, a missing value, an invalid value, a conflict and an empty path with the pinned fd, byte for byte.
- A test at a terminal shows the colours are chosen by standard error, and that `NO_COLOR` turns them off.
- Measure-CodeQuality.ps1 passes every gate for the changed libraries.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only the colour of errors differs.
