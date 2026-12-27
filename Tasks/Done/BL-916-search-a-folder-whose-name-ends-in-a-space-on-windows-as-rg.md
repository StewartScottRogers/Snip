---
id: BL-916
title: Search and list a folder whose name ends in a space on Windows as rg and eza do
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Ripgrep/Snip.Ripgrep.UnitLibrary/Selecting, Original/Ripgrep/Snip.Ripgrep.UnitTests, Shared/Walk/Snip.Walk.UnitLibrary, Shared/Walk/Snip.Walk.UnitTests, Original/Eza/Snip.Eza.Tree.UnitLibrary/FileSystemDirectorySource.cs, Original/Eza/Snip.Eza.Tree.UnitTests, Original/Eza/Snip.Eza.UnitLibrary/Listing, Original/Eza/Snip.Eza.UnitTests, Original/Ripgrep/Snip.Ripgrep.UnitLibrary/RipgrepPathFiles.cs, Conformance/Ripgrep/Snip.Conformance.Ripgrep.IntegrationTests/RipgrepExactNameDifferentialTests.cs, Conformance/Eza/Snip.Conformance.Eza.IntegrationTests/EzaExactNameDifferentialTests.cs, Documentation/Planning/Decisions/ADR-0397-snip-find-opens-each-walked-entry-by-the-name-its-folder-lists-on-windows.md, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-24
completed: 2026-12-26
---
# BL-916 — Search and list a folder whose name ends in a space on Windows as rg and eza do

## Goal

On Windows `snip search` searches, and `snip list` lists, the files of a folder whose name ends in a space, as the pinned rg and eza do.

## Context

Measured in BL-904 with the pinned rg on Windows. The fixture has, made by `\\?\` paths: `a` (empty, 2001) beside `a.` (4 bytes, 2010), `b` (4 bytes, 2010) beside `b␠` (empty, 2001), and folders `e` (holds `one`) beside `e␠` (holds `two`). `␠` stands for a space at the end of a name.

| Arguments | rg | snip search |
|---|---|---|
| `--sort path . .` | ends in `.\e␠\two:22`, exit 0 | `rg: .\e␠\one: The system cannot find the file specified. (os error 2)`, exit 2 |
| `. e␠` | `e␠\two:22` | `e␠\one:1` |
| `--files e␠` | `e␠\two` | `e␠\one` |
| `--files --max-filesize 1 .` | `a`, `b␠`, `d\one`, `d.\one`, `e\one` | `a`, `a.`, `d\one`, `d.\one`, `e\one`, `e␠\one` |

Reading a file named on the command line is the same in both: `a.` reads `a`, and a folder `d.` reads `d`. Match that too. The walk asks `DiskWalkFileSystem.List` for `e␠` and .NET opens `e`; BL-915 needs the same change in `Snip.Walk`, so do that one first.

BL-917 asked the same for `snip list` and was merged into this task on 2026-12-24 (BL-928): .NET drops the space from the path in both, and snip then shows the files of the folder beside it. Measured in BL-904 on the same fixture by running the pinned eza (never read its source):

| Arguments | eza | snip list |
|---|---|---|
| `d. e␠` | `two` under `'e ':` | `one` |
| `-l --no-time e␠` | `-a--- 2 two` | `-a--- 1 one` |
| `-lR --no-time .`, `-T .`, `-lT --total-size .` | `two` under `e␠` | `one` |
| `--absolute=on -1 e␠` | `…\e␠\two` | `…\e␠\one` |

The sizes and times of `a.` and `b␠` are the neighbour's in eza and in snip, and so are the files of a folder named `d.`: keep that. `FileSystemDirectorySource` takes `Path.GetFullPath` of the folder, which drops the space.

## Acceptance criteria

- [x] A differential test on Windows compares each row above with the pinned rg.
- [x] A unit test in the changed library covers a folder whose name ends in a space.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.
- [x] A differential test on Windows compares each `snip list` row above with the pinned eza.

## Notes

- `touches` widened for `RipgrepPathFiles.cs` (which lists folders), the two new differential test files, ADR-0397's last line and
  `KnownDifferences.txt`. No other task in Doing named them.
- Measured with the pinned rg: it opens a walked file, and reads its times, by the plain path (`b␠` shows the text of `b`), and takes only
  its length from the folder's listing. It reads the ignore files of a root `e␠` from `e␠`.
- The `snip list` rows of the table already matched eza before this task (`FileSystemDirectorySource.EnumeratedPath`, tested by
  `EnumeratedPath_OnWindows_KeepsTheSpacesAndDotsWindowsWouldDrop`); only the differential test was added for them.

## Log

- 2026-12-24: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: d618bd8f cc576833 8374a2f7 56b830c5.
- 2026-12-26: Doing -> Done. snip search lists and searches a folder ending in a space as rg does and reads its ignore files; snip list already matched eza. Differential tests added for both.
