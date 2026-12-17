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
completed: 2026-12-17
---
# BL-060 — Port ripgrep's pattern matching rules into Snip.Ripgrep.Matcher

## Goal

Snip.Ripgrep.Matcher builds ripgrep's matcher from patterns and search options: -e and -f patterns, -F, -w, -x, -i, -S, -s, -v, -U and --multiline-dotall, --no-unicode, the --crlf and --null-data line terminators, and -P.

## Context

Uses Snip.RustRegex (BL-057) for the default engine's syntax and its parse error text (`rg: regex parse error:` with the caret diagram, Documentation/Product/Upstreams/Ripgrep.md). -P takes PCRE2 syntax: decide how it maps onto .NET's regex and record an ADR. ripgrep source: crates/regex, crates/pcre2 and crates/matcher (MIT).

## Acceptance criteria

- [x] Unit tests in Snip.Ripgrep.Matcher.UnitTests cover each option named in the goal against matches measured with rg 16.0.0, and the regex parse error text for `(`.
- [x] An ADR records how -P (PCRE2 syntax) is handled.
- [x] The library meets the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30 (Measure-CodeQuality.ps1).

## Notes

- Plan: `RipgrepMatcher.Build(MatcherOptions)` joins the patterns as rg shows them (`(?:p1)|(?:p2)`, -F escaped like the regex crate's `escape`), translates them through `RustRegexTranslator` (or passes them to .NET as they are under -P, ADR-0033), wraps them for -x (which wins over -w) or -w (half word boundaries, rg 14+), and `ExpressionRewriter` rewrites `^`, `$` and `.` for --crlf and --null-data and the Perl classes for --no-unicode. `FindMatches` gives each match; `SelectsLine` applies -v. `PatternFile.ReadPatterns` reads -f (one pattern a line, CRLF trimmed). `SmartCase` follows rg's rule (a literal and no uppercase literal; `\x41` counts as `A`). Line by line the caller passes each line without its terminator; under -U the whole text.
- Every expected match and error text in the tests was measured with rg 16.0.0 (`rg -o -b`), including `(` -> `(?:()` with the caret under the outer group.
- Decided: an empty -e pattern matches every position; no patterns matches nothing (rg -f on an empty file exits 1).
- Quality: Measure-CodeQuality.ps1 -Library Snip.Ripgrep.Matcher.UnitLibrary reports 0 failing members; 133 unit tests.
- Platform: the tests use only strings, no file system or OS text, so they do not depend on the platform.
- Filed BL-069 (--no-unicode ASCII case folding and negated classes in a class) and BL-070 (share fd's full .NET error-kind map through Snip.RustRegex).
- ADR number 0032 was already taken on work/dark-factory (duff), so this lane's ADR is 0033.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 06ac4dcd 97ffe767 5970ef41.
- 2026-12-17: Doing -> Done. Snip.Ripgrep.Matcher builds rg's matcher from every pattern option, with rg's error text; ADR-0033 records -P
