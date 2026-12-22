---
id: BL-066
title: Wire snip search: compose the ripgrep parts in Snip.Ripgrep.UnitLibrary
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-058, BL-059, BL-060, BL-061, BL-062, BL-063, BL-064, BL-065, BL-035, BL-036, BL-041]
touches: [Original/Ripgrep/Snip.Ripgrep.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.UnitTests]
requirement: none
created: 2026-12-17
completed:
---
# BL-066 — Wire snip search: compose the ripgrep parts in Snip.Ripgrep.UnitLibrary

## Goal

`snip search` runs end to end: RipgrepCommand composes Options, Matcher, Searcher and Printer over Snip.Walk, Snip.Ignore and Snip.Globset, returns rg's exit codes and answers --files, --type-list, --sort and --sortr, -j, --help, --version and --ai-help.

## Context

ADR-0002, ADR-0005. Exit codes and error texts are in Documentation/Product/Upstreams/Ripgrep.md: 0 on a match, 1 on none, 2 on any error even after matches. Replaces NotYetPorted.Report in RipgrepCommand.cs. Paths print with a backslash on Windows and `/` elsewhere. The re-measures of the shared layers on rg 16.0.0 (BL-035, BL-036, BL-041) land first.

## Acceptance criteria

- [ ] `snip search hello`, `snip search zzz` and `snip search hello src nosuch` on a temporary fixture exit 0, 1 and 2 with rg 16.0.0's stdout and stderr, in Snip.Ripgrep.UnitTests.
- [ ] --files, --type-list, -g, -u, -uu and the hidden and ignore defaults select the files measured in Documentation/Product/Upstreams/Ripgrep.md, in unit tests.
- [ ] `snip --ai-help` describes `snip search` and its options, in a unit test.
- [ ] Snip.Ripgrep.UnitLibrary meets the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30 (Measure-CodeQuality.ps1).

## Notes

- From BL-041 (measured on ripgrep 16.0.0): `-g '!broken'` also silences the report for a broken link named `broken`. Leave `WalkOptions.ReportIgnoredLinksNotFollowed` off for `snip search`; see ADR-0014.

## Log

- 2026-12-17: Created.
