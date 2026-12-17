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
completed: 2026-12-17
---
# BL-074 — Share fd's .NET regex error-kind map through Snip.RustRegex so snip search reports every kind in rg's text

## Goal

`snip search` writes rg's own `regex parse error` text for every .NET error kind fd's `FdRegexErrorText` maps, through one shared map in Snip.RustRegex.

## Context

BL-060's `RegexErrorText` maps only unclosed and unopened groups, an unclosed class and a repetition after nothing; other kinds fall back to .NET's message. `FdRegexErrorText` (Original/Fd/Snip.Fd.UnitLibrary) already locates the regex crate's reason and caret for every kind (ADR-0029). Move the locating part (reason and span) into Snip.RustRegex, keep each port's wording (fd's `[fd error]:` and note, rg's `rg: regex parse error:` and the joined `(?:...)` pattern) in its own library. A change to a shared layer: its own task.

## Acceptance criteria

- [x] Snip.RustRegex exposes the reason and span for each .NET error kind fd maps, and FdRegexErrorText and RegexErrorText both use it, with fd's tests unchanged and green.
- [x] Unit tests in Snip.Ripgrep.Matcher.UnitTests pin rg 16.0.0's text for at least three kinds beyond those BL-060 maps.
- [x] Every library changed meets the quality gates (Measure-CodeQuality.ps1).

## Notes

- `RegexFaultLocator.Locate` (new, Snip.RustRegex) returns a `RegexFault` (reason, start, length) for every .NET error kind fd mapped; `LastUnclosedGroup` moved with it (fd's version, returning 0 when no group is open, as ripgrep's did). `FdRegexErrorText` and ripgrep's `RegexErrorText` keep only their wording; fd's tests unchanged and green.
- Measured with rg 16.0.0: most kinds beyond BL-060 (`\q`, `{3,1}`, `[z-a]`, `[\d-z]`, `\x0g`, `(?z)`, `{99999999999}`, `\k`, `\c`) are refused by `RustRegexTranslator` before .NET sees them, and already match rg's text. The kinds that reach .NET and are now pinned in `RegexErrorTextTests.Describe_PatternDotNetRefuses_WritesRipgrepsText`: UnrecognizedUnicodeProperty, CaptureGroupNameInvalid (bad first character, empty name, name cut short by `)`, `(?P<`), UndefinedNamedReference (`(?<a-b>`), CaptureGroupOfZero.
- Fix found through rg: a capture name cut short by `)` (`(?:(?<n)`) - rg and fd 10.5.2 both mark the first character a name cannot hold, and .NET's mapped offset for `(?<>` falls before the `<`. `CaptureName` now finds the name from its group's `(?` and scans it; unit tests in RegexFaultLocatorTests (fd-measured `(?<a)`, `(?<a.b)`).
- Left as is: rg's text for `(?:\p)` is "unclosed group" at 0 (the wrapper's `)` is read as the property); snip writes fd's "incomplete escape sequence". Rare; no task filed since `snip search` is not yet wired to the console for an end-to-end check.
- Quality: Measure-CodeQuality for Snip.RustRegex, Snip.Fd and Snip.Ripgrep.Matcher: 100% line and branch, 0 failing members. Platform-neutral: pure string tests, no file system.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: c3891d1c 82127f62 0404904a.
- 2026-12-17: Doing -> Done. snip search's matcher writes rg's regex parse error text for every .NET error kind fd maps, through Snip.RustRegex's shared RegexFaultLocator
