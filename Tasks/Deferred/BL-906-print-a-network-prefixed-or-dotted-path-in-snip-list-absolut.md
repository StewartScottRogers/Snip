---
id: BL-906
title: Print a network, prefixed or dotted path in snip list --absolute as eza does
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Eza/Snip.Eza.UnitLibrary/Listing/EzaListedEntries.cs, Original/Eza/Snip.Eza.UnitTests/Listing/EzaListedEntriesTests.cs]
requirement: none
created: 2026-12-24
completed:
---
# BL-906 — Print a network, prefixed or dotted path in snip list --absolute as eza does

## Goal

`snip list --absolute` prints on Windows the paths the pinned eza prints for a network path, a path with a `\\?\` or `\\.\` prefix, a drive alone and a name with dots or spaces after it.

## Context

Measured with eza 0.23.5 in BL-887 (never read its source, ADR-0003). `EzaListedEntries` builds these with `Path.GetFullPath` and puts `\\?\` before whatever it gets:
- `--absolute=follow \\?\C:\Windows\Web`: eza `\\?\C:\Windows\Web\4K`; snip `\\?\\\?\C:\Windows\Web\4K`. The same for a `\\.\C:\` path, which eza also prints with `\\?\`.
- `--absolute=follow \\localhost\C$\Windows\Web`: eza `\\?\UNC\localhost\C$\Windows\Web\4K`; snip `\\?\\\localhost\...`.
- `--absolute shop.` and `--absolute "shop/a.csv "`: eza keeps the dot and the space; snip drops them.
- `--absolute C:`: eza `C:Users`; snip `C:\Users`.

## Acceptance criteria

- [ ] Differential tests on Windows compare each path above under `--absolute` and `--absolute=follow` byte for byte.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
