---
id: BL-486
title: Expand capture groups in snip search --replace
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-066]
touches: [Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests, Original/Ripgrep/Snip.Ripgrep.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.UnitTests, Conformance/Ripgrep/Snip.Conformance.Ripgrep.IntegrationTests, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Planning/Decisions/ADR-0034-snip-search-reads-pcre2-patterns-with-dotnets-regex.md]
requirement: none
created: 2026-12-22
completed: 2026-12-22
---
# BL-486 — Expand capture groups in snip search --replace

## Goal

`snip search -r` expands `$1`, `$name` and `${name}` as rg 16.0.0 does.

## Context

`ReplacementTemplate` in Snip.Ripgrep reads the template already but expands only ``, because RipgrepMatcher.FindMatches gives no groups; other names are refused with exit 2. Measured on rg 16.0.0: a name takes as many of [0-9A-Za-z_] as it can (`-r 'a$0b$$'` prints `a$`), and a group that does not exist expands to nothing.

## Acceptance criteria

- [x] Numbered, named and missing groups, with the default engine and with -P, give rg 16.0.0's bytes in unit tests, also with --json.
- [x] The refusal of `-r` is gone from RipgrepUnportedOptions and from `snip --ai-help`.
- [x] The changed libraries meet the quality gates (Measure-CodeQuality.ps1).

## Notes

- `touches` also names Conformance/Ripgrep, KnownDifferences.txt and ADR-0034, which this task changed; no task in Doing had them. ADR-0176 is in use by BL-492, so its list of refused options is left to BL-507.
- .NET numbers unnamed groups before named ones; `CaptureGroups` writes explicit numbers so that `$1` and `\1` follow the opening order. With -P, `(?P<name>` is now read too.
- `--no-unicode` with a k or s in a group name, a `\k<name>` or a `\p{...}` broke the expression, and the first ended snip with an unhandled exception. Fixed in `ExpressionRewriter`, which also mangled `(?s)`; `\x{6B}` is now held to ASCII as k is.
- 73 command lines were compared with rg 16.0.0. The differences left are not about capture groups in -r: BL-505 (--no-unicode) and BL-506 (-P syntax).

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 44b3ae69 52f2488a db405df1.
- 2026-12-22: Doing -> Done. snip search -r expands numbered, named and missing groups as rg 16.0.0 does, with both engines and --json
