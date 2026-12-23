---
id: BL-689
title: Word the rest of snip list's messages in Snip's own words instead of eza's
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Eza/Snip.Eza.Options.UnitLibrary/EzaStrictMode.cs, Original/Eza/Snip.Eza.Options.UnitLibrary/EzaUsageErrors.cs, Original/Eza/Snip.Eza.Options.UnitTests/EzaOptionsParserTests.cs, Original/Eza/Snip.Eza.Render.UnitLibrary/Grid/GridRows.cs, Original/Eza/Snip.Eza.Render.UnitLibrary/Grid/GridWidth.cs, Original/Eza/Snip.Eza.Render.UnitLibrary/Names/IconSpacing.cs, Original/Eza/Snip.Eza.Render.UnitTests, Original/Eza/Snip.Eza.Code.UnitLibrary/Rendering/CodeTable.cs, Original/Eza/Snip.Eza.Code.UnitTests, Original/Eza/Snip.Eza.UnitTests, Conformance/Eza/Snip.Conformance.Eza.IntegrationTests/EzaDifferentialTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Product/Upstreams/Eza.md, Original/Eza/Snip.Eza.Render.UnitLibrary/Grid/GridRowsResolution.cs, Original/Eza/Snip.Eza.Render.UnitLibrary/Grid/GridWidthResolution.cs, Original/Eza/Snip.Eza.Render.UnitLibrary/Names/IconSpacingResolution.cs, Original/Eza/Snip.Eza.Options.UnitLibrary/EzaOptionsParser.cs, Original/Eza/Snip.Eza.Options.UnitLibrary/CLAUDE.md, Original/Eza/Snip.Eza.Code.UnitLibrary/CodeCounter.cs, Original/Eza/Snip.Eza.UnitLibrary/CLAUDE.md, Original/Eza/Snip.Eza.UnitLibrary/EzaAiHelp.cs, Original/Eza/Snip.Eza.UnitLibrary/Settings/EzaSettingsBuilder.cs, Documentation/Planning/Decisions/ADR-0275-snip-list-prints-its-own-help-text-version-line-and-two-messages.md]
requirement: none
created: 2026-12-23
completed: 2026-12-23
---
# BL-689 — Word the rest of snip list's messages in Snip's own words instead of eza's

## Goal

No message `snip list` prints is a sentence of eza's own.

## Context

BL-682 gave `snip list` its own help text, version line and two messages (ADR-0275), for the reason in ADR-0270: eza is EUPL-1.2 and Snip is MIT. These messages in the other Eza libraries are still worded as eza words them:

- `EzaStrictMode`: the four "Option X is useless ..." messages (exit 3).
- `EzaUsageErrors.InvalidTimeStyle`: the advice below the possible values (exit 2).
- `GridRows`, `GridWidth` and `IconSpacing`: "Value ... not valid for environment variable ..." (exit 3); Rust's reason after the colon stays.
- `CodeTable`: the line for a listing with no source code (exit 0, standard output).

clap's messages (unexpected argument, invalid value, possible values) and Rust's are not eza's and stay exact. Exit codes and streams stay eza's. Never open eza's source. The differential cases for these messages then compare exit code and stream, as `TreeWithAllTwice_...` does.

## Acceptance criteria

- [x] Each message above is in Snip's own words, pinned by a unit test with its exit code.
- [x] The differential tests for them compare exit codes and streams, and `KnownDifferences.txt` and an ADR record the difference.
- [x] `Eza.md` and `Snip.Eza.UnitLibrary/CLAUDE.md` no longer name this task as open.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- `touches` widened: doc comments that called these messages eza's, the two `CLAUDE.md` files, ADR-0275, and `EzaSettingsBuilder`, which now
  passes the variable's name so that a bad `EXA_ICON_SPACING` is named as such, as eza does (measured; snip named `EZA_ICON_SPACING`). No other task in Doing touches Eza.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 17b1e6b0 a91f5b92 16d6e039 45a3a303.
- 2026-12-23: Doing -> Done. Every message snip list prints is in Snip's own words or is clap's, Rust's or the system's; exit codes and streams match eza.
