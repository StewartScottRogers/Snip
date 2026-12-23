---
id: BL-344
title: Treat a Windows directory junction as gdu does: not a symbolic link, flag blank, no target
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-100]
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/SystemScanFileSystem.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/IScanFileSystem.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/Windows, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/CLAUDE.md, Original/Gdu/Snip.Gdu.Scanner.UnitTests/Windows, Original/Gdu/Snip.Gdu.Tui.UnitTests/Actions/Deletion/JunctionDeletionTests.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/Snip.Gdu.Tui.UnitTests.csproj, Original/Gdu/Snip.Gdu.UnitTests/GduJunctionTests.cs, Original/Gdu/Snip.Gdu.UnitTests/Snip.Gdu.UnitTests.csproj, Documentation/Planning/Decisions/ADR-0219-snip-disk-lists-a-windows-junction-as-a-file-of-no-bytes-told-by-its-reparse-tag.md, Documentation/Planning/Decisions/ADR-0156-gdu-show-symlink-target-keeps-each-listed-links-own-text.md, Documentation/Planning/Decisions/README.md, Documentation/Product/Upstreams/Gdu.md]
requirement: none
created: 2026-12-18
completed: 2026-12-22
---
# BL-344 — Treat a Windows directory junction as gdu does: not a symbolic link, flag blank, no target

## Goal

`snip disk -npa --show-symlink-target <dir>` on Windows lists a directory junction as gdu 6.0.0 does: flag blank, `0 B`, no ` -> target`.

## Context

Measured by BL-134 (2026-12-18, pinned gdu.exe, empty `--config-file`): a junction `junc` beside symbolic links prints `        0 B junc` with and without `--show-symlink-target`, while each symbolic link prints `@       0 B rel -> real.txt`. Go does not report a junction as `ModeSymlink`. Snip's `SystemScanFileSystem.KindOf` takes any `FileSystemInfo.LinkTarget` as a symbolic link, so snip prints `@       0 B junc` (and, since BL-134, `junc -> <target>`). The BCL does not name the reparse tag: telling a junction from a symbolic link needs the target text form or another BCL-only test; record the choice in an ADR. `IScanFileSystem.ReadLinkText` (ADR-0156) is a default member that `SystemScanFileSystem` may override once BL-100 has released that file.

## Acceptance criteria

- [x] A Windows-only unit test pins `        0 B junc` for a junction, with and without `--show-symlink-target` (as measured).
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- `touches` widened: the reparse tag reader has its own folder, and the deletion and listing tests on real junctions belong in the TUI and command test projects. SystemScanFileSystemTests.cs did not need to change.
- Measured (2026-12-22, pinned gdu.exe): a junction, a broken one and one holding a volume path all print `        0 B <name>`, also with `-L`; as a root a junction is followed (ADR-0219).
- Nothing in the TUI's Actions/Deletion uses the scanner's entry kind: it reads the kind from the disk. JunctionDeletionTests proves it on real junctions.

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 15767242 45a3a303.
- 2026-12-22: Doing -> Done. snip disk lists a Windows junction or volume path as gdu does: blank flag, 0 B, no target, never gone through; deletion proved safe on real junctions
