---
id: BL-605
title: Browse archives in snip disk's terminal UI with --archive-browsing
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Gdu/Snip.Gdu.Tui.UnitLibrary, Original/Gdu/Snip.Gdu.Tui.UnitTests, Original/Gdu/Snip.Gdu.UnitLibrary, Original/Gdu/Snip.Gdu.UnitTests, Documentation/Product/Upstreams/Gdu.md]
requirement: none
created: 2026-12-22
completed:
---
# BL-605 — Browse archives in snip disk's terminal UI with --archive-browsing

## Goal

snip disk --archive-browsing works in the terminal UI: archives open as directories, and no key changes what lies in one.

## Context

BL-279 ported the option outside the terminal UI (ADR-0215); GduUnportedOptions.InTheTerminalUi still answers exit 2 for it. The scan already does the work (ScanOptions.BrowseArchives). What is missing is safety: delete and empty (ADR-0204) must not act on a path inside an archive. Read gdu 6.0.0's tui for what each key does on an archive item (flags Z and T) and measure what it shows.

## Acceptance criteria

- [ ] With --archive-browsing the terminal UI opens a zip and a tar.gz as directories, shown by a test with the scripted terminal.
- [ ] Deleting or emptying an item inside an archive changes nothing on disk and answers as gdu does, shown by a test.
- [ ] The option is gone from GduUnportedOptions and its AI help says it works in the terminal UI.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

- BL-541 ported b and o without gdu's archive check: in an archive gdu answers b with the error "Spawning shell is not supported in archives" (read in its handleShell, before the --no-spawn-shell message).
- 2026-12-23: Once an archive is browsed, `v` on a file in it must answer as gdu does, with the error `Viewing content is not supported in archives` (`ViewFileAction`, ADR-0313).

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: cbf829a2 696015c6 e4542525 96de3cbe.
