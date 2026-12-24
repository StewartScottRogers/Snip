---
id: BL-547
title: Read gdu's style and sorting settings into snip disk's terminal UI
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-534]
touches: [Original/Gdu/Snip.Gdu.Options.UnitLibrary, Original/Gdu/Snip.Gdu.Options.UnitTests, Original/Gdu/Snip.Gdu.Tui.UnitLibrary, Original/Gdu/Snip.Gdu.Tui.UnitTests, Original/Gdu/Snip.Gdu.UnitLibrary/GduTuiRun.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduAiHelp.cs, Original/Gdu/Snip.Gdu.UnitTests/GduTuiRunTests.cs, Original/Gdu/Snip.Gdu.Report.UnitLibrary/Text/GoOneDecimalText.cs, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduScreenDifferentialTests.cs, Documentation/Planning/Decisions, Documentation/Product/Upstreams/Gdu.md, Tasks/Backlog/BL-639-show-the-disk-screen-of-gdu-s-show-disks-in-snip-disk-s-term.md]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-547 — Read gdu's style and sorting settings into snip disk's terminal UI

## Goal

The config file's style: and sorting: settings change the UI as in gdu 6.0.0: colours, bar percentages, item count bars, the first sort order.

## Context

Follows BL-276 (ADR-0196; Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md says how to add a key). gdu's internal/tui at v6.0.0 may be read (MIT); the pinned gdu 6.0.0 decides: measure it in a pseudo-terminal before pinning a text. configuration.md at v6.0.0 lists the keys. BL-276 reads neither section.

## Acceptance criteria

- [x] Tests pin a config file with every style: and sorting: key against the frame gdu draws.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

- `touches` was widened: the header row, the first sort order and the footer are drawn by `ListingView`, `DirectoryBrowser` and `TuiSession`,
  which BL-543 had finished changing; the percentage reuses `GoOneDecimalText` of the Report library (now public);
  the settings also needed help, an ADR (ADR-0320) and differential cases. No other task in Doing named these files.
- Compared with the pinned gdu 6.0.0 in Windows pseudo-terminals, each on its own config file: every colour key alone and together, invalid
  colours and tags, escape sequences, an unknown key, a wrong type, empty and null sections, `--no-color`, `NO_COLOR`,
  `TCELL_TRUECOLOR=disable`, `--no-unicode`, `-a`, `-B`, `--reverse-sort`, each sort name and order, an unknown name, and sort keys pressed
  afterwards. The file `--write-config` writes was compared for 12 of these files: the same but for a colour holding a line
  feed, which gdu writes as a block scalar (ADR-0279). Not compared: the UI on Linux and macOS.
- Left out: `style.progress-modal`, which changes nothing until the disk screen is ported (BL-639); the footer's count of marked
  items and the marked colour after a row's text (BL-765).

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 7e2e9e61 96de3cbe.
- 2026-12-23: Doing -> Done. style: and sorting: change the terminal UI as in gdu 6.0.0 (ADR-0320); compared in pseudo-terminals on Windows, quality gates pass.
