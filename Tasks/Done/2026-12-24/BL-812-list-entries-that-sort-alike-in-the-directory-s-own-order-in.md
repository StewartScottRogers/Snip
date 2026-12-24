---
id: BL-812
title: List entries that sort alike in the directory's own order in snip list on Windows, and reverse FILE arguments that sort alike under -r
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Eza/Snip.Eza.UnitLibrary/Listing/EzaListingWriter.cs, Original/Eza/Snip.Eza.Tree.UnitLibrary, Original/Eza/Snip.Eza.Tree.UnitTests, Original/Eza/Snip.Eza.UnitTests/EzaDirectoryOrderTests.cs, Conformance/Eza/Snip.Conformance.Eza.IntegrationTests/EzaDifferentialTests.cs]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-812 — List entries that sort alike in the directory's own order in snip list on Windows, and reverse FILE arguments that sort alike under -r

## Goal

On Windows `snip list` prints entries that sort alike in the order the directory holds them, as eza does. With `-r`, FILE arguments that sort alike are listed in reverse on every platform.

## Context

eza is EUPL-1.2: never read its source; measure the pinned eza 0.23.5 binary. BL-644 did this for Linux and macOS and kept Windows output as it was (ADR-0344). Measured on Windows over NTFS: `eza -1 -a -s none .` and `-s size` over files of one size print `a a-b a.b b B1 c.txt Mike zeta [x] _u`, the order the directory gives; snip prints ordinal name order, `B1 Mike [x] _u a a-b a.b b c.txt zeta`. `FileSystemDirectorySource.InListingOrder` holds the Windows sort. ADR-0344 and `ReadEntries_OnWindows_SortsByName` state the present order. `eza -T -s none -r .` prints that order reversed, and `-R -r` walks into tied directories in reverse, on Windows too: `EzaWalkOptions.ReversesTies`, false only on Windows, can then go.

FILE arguments that tie are also affected, on every platform (measured on Linux, in a directory of one-byte files and empty directories): `eza -1 -s none -r f3 f1 f2` prints `f2 f1 f3`, reversed, and so do `-d` and `-T`; snip prints `f3 f1 f2`. `EzaListingWriter.Sorted` orders them.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only the order of entries that compare as equal differs. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- The differential test `EntriesThatSortAlikeOnUnix_KeepTheDirectorysOrder_MatchesEza` also runs on Windows, renamed to suit, and passes against the pinned eza there.
- A unit test on Windows shows `-s none` and `-s size` over entries of one size print the order the directory gives.
- A unit test and a differential case show FILE arguments that sort alike reversed by `-r`, with `-1`, `-d` and `-T`.
- dotnet build is clean, the fast tests are green, and Measure-CodeQuality.ps1 on every changed library passes every gate.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only the order of entries that compare as equal differs.
