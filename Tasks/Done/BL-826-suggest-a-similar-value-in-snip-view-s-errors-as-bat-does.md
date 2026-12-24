---
id: BL-826
title: Suggest a similar value in snip view's errors, as bat does
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.Options.UnitLibrary, Original/Bat/Snip.Bat.Options.UnitTests]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-826 — Suggest a similar value in snip view's errors, as bat does

## Goal

A bad value for an option with a fixed list of values gets bat 0.27.0's "tip: a similar value exists" line in snip view.

## Context

Found by BL-647. Measured on 2026-12-23 (Linux x64): `bat --color=neverX a.txt` ends its error with a blank line and `  tip: a similar value exists: 'never'`; snip view leaves both out. `BatSimilarArgument` already does this for option names.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only a tip in an error is missing. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- Unit tests pin the error with and without a similar value, as measured with the pinned bat.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only a tip in an error is missing.
