---
id: BL-964
title: Never take one file for another whose name is not UTF-8 in snip duplicates
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Duff/Snip.Duff.UnitLibrary, Original/Duff/Snip.Duff.UnitTests, Conformance/Duff/Snip.Conformance.Duff.IntegrationTests, Documentation/Product/Upstreams/Duff.md]
requirement: none
created: 2026-12-25
completed:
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

- [ ] A test on Linux pins the directory above: no duplicate is reported by `-r`, `-re`, `-rt` and `-r0`, nor when the names come as arguments or on standard input.
- [ ] A test pins the same with the two files holding the same text, and with a third copy named `ok`: `-re` never prints a name that belongs to another file than the one it means.
- [ ] A folder whose name is not UTF-8 beside one named with U+FFFD is covered in the same way.
- [ ] The page `Documentation/Product/Upstreams/Duff.md` says what happens to such a file until BL-963 is done.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-25: Created.
- 2026-12-25: Backlog -> Doing. Criteria at claim: a9e7b690 5c259cd4 dcc94b96 12d4ef19 45a3a303.
