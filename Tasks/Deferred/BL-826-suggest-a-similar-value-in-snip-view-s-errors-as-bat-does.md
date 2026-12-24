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
completed:
---
# BL-826 — Suggest a similar value in snip view's errors, as bat does

## Goal

A bad value for an option with a fixed list of values gets bat 0.27.0's "tip: a similar value exists" line in snip view.

## Context

Found by BL-647. Measured on 2026-12-23 (Linux x64): `bat --color=neverX a.txt` ends its error with a blank line and `  tip: a similar value exists: 'never'`; snip view leaves both out. `BatSimilarArgument` already does this for option names.

## Acceptance criteria

- [ ] Unit tests pin the error with and without a similar value, as measured with the pinned bat.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
