---
id: BL-486
title: Expand capture groups in snip search --replace
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-066]
touches: [Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests, Original/Ripgrep/Snip.Ripgrep.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.UnitTests]
requirement: none
created: 2026-12-22
completed:
---
# BL-486 — Expand capture groups in snip search --replace

## Goal

`snip search -r` expands `$1`, `$name` and `${name}` as rg 16.0.0 does.

## Context

`ReplacementTemplate` in Snip.Ripgrep reads the template already but expands only ``, because RipgrepMatcher.FindMatches gives no groups; other names are refused with exit 2. Measured on rg 16.0.0: a name takes as many of [0-9A-Za-z_] as it can (`-r 'a$0b$$'` prints `a$`), and a group that does not exist expands to nothing.

## Acceptance criteria

- [ ] Numbered, named and missing groups, with the default engine and with -P, give rg 16.0.0's bytes in unit tests, also with --json.
- [ ] The refusal of `-r` is gone from RipgrepUnportedOptions and from `snip --ai-help`.
- [ ] The changed libraries meet the quality gates (Measure-CodeQuality.ps1).

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 44b3ae69 52f2488a db405df1.
