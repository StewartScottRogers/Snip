---
id: BL-134
title: Port gdu's --show-symlink-target into the scanner and text listing
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-086]
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/DiskFile.cs, Original/Gdu/Snip.Gdu.Scanner.UnitTests/DiskFileTests.cs, Original/Gdu/Snip.Gdu.Report.UnitLibrary/Text/SymlinkTargetText.cs, Original/Gdu/Snip.Gdu.Report.UnitTests/Text/SymlinkTargetTextTests.cs]
requirement: none
created: 2026-12-17
completed:
---
# BL-134 — Port gdu's --show-symlink-target into the scanner and text listing

## Goal

snip disk --show-symlink-target prints a symbolic link's name, ` -> ` and its target as gdu 6.0.0 does.

## Context

gdu's printItem (internal/stdout/print.go at v6.0.0, MIT) replaces the name with `name -> target` when --show-symlink-target is on and the item is a SymlinkItem with a target. Snip.Gdu.Scanner's DiskFile keeps no link target yet, and TextListingFormatter (BL-086, ADR-0058) prints the name only. Measure the binary on Linux or with a symbolic link on Windows; tests that need a link are per platform. Widen touches to TextListingFormatter.cs and TextListingOptions.cs when the formatter needs the option.

## Acceptance criteria

- [ ] A unit test pins `name -> target` as measured, and the name alone when the option is off.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: bed44a4f 45a3a303.
