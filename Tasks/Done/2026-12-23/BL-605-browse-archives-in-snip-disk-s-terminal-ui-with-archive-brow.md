---
id: BL-605
title: Browse archives in snip disk's terminal UI with --archive-browsing
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Gdu/Snip.Gdu.Tui.UnitLibrary, Original/Gdu/Snip.Gdu.Tui.UnitTests, Original/Gdu/Snip.Gdu.UnitLibrary, Original/Gdu/Snip.Gdu.UnitTests, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary, Original/Gdu/Snip.Gdu.Scanner.UnitTests, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Product/Upstreams/Gdu.md, Documentation/Planning/Decisions/README.md, Documentation/Planning/Decisions/ADR-0346-no-key-of-snip-disk-s-terminal-ui-acts-on-what-lies-in-a-browsed-archive.md, Documentation/Planning/Decisions/ADR-0215-snip-disk-browses-archives-with-its-own-zip-and-tar-readers-and-bounds-what-they-read.md, Documentation/Planning/Decisions/ADR-0313-snip-disk-s-file-viewer-reads-beside-the-ui-holds-64-mib-and-shows-errors-that-can-be-closed.md]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-605 — Browse archives in snip disk's terminal UI with --archive-browsing

## Goal

snip disk --archive-browsing works in the terminal UI: archives open as directories, and no key changes what lies in one.

## Context

BL-279 ported the option outside the terminal UI (ADR-0215); GduUnportedOptions.InTheTerminalUi still answers exit 2 for it. The scan already does the work (ScanOptions.BrowseArchives). What is missing is safety: delete and empty (ADR-0204) must not act on a path inside an archive. Read gdu 6.0.0's tui for what each key does on an archive item (flags Z and T) and measure what it shows.

## Acceptance criteria

- [x] With --archive-browsing the terminal UI opens a zip and a tar.gz as directories, shown by a test with the scripted terminal.
- [x] Deleting or emptying an item inside an archive changes nothing on disk and answers as gdu does, shown by a test.
- [x] The option is gone from GduUnportedOptions and its AI help says it works in the terminal UI.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

- BL-541 ported b and o without gdu's archive check: in an archive gdu answers b with the error "Spawning shell is not supported in archives" (read in its handleShell, before the --no-spawn-shell message).
- 2026-12-23: Once an archive is browsed, `v` on a file in it must answer as gdu does, with the error `Viewing content is not supported in archives` (`ViewFileAction`, ADR-0313).

- 2026-12-23: `touches` widened, as no other task in Doing named these: the scanner tells what is of an archive and stops reading archives with the scan, the screens are compared with gdu's, and ADR-0346 records the decision.
- 2026-12-23: Measured in a Linux container: gdu's `o` opens a real file that has taken the place of an archive's item, and with an SQLite `--db` its `d` deletes one. Snip refuses both (ADR-0346).

- 2026-12-23: Added at the coordinator's request: `GduStoredTuiTests` counted rows whose order differs where a directory takes no blocks (APFS), and so failed on macOS. The sizes now give one order on every file system, shown on a disk with such directories, and keys for a named row are typed only while that row is selected.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: cbf829a2 696015c6 e4542525 96de3cbe.
- 2026-12-23: Doing -> Done. The terminal UI opens archives as directories with --archive-browsing, and no key acts on what lies in one.
