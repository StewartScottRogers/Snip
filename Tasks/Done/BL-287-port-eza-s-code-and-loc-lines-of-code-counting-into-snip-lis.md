---
id: BL-287
title: Port eza's --code and --loc lines-of-code counting into snip list
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-097]
touches: [Original/Eza/Snip.Eza.Code.UnitLibrary, Original/Eza/Snip.Eza.Code.UnitTests, Original/Eza/Snip.Eza.UnitLibrary, Original/Eza/Snip.Eza.UnitTests, Original/Eza/Snip.Eza.Render.UnitLibrary/Long, Original/Eza/Snip.Eza.Render.UnitLibrary/Rendering, Original/Eza/Snip.Eza.Render.UnitTests/Long, Original/Eza/Snip.Eza.Render.UnitTests/Rendering, Conformance/Eza/Snip.Conformance.Eza.IntegrationTests/EzaDifferentialTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Product/Upstreams/Eza.md, Documentation/Planning/Decisions/ADR-0201-snip-list-counts-lines-of-code-by-eza-s-measured-rules-each-build-s-own.md, Documentation/Planning/Decisions/README.md, Snip.slnx]
requirement: none
created: 2026-12-18
completed: 2026-12-22
---
# BL-287 — Port eza's --code and --loc lines-of-code counting into snip list

## Goal

snip list --code[=MODE] and --loc[=MODE] print eza 0.23.5's lines-of-code table and columns, byte for byte.

## Context

eza is EUPL-1.2 (Documentation/Product/Upstreams/Eza.md): never read eza's or exa's source; measure the pinned eza 0.23.5 binary (Get-UpstreamBinaries.ps1) and read its documentation only. BL-097 wired snip list (Original/Eza/Snip.Eza.UnitLibrary: EzaCommand, Settings/, Listing/); until this task lands the options below answer through Settings/EzaUnportedOptions.cs (exit 2, 'snip list: --X is not yet ported from eza.'). Measured in BL-097: `eza --code .` prints a table of Language, Files, Lines, Code, Comments, Blanks, Code % and a Total row. Measure the language detection and counting rules from the binary on fixtures before pinning them; build the counter by hand in a new Snip.Eza.Code library (BCL only).

## Acceptance criteria

- [x] --code and --loc (each with lines, percent and both) are removed from EzaUnportedOptions and print eza's measured output for a fixture with at least two languages, pinned by unit tests in Snip.Eza.Code.UnitTests and Snip.Eza.UnitTests.
- [x] snip --ai-help no longer lists --code and --loc as not yet ported.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Eza.UnitLibrary,Snip.Eza.Code.UnitLibrary passes every gate.

## Notes

- eza 0.23.5's binary names no counting library among its embedded dependencies, so there was no library source to read and no licence to record. Everything is measured; the rules and known limits are in ADR-0201.
- `touches` was widened (no other task in Doing named these files): Snip.Eza.Render holds the long view's columns, which --loc adds to; EzaDifferentialTests.cs and KnownDifferences.txt named --code as not ported; Eza.md, the ADR and its index record the decision.
- Compared with the pinned Windows eza over 663 command lines and ignore patterns: 12 differed. Four causes: a junction's size and target, the blank line when -I hides every file argument, a `!name` pattern that negates nothing (each filed as a task), and a Windows file name ending in a dot (ADR-0201).
- eza's Linux build was measured in a container before the port was written. The port was not run beside it: Docker Desktop had been stopped by then.
- Sizes under -B are grouped on Windows only; EntrySizeFormatter always groups (filed as a task).

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 7d8a4a4a 466497c9 c3b56fc8.
- 2026-12-22: Doing -> Done. --code and --loc print eza's table and columns; 63 of 64 eza differential tests pass and one is Unix-only; quality gates pass.
