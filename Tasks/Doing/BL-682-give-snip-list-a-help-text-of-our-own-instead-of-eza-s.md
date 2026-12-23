---
id: BL-682
title: Give snip list a help text of our own instead of eza's
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Eza/Snip.Eza.UnitLibrary, Original/Eza/Snip.Eza.UnitTests, Conformance/Eza/Snip.Conformance.Eza.IntegrationTests/EzaDifferentialTests.cs, Documentation/Product/Upstreams/Eza.md]
requirement: none
created: 2026-12-23
completed:
---
# BL-682 — Give snip list a help text of our own instead of eza's

## Goal

`snip list --help` lists every option in Snip's own words, and no text of eza's own ships in Snip.

## Context

`EzaHelpText` holds eza 0.23.5's `--help` text word for word, and eza is EUPL-1.2 (ADR-0003), while `Eza.md` and `THIRD-PARTY-NOTICES.txt` say nothing of eza ships in Snip (BL-614). Stewart decided on 2026-12-23 that Snip writes its own (BL-642). Option names, aliases, value names and allowed values are the interface and stay. The descriptions, headings and grouping are written afresh from what Snip.Eza does, not by rewording eza's sentences one by one. This is a chosen exception to ADR-0002 for this one text: exit code and stream stay eza's. Look for other sentences of eza's in `Snip.Eza.*`, such as `EzaAiHelp` and its own error texts, and rewrite or file what is found; clap's error texts are not eza's. Never open eza's source.

## Acceptance criteria

- [ ] `snip list --help` and `-?` print Snip's own text with exit code 0 on standard output, pinned by a unit test.
- [ ] A unit test checks that the text names every visible option in `EzaOptionTable` for each platform, and nothing else.
- [ ] The differential test compares the option names, not the prose, and an ADR and `KnownDifferences.txt` record the difference.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: d97ce08c ad1fc9e7 46003da7 45a3a303.
