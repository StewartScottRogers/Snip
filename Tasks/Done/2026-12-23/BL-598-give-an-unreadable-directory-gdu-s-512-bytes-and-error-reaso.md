---
id: BL-598
title: Give an unreadable directory gdu's 512 bytes and error reason in snip disk
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-343]
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/DiskUsageTotals.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/DirectoryScanner.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/GoErrorText.cs, Original/Gdu/Snip.Gdu.Scanner.UnitTests, Original/Gdu/Snip.Gdu.Storage.UnitTests/ScanDatabaseTests.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/Actions/Deletion/StoredItemCheckTests.cs, Original/Gdu/Snip.Gdu.UnitTests/GduCommandTests.cs, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests, Documentation/Product/Upstreams/Gdu.md, Documentation/Planning/Decisions/ADR-0043-gdu-scanner-tree-model-file-system-seam-and-filter-seam.md, Documentation/Planning/Decisions/ADR-0214-snip-disk-follows-a-link-given-as-a-root-and-reports-broken-links-as-gdu-does.md]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-598 — Give an unreadable directory gdu's 512 bytes and error reason in snip disk

## Goal

`snip disk` lists a directory it cannot read with 512 bytes, and words the reason on stderr, as gdu 6.0.0 does.

## Context

Measured by BL-343 (2026-12-22, pinned gdu 6.0.0, an empty `--config-file`; `lk/no` has mode 000 and the user is not root; `v/rel` links to a file and `d` is a directory):
- `gdu -npa lk` on Linux prints `!     512 B /no` and, on stderr, `gdu: cannot read directory '/w/lk/no': Permission denied`. Snip prints `!       0 B /no` and `...: open /w/lk/no: permission denied`.
- `gdu -npa v/rel d` on Linux prints `!     512 B /w/v/rel` and `gdu: cannot read directory '/w/v/rel': Not a directory`; Snip prints 0 B and `readdirent /w/v/rel: not a directory`. On Windows the text already matches (`The system cannot find the path specified.`) and only the size differs.

gdu's `errorReason` (`internal/stdout/stdout.go`, MIT, tag v6.0.0) drops the operation and path of a Go `PathError` and makes the first letter a capital; `GoErrorText.CannotAccess` already does the second. The size is `ApplyEmptyDirectoryRule` in `DiskUsageTotals.cs`, which leaves an unreadable directory out of the empty-directory rule. Measure Windows' `Access is denied.` and `-o-`, `--db` and `--min-size` with an unreadable directory before pinning them.

## Acceptance criteria

- [x] A unit test pins `!     512 B` for an unreadable directory, as measured.
- [x] Unit tests pin the `Permission denied` and `Not a directory` stderr lines on Linux, and each Windows line as measured.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- 2026-12-23 (BL-731): the stderr lines are done, on Linux and Windows as measured (`GoErrorText`); what is left is the 512 bytes.
- 2026-12-23: `touches` widened (no other task in Doing names Gdu): `DirectoryScanner.cs`, because a file given among several roots, the second case above, also lost its disk usage off Windows; the tests that pinned 0 bytes; differential cases; and two ADRs that described the old size.
- Measured with the pinned gdu 6.0.0 on Windows and, as a user who is not root, on Linux (overlay and tmpfs): unreadable directories as the root, nested, three in one parent and beside a file, with and without `-a`, `-s`, `-C`, `--depth`, `--min-size`, `-T`, `-o-`, `--db`, `-r` and `--sequential`. Exit code, stdout and stderr are the same but for the export's time. In the terminal UI, `r` in a directory that is gone gives 512 bytes too, compared in a pseudo-terminal.
- Control characters in the path reach stderr unchanged, as from gdu; BL-732 decides whether snip is stricter.
- ADR-0328's check compares no directory's size, so the 512 bytes change nothing in what `-r` may delete. A directory stored unreadable is refused while it cannot be read or holds anything, now pinned by a test.
- Still different on Linux: `"dev":0` in the export of a directory without search permission (BL-166). On Windows: compressed files (BL-779).

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 16ae2d73 f46c85d1 45a3a303.
- 2026-12-23: Doing -> Done. snip disk counts 512 bytes for a directory it cannot read, in every total above it, and keeps a file root's blocks off Windows, as gdu 6.0.0 does.
