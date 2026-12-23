---
id: BL-682
title: Give snip list a help text of our own instead of eza's
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Eza/Snip.Eza.UnitLibrary, Original/Eza/Snip.Eza.UnitTests, Original/Eza/Snip.Eza.Options.UnitLibrary/SnipListHelpText.cs, Original/Eza/Snip.Eza.Options.UnitLibrary/EzaOptionTable.cs, Original/Eza/Snip.Eza.Options.UnitLibrary/CLAUDE.md, Original/Eza/Snip.Eza.Options.UnitTests/SnipListHelpTextTests.cs, Conformance/Eza/Snip.Conformance.Eza.IntegrationTests/EzaDifferentialTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Product/Upstreams/Eza.md, Documentation/Planning/Decisions/ADR-0275-snip-list-prints-its-own-help-text-version-line-and-two-messages.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-23
completed: 2026-12-23
---
# BL-682 — Give snip list a help text of our own instead of eza's

## Goal

`snip list --help` lists every option in Snip's own words, and no text of eza's own ships in Snip.

## Context

`EzaHelpText` holds eza 0.23.5's `--help` text word for word, and eza is EUPL-1.2 (ADR-0003), while `Eza.md` and `THIRD-PARTY-NOTICES.txt` say nothing of eza ships in Snip (BL-614). Stewart decided on 2026-12-23 that Snip writes its own (BL-642). Option names, aliases, value names and allowed values are the interface and stay. The descriptions, headings and grouping are written afresh from what Snip.Eza does, not by rewording eza's sentences one by one. This is a chosen exception to ADR-0002 for this one text: exit code and stream stay eza's. Look for other sentences of eza's in `Snip.Eza.*`, such as `EzaAiHelp` and its own error texts, and rewrite or file what is found; clap's error texts are not eza's. Never open eza's source.

## Acceptance criteria

- [x] `snip list --help` and `-?` print Snip's own text with exit code 0 on standard output, pinned by a unit test.
- [x] A unit test checks that the text names every visible option in `EzaOptionTable` for each platform, and nothing else.
- [x] The differential test compares the option names, not the prose, and an ADR and `KnownDifferences.txt` record the difference.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- `touches` widened to `Snip.Eza.Options`: the help text is generated from its internal option table, so it stands beside it. Also the ADR, its index and `KnownDifferences.txt`. No task in Doing names them.
- Also reworded: the first line of `--version`, the `-T -aa` message and the heading above unreadable directories (ADR-0275). The messages in the other Eza libraries are BL-684.
- Differential tests on Windows: 97 passed, 12 skipped. Not run on Linux.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: d97ce08c ad1fc9e7 46003da7 45a3a303.
- 2026-12-23: Doing -> Done. snip list --help prints Snip's own text, generated from the option table and listing the options eza lists
