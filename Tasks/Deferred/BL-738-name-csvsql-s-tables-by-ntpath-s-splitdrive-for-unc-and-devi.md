---
id: BL-738
title: Name csvsql's tables by ntpath's splitdrive for UNC and device paths on Windows
priority: Low
assignee: Claude
pipeline: direct
depends-on: []
touches: [Original/Csvkit/Snip.Csvkit.Agatesql.UnitLibrary/Naming/CsvsqlTableNames.cs, Original/Csvkit/Snip.Csvkit.Agatesql.UnitTests/Naming/CsvsqlTableNamesTests.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-738 — Name csvsql's tables by ntpath's splitdrive for UNC and device paths on Windows

## Goal

On Windows, csvsql names a table by exactly what `ntpath.basename` leaves of a UNC share or `\\?\` and `\\.\` device path.

## Context

Found by BL-477. `CsvsqlTableNames.BaseName` in `Original/Csvkit/Snip.Csvkit.Agatesql.UnitLibrary/Naming` removes only an `X:` drive, so `\\srv\one.csv` gives `one` where CPython 3.14.11's `ntpath.basename` gives an empty name: the whole path is the drive. Such a path rarely opens as a file, so the difference is seldom seen. `NtPath.Split` in `Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Common/WindowsArgumentExpansion` ports the full rule and is public since BL-477; csvstack uses it, but Snip.Csvkit.Agatesql does not reference Snip.Csvkit.Arguments, so decide between a reference and extending `BaseName`; widen `touches` for a reference. `CsvstackStackerTests` holds measured names to reuse.

## Acceptance criteria

- [ ] Unit tests in `CsvsqlTableNamesTests` pin, with the platform given as a parameter, an empty name for `\\srv\one.csv` and `\\?\C:one.csv` on Windows, and `one` for `\\srv\share\one.csv` and `\\?\C:\d\one.csv`.
- [ ] Snip.Csvkit.Agatesql.UnitLibrary meets the coverage and complexity gates.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
