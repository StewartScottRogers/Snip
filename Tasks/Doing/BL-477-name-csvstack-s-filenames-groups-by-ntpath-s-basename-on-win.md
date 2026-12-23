---
id: BL-477
title: Name csvstack's --filenames groups by ntpath's basename on Windows
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Original/Csvkit/Snip.Csvkit.Csvstack.UnitLibrary/CsvstackStacker.cs, Original/Csvkit/Snip.Csvkit.Csvstack.UnitTests]
requirement: none
created: 2026-12-21
completed:
---
# BL-477 — Name csvstack's --filenames groups by ntpath's basename on Windows

## Goal

On Windows, `snip csv csvstack --filenames data\*.csv` names each group `one.csv`, as csvkit 2.2.0 does, not `data\one.csv`.

## Context

Found by BL-224: on Windows `snip csv` now expands wildcards, whose matches are joined with `\` (ADR-0175), so backslash paths are common. `CsvstackStacker.Basename` splits only at `/`; csvkit calls `os.path.basename`, which on Windows is `ntpath`'s and also splits at `\` and after a drive or UNC share. `NtPath.Split` in `Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Common/WindowsArgumentExpansion` ports it but is internal; `CsvsqlTableNames` in Snip.Csvkit.Agatesql has its own port taking the platform as a parameter.

## Acceptance criteria

- [ ] Unit tests pin the group name of `data\one.csv` and `C:one.csv` as `one.csv` on Windows, and unchanged elsewhere, with the platform given as a parameter.
- [ ] Snip.Csvkit.Csvstack.UnitLibrary meets the coverage and complexity gates.

## Notes

## Log

- 2026-12-21: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: a9e42c6d f031e221.
