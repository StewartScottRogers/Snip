---
id: BL-074
title: Share fd's .NET regex error-kind map through Snip.RustRegex so snip search reports every kind in rg's text
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-060]
touches: [Shared/RustRegex/Snip.RustRegex.UnitLibrary, Shared/RustRegex/Snip.RustRegex.UnitTests, Original/Fd/Snip.Fd.UnitLibrary/FdRegexErrorText.cs, Original/Fd/Snip.Fd.UnitTests/FdRegexErrorTextTests.cs, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/RegexErrorText.cs, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests/RegexErrorTextTests.cs]
requirement: none
created: 2026-12-17
completed:
---
# BL-074 — Share fd's .NET regex error-kind map through Snip.RustRegex so snip search reports every kind in rg's text

## Goal

`snip search` writes rg's own `regex parse error` text for every .NET error kind fd's `FdRegexErrorText` maps, through one shared map in Snip.RustRegex.

## Context

BL-060's `RegexErrorText` maps only unclosed and unopened groups, an unclosed class and a repetition after nothing; other kinds fall back to .NET's message. `FdRegexErrorText` (Original/Fd/Snip.Fd.UnitLibrary) already locates the regex crate's reason and caret for every kind (ADR-0029). Move the locating part (reason and span) into Snip.RustRegex, keep each port's wording (fd's `[fd error]:` and note, rg's `rg: regex parse error:` and the joined `(?:...)` pattern) in its own library. A change to a shared layer: its own task.

## Acceptance criteria

- [ ] Snip.RustRegex exposes the reason and span for each .NET error kind fd maps, and FdRegexErrorText and RegexErrorText both use it, with fd's tests unchanged and green.
- [ ] Unit tests in Snip.Ripgrep.Matcher.UnitTests pin rg 16.0.0's text for at least three kinds beyond those BL-060 maps.
- [ ] Every library changed meets the quality gates (Measure-CodeQuality.ps1).

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: c3891d1c 82127f62 0404904a.
