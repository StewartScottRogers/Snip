---
id: BL-897
title: Support backslash K and scripts such as p{Greek} in snip search -P patterns
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-506]
touches: [Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Planning/Decisions/ADR-0034-snip-search-reads-pcre2-patterns-with-dotnets-regex.md, Original/Ripgrep/Snip.Ripgrep.UnitTests/RipgrepMatchStartTests.cs, Original/Ripgrep/Snip.Ripgrep.UnitTests/RipgrepPcre2Tests.cs, THIRD-PARTY-NOTICES.txt]
requirement: none
created: 2026-12-24
completed: 2026-12-26
---
# BL-897 — Support backslash K and scripts such as p{Greek} in snip search -P patterns

## Goal

`snip search -P` finds what rg 16.0.0 finds with `\K` and with the scripts and binary properties PCRE2 10.45 knows.

## Context

Found in BL-506 (ADR-0034): both are common in patterns written for `rg -P`, and snip refuses them, as in `rg: PCRE2: error compiling pattern at offset 4: snip search does not support \K`.

- `\K` starts the match where it stands. An empty capture written at each `\K`, with the last one that captured taken as the match's start in `CapturedMatch`, would do it. PCRE2 refuses it in a look-around, which `Pcre2Checks` already does. Measure what rg does when the next match is looked for, and with `-w`, `-x`, `-r`, `--json` and `--count-matches`.
- `Pcre2PropertyNames` lists the names rg takes: scripts (with `sc:`, `scx:`), bidirectional classes and binary properties such as `Alphabetic`. .NET has no tables for them, so they need data. Unicode's own data files (their licence recorded first, ADR-0003) or ranges measured with rg on every code point are two ways. `\p{Greek}` alone means the script extensions; check.

## Acceptance criteria

- [x] `a\Kb`, `\Ka` and `(?:a\K)*b` give rg 16.0.0's output with `-o`, `-r` and `--json` in unit tests.
- [x] Every name in `Pcre2PropertyNames` matches the code points rg 16.0.0 matches, or the ones still refused are listed in ADR-0034.
- [x] ADR-0034 and the `search: -P refuses` line of KnownDifferences.txt say what remains.
- [x] The changed library meets the quality gates (Measure-CodeQuality.ps1).

## Notes

- Touches widened for the command-level tests of `-o`, `-r` and `--json`, and for the notice of the Unicode data (no other task in Doing names them).
- Properties come from the Unicode 16.0.0 data files (Unicode License V3), not from measured ranges; rg was used to check them.

## Log

- 2026-12-24: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: fc83d872 96c8b26f 6bd083a1 af55b009.
- 2026-12-26: Doing -> Done. -P takes \K and the scripts, bidirectional classes and binary properties of Unicode 16.0.0, each name compared with rg 16.0.0 on every code point.
