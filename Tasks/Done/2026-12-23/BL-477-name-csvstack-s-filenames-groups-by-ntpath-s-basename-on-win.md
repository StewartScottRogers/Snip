---
id: BL-477
title: Name csvstack's --filenames groups by ntpath's basename on Windows
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Original/Csvkit/Snip.Csvkit.Csvstack.UnitLibrary/CsvstackStacker.cs, Original/Csvkit/Snip.Csvkit.Csvstack.UnitLibrary/CsvstackTool.cs, Original/Csvkit/Snip.Csvkit.Csvstack.UnitLibrary/CLAUDE.md, Original/Csvkit/Snip.Csvkit.Csvstack.UnitTests, Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Common/WindowsArgumentExpansion/NtPath.cs]
requirement: none
created: 2026-12-21
completed: 2026-12-23
---
# BL-477 — Name csvstack's --filenames groups by ntpath's basename on Windows

## Goal

On Windows, `snip csv csvstack --filenames data\*.csv` names each group `one.csv`, as csvkit 2.2.0 does, not `data\one.csv`.

## Context

Found by BL-224: on Windows `snip csv` now expands wildcards, whose matches are joined with `\` (ADR-0175), so backslash paths are common. `CsvstackStacker.Basename` splits only at `/`; csvkit calls `os.path.basename`, which on Windows is `ntpath`'s and also splits at `\` and after a drive or UNC share. `NtPath.Split` in `Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Common/WindowsArgumentExpansion` ports it but is internal; `CsvsqlTableNames` in Snip.Csvkit.Agatesql has its own port taking the platform as a parameter.

## Acceptance criteria

- [x] Unit tests pin the group name of `data\one.csv` and `C:one.csv` as `one.csv` on Windows, and unchanged elsewhere, with the platform given as a parameter.
- [x] Snip.Csvkit.Csvstack.UnitLibrary meets the coverage and complexity gates.

## Notes

- `touches` widened: `CsvstackTool.cs` passes the platform, its `CLAUDE.md` described the POSIX-only rule, and `NtPath.Split` in Snip.Csvkit.Arguments became public so csvstack reuses that port instead of adding another. No other task in Doing named these files.
- Measured with CPython 3.14.11 on Linux (`ntpath.basename`, `posixpath.basename`), and end to end with csvkit 2.2.0 run there with its `os.path` set to each of the two, with and without `-H`.
- A UNC share or a device path without a root (`\\srv\one.csv`, `\\?\C:one.csv`) has an empty group name, as `ntpath` gives. An alternate data stream keeps its `:stream`.
- BL-738 covers the same difference in csvsql's table names.

## Log

- 2026-12-21: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: a9e42c6d f031e221.
- 2026-12-23: Doing -> Done. csvstack --filenames names groups by ntpath's basename on Windows and posixpath's elsewhere.
