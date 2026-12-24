---
id: BL-506
title: Read POSIX classes, \Q...\E and (?P=name) in snip search -P patterns as PCRE2 does
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-486]
touches: [Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Planning/Decisions/ADR-0034-snip-search-reads-pcre2-patterns-with-dotnets-regex.md]
requirement: none
created: 2026-12-22
completed:
---
# BL-506 — Read POSIX classes, \Q...\E and (?P=name) in snip search -P patterns as PCRE2 does

## Goal

`snip search -P` reads POSIX classes, quoted text and Python backreferences as rg 16.0.0 does, and refuses a group name used twice.

## Context

Found in BL-486, measured on rg 16.0.0. ADR-0034 passes -P patterns to .NET, which reads `[[:upper:]]` as another class, without an error: `-oP "[[:upper:]]+"` and `-P "[[:space:]]s"` find nothing where rg finds matches. `-P "\Qa\E"` and `-P "(?P<n>a)(?P=n)"` are refused with exit 2 where rg searches. `-P "(?P<n>a)(?P<n>b)"` is searched where rg exits 2 with `rg: PCRE2: error compiling pattern at offset 17: two named subpatterns have the same name (PCRE2_DUPNAMES not set)`. Found in BL-485: `-P '\x{e9}'` and `-P '\pL'` are refused with exit 2 too, because .NET knows neither form; rg searches. `CaptureGroups` already finds groups, escapes and classes in a -P pattern, and maps error offsets back.

## Acceptance criteria

- [ ] Each command line in Context gives rg 16.0.0's output, error text and exit code in a unit test, and every POSIX class name, also negated (`[[:^digit:]]`), matches what rg matches.
- [ ] ADR-0034's consequences and the KnownDifferences.txt line tagged BL-506 say what remains.
- [ ] The changed library meets the quality gates (Measure-CodeQuality.ps1).

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 0cae67f5 49b3d972 af55b009.
