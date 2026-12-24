---
id: BL-799
title: Colour snip find's command line errors at a terminal as fd does
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fd/Snip.Fd.Options.UnitLibrary/FdUsageErrors.cs, Original/Fd/Snip.Fd.UnitLibrary/FdCommand.cs, Original/Fd/Snip.Fd.UnitLibrary/Help/FdInformationTexts.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-799 — Colour snip find's command line errors at a terminal as fd does

## Goal

When fd 10.5.2 colours a command line error, `snip find` prints the same bytes on standard error.

## Context

Measured on 2026-12-23 (BL-795) with the pinned fd on Windows and `CLICOLOR_FORCE=1`: for `--nope`, `error:` is bold red, the wrong argument
yellow, `tip:` and the suggestion green, `Usage:` bold and underlined, and the program name and the `--help` of the last line bold.
`snip find` prints these errors plain. `FdInformationTexts` already decides the colour of the help by clap's rule (ADR-0338), but for standard
output; whether standard error is a terminal is what counts here, which is still to be measured. Other errors (a missing or invalid value, a
conflict) were not measured in colour. BL-775 is the same work for `snip view`.

## Acceptance criteria

- [ ] Differential tests with `CLICOLOR_FORCE=1` compare an unknown option, a missing value, an invalid value, a conflict and an empty path with the pinned fd, byte for byte.
- [ ] A test at a terminal shows the colours are chosen by standard error, and that `NO_COLOR` turns them off.
- [ ] Measure-CodeQuality.ps1 passes every gate for the changed libraries.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
