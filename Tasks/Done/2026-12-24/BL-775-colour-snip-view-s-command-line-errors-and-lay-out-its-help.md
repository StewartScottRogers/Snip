---
id: BL-775
title: Colour snip view's command line errors and lay out its help to the terminal's width
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.Options.UnitLibrary, Original/Bat/Snip.Bat.UnitLibrary, Original/Bat/Snip.Bat.UnitTests]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-775 — Colour snip view's command line errors and lay out its help to the terminal's width

## Goal

At a terminal, snip view colours clap's errors and lays its help and cache help out to the terminal's width, as bat 0.27.0 does.

## Context

Measured on 2026-12-23 (BL-555): when standard output and error are both terminals and NO_COLOR is not set, bat colours the error for an unknown option or a bad value; below 100 columns the short and long help and the cache help are wrapped to the width and their columns change. snip view prints the texts bat has without a terminal (BatInformationTexts). ADR-0319 lists both as differences.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only the colour of errors and the layout of the help differ. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- Unit tests pin a coloured error for an unknown option and for a bad value, and the plain one with NO_COLOR, against what bat wrote.
- The help at 40 and 80 columns is byte for byte what bat writes to a pseudo-terminal of that width.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only the colour of errors and the layout of the help differ.
