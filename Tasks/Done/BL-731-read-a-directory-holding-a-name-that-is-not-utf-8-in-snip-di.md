---
id: BL-731
title: Read a directory holding a name that is not UTF-8 in snip disk instead of dropping the whole directory
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary, Original/Gdu/Snip.Gdu.Scanner.UnitTests, Original/Gdu/Snip.Gdu.Analysis.UnitLibrary/NaturalOrder.cs, Original/Gdu/Snip.Gdu.Analysis.UnitTests/NaturalOrderTests.cs, Original/Gdu/Snip.Gdu.Storage.UnitLibrary, Original/Gdu/Snip.Gdu.Storage.UnitTests, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/Deletion/DeletionTarget.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/Actions/Deletion/DeletionTargetTests.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/FixtureTree.cs, Original/Gdu/Snip.Gdu.UnitTests/GduCommandTests.cs, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduNameDifferentialTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Planning/Decisions/ADR-0297-snip-disk-reads-names-by-their-bytes-on-linux-and-macos.md, Documentation/Planning/Decisions/README.md, Documentation/Product/Upstreams/Gdu.md]
requirement: none
created: 2026-12-23
completed: 2026-12-23
---
# BL-731 — Read a directory holding a name that is not UTF-8 in snip disk instead of dropping the whole directory

## Goal

`snip disk` lists and counts every entry of a directory on Linux and macOS when one entry's name is not valid UTF-8, as gdu does.

## Context

Found by BL-308, measured on Linux: a directory `z` holding `good` and a file named `bad` + byte FF. gdu lists both and writes the raw byte. `snip disk -np z` prints `gdu: cannot read directory '/w/z': open /w/z: no such file or directory`, lists nothing and exits 0, so the whole directory is missing from every total. `SystemScanFileSystem.ReadDirectory` enumerates `FileSystemInfo` objects; .NET decodes the byte to U+FFFD, so probably the later look-up of that name finds nothing and the exception drops the directory (check this). Writing the raw byte back needs more than this fix: keep that apart if it is large.

## Acceptance criteria

- [x] A test on Linux and macOS (excluded on Windows) shows that a directory holding a valid and an invalid name lists both, with their sizes in the total.
- [x] `snip disk -np` over that directory writes no error, and any remaining difference from gdu in the name's bytes is recorded in an ADR and `KnownDifferences.txt`.

## Notes

- The cause is as supposed: .NET looks the file up by a name with U+FFFD in it, finds nothing, and the exception drops the directory.
- `touches` widened: names must stay apart wherever they are ordered, stored or deleted (Analysis, Storage, Tui). No other task in Doing named these files; BL-737 holds only `GduTruncatedFile.cs`.
- APFS refuses a name that is not UTF-8, so on such a macOS disk the tests that need one end Inconclusive; the others run there.
- Filed: BL-738 (write the bytes), BL-739 (roots and patterns on the command line), BL-740 (delete by bytes). The stderr part of BL-598 is done here.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 12ffbdf5 53b4b6fa.
- 2026-12-23: Doing -> Done. snip disk reads names by their bytes on Linux and macOS (ADR-0297). Checked against the pinned gdu on Linux; macOS is left to CI. Writing the bytes back is BL-738.
