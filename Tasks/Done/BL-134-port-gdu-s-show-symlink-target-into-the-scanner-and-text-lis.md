---
id: BL-134
title: Port gdu's --show-symlink-target into the scanner and text listing
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-086]
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/DiskFile.cs, Original/Gdu/Snip.Gdu.Scanner.UnitTests/DiskFileTests.cs, Original/Gdu/Snip.Gdu.Report.UnitLibrary/Text/SymlinkTargetText.cs, Original/Gdu/Snip.Gdu.Report.UnitTests/Text/SymlinkTargetTextTests.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/IScanFileSystem.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/DirectoryScan.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/CLAUDE.md, Original/Gdu/Snip.Gdu.Scanner.UnitTests/IScanFileSystemTests.cs, Original/Gdu/Snip.Gdu.Scanner.UnitTests/InMemoryScanFileSystem.cs, Original/Gdu/Snip.Gdu.Report.UnitLibrary/Text/TextListingFormatter.cs, Original/Gdu/Snip.Gdu.Report.UnitLibrary/Text/TextListingOptions.cs, Original/Gdu/Snip.Gdu.Report.UnitLibrary/Text/Colour/BoldColourText.cs, Original/Gdu/Snip.Gdu.Report.UnitLibrary/Text/Colour/ColouredTextListingFormatter.cs, Original/Gdu/Snip.Gdu.Report.UnitTests/Text/InMemoryScanTree.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduDiskRun.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduAiHelp.cs, Original/Gdu/Snip.Gdu.UnitTests/InMemoryScanFileSystem.cs, Original/Gdu/Snip.Gdu.UnitTests/GduCommandTests.cs, Documentation/Product/Upstreams/Gdu.md, Documentation/Planning/Decisions/ADR-0149-gdu-show-symlink-target-keeps-each-listed-links-own-text.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-17
completed: 2026-12-18
---
# BL-134 — Port gdu's --show-symlink-target into the scanner and text listing

## Goal

snip disk --show-symlink-target prints a symbolic link's name, ` -> ` and its target as gdu 6.0.0 does.

## Context

gdu's printItem (internal/stdout/print.go at v6.0.0, MIT) replaces the name with `name -> target` when --show-symlink-target is on and the item is a SymlinkItem with a target. Snip.Gdu.Scanner's DiskFile keeps no link target yet, and TextListingFormatter (BL-086, ADR-0058) prints the name only. Measure the binary on Linux or with a symbolic link on Windows; tests that need a link are per platform. Widen touches to TextListingFormatter.cs and TextListingOptions.cs when the formatter needs the option.

## Acceptance criteria

- [x] A unit test pins `name -> target` as measured, and the name alone when the option is off.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- Touches widened (none held by a task in Doing): the link text needs a seam member and the scan, the formatters the option, the hub its wiring, plus docs and ADR-0149. `SystemScanFileSystem.cs` (BL-100's) is left alone: `IScanFileSystem.ReadLinkText` is a default member over `FileSystemInfo.LinkTarget`.
- Measured gdu 6.0.0 on Linux (WSL) and Windows: a listed link prints `name -> <readlink text>`, also under `-L`; a root link, `--top` and `--depth` show none; on a terminal the name is bold cyan `ESC[36;1m` (added to the coloured formatter, so BL-308 needs nothing more for it).
- Linux differential (published linux-x64 snip vs gdu, 10 command lines): every symlink line matches; the remaining differences are the `e` flag (BL-131), a root link's size and `-L` broken links (filed BL-309). On Windows a junction differs (filed BL-310).

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: bed44a4f 45a3a303.
- 2026-12-18: Doing -> Done. snip disk --show-symlink-target prints a listed link as name -> target (cyan name on a terminal), as gdu 6.0.0 on Linux and Windows
