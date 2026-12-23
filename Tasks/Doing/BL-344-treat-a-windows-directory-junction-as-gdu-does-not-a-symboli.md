---
id: BL-344
title: Treat a Windows directory junction as gdu does: not a symbolic link, flag blank, no target
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-100]
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/SystemScanFileSystem.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/IScanFileSystem.cs, Original/Gdu/Snip.Gdu.Scanner.UnitTests/SystemScanFileSystemTests.cs]
requirement: none
created: 2026-12-18
completed:
---
# BL-344 — Treat a Windows directory junction as gdu does: not a symbolic link, flag blank, no target

## Goal

`snip disk -npa --show-symlink-target <dir>` on Windows lists a directory junction as gdu 6.0.0 does: flag blank, `0 B`, no ` -> target`.

## Context

Measured by BL-134 (2026-12-18, pinned gdu.exe, empty `--config-file`): a junction `junc` beside symbolic links prints `        0 B junc` with and without `--show-symlink-target`, while each symbolic link prints `@       0 B rel -> real.txt`. Go does not report a junction as `ModeSymlink`. Snip's `SystemScanFileSystem.KindOf` takes any `FileSystemInfo.LinkTarget` as a symbolic link, so snip prints `@       0 B junc` (and, since BL-134, `junc -> <target>`). The BCL does not name the reparse tag: telling a junction from a symbolic link needs the target text form or another BCL-only test; record the choice in an ADR. `IScanFileSystem.ReadLinkText` (ADR-0156) is a default member that `SystemScanFileSystem` may override once BL-100 has released that file.

## Acceptance criteria

- [ ] A Windows-only unit test pins `        0 B junc` for a junction, with and without `--show-symlink-target` (as measured).
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 15767242 45a3a303.
