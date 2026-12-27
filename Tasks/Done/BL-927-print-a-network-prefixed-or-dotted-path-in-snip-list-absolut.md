---
id: BL-927
title: Print a network, prefixed or dotted path in snip list --absolute as eza does
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Eza/Snip.Eza.UnitLibrary, Original/Eza/Snip.Eza.UnitTests/Listing, Original/Eza/Snip.Eza.Tree.UnitLibrary, Original/Eza/Snip.Eza.Tree.UnitTests/EzaChildPathTests.cs, Conformance/Eza/Snip.Conformance.Eza.IntegrationTests/EzaAbsolutePathDifferentialTests.cs, Documentation/Planning/Decisions/ADR-0493-snip-list-makes-a-windows-path-absolute-from-its-text-as-eza-does.md]
requirement: none
created: 2026-12-24
completed: 2026-12-26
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

- [x] Differential tests on Windows compare each path above under `--absolute` and `--absolute=follow` byte for byte.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Notes

- 2026-12-24 (BL-928): Raised from Low to Normal, because it meets the rule of ADR-0395: under `--absolute=follow` a network share, which is ordinary on Windows, comes out as a path Windows cannot open, without a message. BL-802, now closed, also measured a share under `-d`: for `\\server\share` eza prints `\\server\share\`, and `\\?\UNC\server\share` with `--absolute=follow`.
- 2026-12-26: `--absolute` takes an optional value, so the paths were measured with `--absolute=on` and `=follow`. Touches widened: the paths are made in a new `EzaWindowsPath`, and `-R`, `-T` and `-aa` below a drive alone (`C:`) read the drive's root instead of its working directory, fixed with `EzaChildPath` (ADR-0493). Left and noted in `KnownDifferences.txt`: `=follow` and `--hyperlink` keep the case of names as typed.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Meets the rule of ADR-0395, so Normal; see Notes (BL-928).
- 2026-12-26: Backlog -> Doing. Criteria at claim: a01efef4 8374a2f7.
- 2026-12-26: Doing -> Done. snip list --absolute prints network, prefixed, dotted and drive-relative Windows paths as eza does (ADR-0493)
