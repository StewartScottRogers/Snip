---
id: BL-927
title: Print a network, prefixed or dotted path in snip list --absolute as eza does
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Eza/Snip.Eza.UnitLibrary/Listing/EzaListedEntries.cs, Original/Eza/Snip.Eza.UnitTests/Listing/EzaListedEntriesTests.cs]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-927 — Print a network, prefixed or dotted path in snip list --absolute as eza does

## Goal

`snip list --absolute` prints on Windows the paths the pinned eza prints for a network path, a path with a `\\?\` or `\\.\` prefix, a drive alone and a name with dots or spaces after it.

## Context

Measured with eza 0.23.5 in BL-887 (never read its source, ADR-0003). `EzaListedEntries` builds these with `Path.GetFullPath` and puts `\\?\` before whatever it gets:
- `--absolute=follow \\?\C:\Windows\Web`: eza `\\?\C:\Windows\Web\4K`; snip `\\?\\\?\C:\Windows\Web\4K`. The same for a `\\.\C:\` path, which eza also prints with `\\?\`.
- `--absolute=follow \\localhost\C$\Windows\Web`: eza `\\?\UNC\localhost\C$\Windows\Web\4K`; snip `\\?\\\localhost\...`.
- `--absolute shop.` and `--absolute "shop/a.csv "`: eza keeps the dot and the space; snip drops them.
- `--absolute C:`: eza `C:Users`; snip `C:\Users`.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only rare forms of path show it. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- Differential tests on Windows compare each path above under `--absolute` and `--absolute=follow` byte for byte.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only rare forms of path show it.
