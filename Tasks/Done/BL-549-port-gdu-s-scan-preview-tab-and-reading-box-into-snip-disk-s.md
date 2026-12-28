---
id: BL-549
title: Port gdu's scan preview (Tab) and reading box into snip disk's terminal UI
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-534]
touches: [Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Loading, Original/Gdu/Snip.Gdu.Tui.UnitTests/Loading, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Widgets/ProgressBox.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/Widgets/ProgressBoxTests.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/KeyActionCatalogue.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduDiskRun.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/DirectoryScan.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/ScanFindings.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/DirectoryScanner.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/ScanOptions.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/DiskItem.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/DiskFile.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/DiskDirectory.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/CLAUDE.md, Original/Gdu/Snip.Gdu.Scanner.UnitTests/ScanFindingsTests.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/TuiSession.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/GduTui.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Listing/DirectoryBrowser.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Listing/ListingView.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md, Original/Gdu/Snip.Gdu.Tui.UnitTests/TuiSessionTests.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduTuiRun.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduAiHelp.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Planning/Decisions/ADR-0560-snip-disk-previews-a-copy-of-what-its-scan-has-finished.md, Documentation/Planning/Decisions/README.md, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/HelpLine.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/GduTuiKeys.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/GduTuiKeysTests.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/Actions/HelpLineTests.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/Actions/HelpLinesTests.cs, Original/Gdu/Snip.Gdu.UnitTests/GduCommandTests.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/Trash/CommandTrash.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/Trash/CrossDeviceMove.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/Trash/FreeDesktopTrash.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/Deletion/ItemDeleter.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/Actions/Deletion/ItemDeleterTests.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/Actions/Trash/FreeDesktopTrashTests.cs]
requirement: none
created: 2026-12-22
completed: 2026-12-27
---
# BL-549 — Port gdu's scan preview (Tab) and reading box into snip disk's terminal UI

## Goal

Tab lists what a running scan has found so far, and -f shows gdu 6.0.0's Reading analysis box while it reads.

## Context

Follows BL-276 (ADR-0196; Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md says how to add a key). gdu's internal/tui at v6.0.0 may be read (MIT); the pinned gdu 6.0.0 decides: measure it in a pseudo-terminal before pinning a text. The scanner builds its tree on several threads: the preview needs a consistent copy.

## Acceptance criteria

- [x] Tests pin the listing previewed during a scan, going back to the progress box, and the reading box.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

- Measured gdu 6.0.0 in a pseudo-terminal on a large tree and a 1,500,000-item export; snip's screens matched it on the preview (listing, moving
  in it, sorting, leaving it) and the reading box. ADR-0560 has the rest. No screen differential case: it needs a scan or an import that lasts seconds.
- With BL-537 landed, Tab was the last key of the help without an action: the `(not ported)` mark, its header message and `--ai-help`'s list
  of such keys are removed. `Conformance/Gdu` still passes over that mark in comments and code that now does nothing; BL-767 holds the folder.
- The quality gate failed on the integration branch in the trash code of BL-537 (complexity, one branch, the generated regex), so it
  is fixed here with no change of behaviour: methods split, and the regex is a plain `Regex`.
- touches widened: the scanner had to report what it finds before it ends; the preview needs a `/..` row at a top and a note after the path;
  the reading box needs the export read beside the UI. `TuiSession.cs` is also BL-546's: the change here is two members.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to keep the lanes fed from the deferred tasks
- 2026-12-27: Backlog -> Doing. Criteria at claim: f14c8bdf 96de3cbe.
- 2026-12-27: Doing -> Done. Tab previews what a running scan has found, read-only, and -f shows gdu's Reading box while the export is read.
