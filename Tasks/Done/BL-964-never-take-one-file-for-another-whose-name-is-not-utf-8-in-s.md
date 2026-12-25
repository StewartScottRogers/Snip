---
id: BL-964
title: Never take one file for another whose name is not UTF-8 in snip duplicates
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Documentation/Planning/Decisions, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Original/Duff/Snip.Duff.UnitLibrary, Original/Duff/Snip.Duff.UnitTests, Conformance/Duff/Snip.Conformance.Duff.IntegrationTests, Documentation/Product/Upstreams/Duff.md]
requirement: none
created: 2026-12-25
completed: 2026-12-25
---
# BL-964 — Never take one file for another whose name is not UTF-8 in snip duplicates

## Goal

On Linux and macOS `snip duplicates` never opens, compares or names a file other than the one it found, so that `-e` cannot name a file that is no copy.

## Context

Split from BL-963, which waits for BL-744, because this part can lose data and needs no change to how names are written. Measured in BL-944: with `d/bad` + `FF` holding `1111`
and `d/bad` + U+FFFD holding `2222`, `snip duplicates -r d` reads the second file twice and reports two copies, and `-re` names it as the one to delete; duff 0.5.2 reports nothing.
.NET gives U+FFFD in the place of a byte that is not UTF-8, and `DiskDuffFileSystem` then opens the file of that other name.

Until BL-744 decides how the bytes are written, a name that is not UTF-8 cannot be printed so that it names only its own file. So such a file is left out with a warning that
says so, or it is compared but never printed as a name that could be another file's: decide which, and record it. `Shared/UnixPaths` (ADR-0297, ADR-0423) reads such names.

## Acceptance criteria

- [x] A test on Linux pins the directory above: no duplicate is reported by `-r`, `-re`, `-rt` and `-r0`, nor when the names come as arguments or on standard input.
- [x] A test pins the same with the two files holding the same text, and with a third copy named `ok`: `-re` never prints a name that belongs to another file than the one it means.
- [x] A folder whose name is not UTF-8 beside one named with U+FFFD is covered in the same way.
- [x] The page `Documentation/Product/Upstreams/Duff.md` says what happens to such a file until BL-963 is done.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- Decided in ADR-0447: a file whose name is not valid Unicode is left out with a warning, and so is a given path that holds U+FFFD. `NamesOutsideUtf8Tests` runs it on Linux.
- `touches` was widened for ADR-0447 and the line in `KnownDifferences.txt`; no other task in Doing names either but as a shared list.
- The other commands were measured on Linux. `snip find`, `snip search`, and `snip data`, `disk`, `view`, `json` and `csv` for arguments and working folders act on the wrong file: BL-968, BL-969, BL-967.
- Found the same as upstream, so no task: `snip fuzzy` with `execute`, `execute-silent` and `{}` takes the U+FFFD file, as fzf 0.76.0 does; `d` and `e` of `snip disk` on an imported report (`-f`), which holds U+FFFD, act on that file, as in gdu 6.0.0. On a scan `snip disk` refuses. `snip list` tells the files apart.
- Not checked: `snip csv` other than `csvcut`; the `split` verb of `snip data`; `snip list` with `-T`, `-R` or `--git`; options of `snip view`, `snip search` and `snip find` that name another file or folder (`-f`, `--ignore-file`, `--base-directory`); `snip disk` deleting or emptying a folder of a valid name that holds both files; a preview in `snip fuzzy`; `snip json` with `-f` or `-L`; and all of it on macOS.

## Log

- 2026-12-25: Created.
- 2026-12-25: Backlog -> Doing. Criteria at claim: a9e7b690 5c259cd4 dcc94b96 12d4ef19 45a3a303.
- 2026-12-25: Doing -> Done. snip duplicates leaves out, with a warning, a file whose name is or could be another file's (ADR-0447). 55 of 55 duff tests pass on Linux; quality gates and fast tests pass. Other commands: BL-967, BL-968, BL-969.
