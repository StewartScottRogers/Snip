---
id: BL-731
title: Read a directory holding a name that is not UTF-8 in snip disk instead of dropping the whole directory
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/SystemScanFileSystem.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/Unix, Original/Gdu/Snip.Gdu.Scanner.UnitTests]
requirement: none
created: 2026-12-23
completed:
---
# BL-731 — Read a directory holding a name that is not UTF-8 in snip disk instead of dropping the whole directory

## Goal

`snip disk` lists and counts every entry of a directory on Linux and macOS when one entry's name is not valid UTF-8, as gdu does.

## Context

Found by BL-308, measured on Linux: a directory `z` holding `good` and a file named `bad` + byte FF. gdu lists both and writes the raw byte. `snip disk -np z` prints `gdu: cannot read directory '/w/z': open /w/z: no such file or directory`, lists nothing and exits 0, so the whole directory is missing from every total. `SystemScanFileSystem.ReadDirectory` enumerates `FileSystemInfo` objects; .NET decodes the byte to U+FFFD, so probably the later look-up of that name finds nothing and the exception drops the directory (check this). Writing the raw byte back needs more than this fix: keep that apart if it is large.

## Acceptance criteria

- [ ] A test on Linux and macOS (excluded on Windows) shows that a directory holding a valid and an invalid name lists both, with their sizes in the total.
- [ ] `snip disk -np` over that directory writes no error, and any remaining difference from gdu in the name's bytes is recorded in an ADR and `KnownDifferences.txt`.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 12ffbdf5 53b4b6fa.
