---
id: BL-060
title: Port ripgrep's pattern matching rules into Snip.Ripgrep.Matcher
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-057]
touches: [Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests]
requirement: none
created: 2026-12-17
completed:
---
# BL-060 — Port ripgrep's pattern matching rules into Snip.Ripgrep.Matcher

## Goal

Snip.Ripgrep.Matcher builds ripgrep's matcher from patterns and search options: -e and -f patterns, -F, -w, -x, -i, -S, -s, -v, -U and --multiline-dotall, --no-unicode, the --crlf and --null-data line terminators, and -P.

## Context

Uses Snip.RustRegex (BL-057) for the default engine's syntax and its parse error text (`rg: regex parse error:` with the caret diagram, Documentation/Product/Upstreams/Ripgrep.md). -P takes PCRE2 syntax: decide how it maps onto .NET's regex and record an ADR. ripgrep source: crates/regex, crates/pcre2 and crates/matcher (MIT).

## Acceptance criteria

- [ ] Unit tests in Snip.Ripgrep.Matcher.UnitTests cover each option named in the goal against matches measured with rg 16.0.0, and the regex parse error text for `(`.
- [ ] An ADR records how -P (PCRE2 syntax) is handled.
- [ ] The library meets the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30 (Measure-CodeQuality.ps1).

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 06ac4dcd 97ffe767 5970ef41.
