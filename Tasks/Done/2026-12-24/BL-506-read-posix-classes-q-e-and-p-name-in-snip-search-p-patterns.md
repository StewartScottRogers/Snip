---
id: BL-506
title: Read POSIX classes, \Q...\E and (?P=name) in snip search -P patterns as PCRE2 does
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-486]
touches: [Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests, Original/Ripgrep/Snip.Ripgrep.UnitTests/RipgrepPcre2Tests.cs, Conformance/Ripgrep/Snip.Conformance.Ripgrep.IntegrationTests/RipgrepPcre2DifferentialTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Planning/Decisions/ADR-0034-snip-search-reads-pcre2-patterns-with-dotnets-regex.md]
requirement: none
created: 2026-12-22
completed: 2026-12-24
---
# BL-506 — Read POSIX classes, \Q...\E and (?P=name) in snip search -P patterns as PCRE2 does

## Goal

`snip search -P` reads POSIX classes, quoted text and Python backreferences as rg 16.0.0 does, and refuses a group name used twice.

## Context

Found in BL-486, measured on rg 16.0.0. ADR-0034 passes -P patterns to .NET, which reads `[[:upper:]]` as another class, without an error: `-oP "[[:upper:]]+"` and `-P "[[:space:]]s"` find nothing where rg finds matches. `-P "\Qa\E"` and `-P "(?P<n>a)(?P=n)"` are refused with exit 2 where rg searches. `-P "(?P<n>a)(?P<n>b)"` is searched where rg exits 2 with `rg: PCRE2: error compiling pattern at offset 17: two named subpatterns have the same name (PCRE2_DUPNAMES not set)`. Found in BL-485: `-P '\x{e9}'` and `-P '\pL'` are refused with exit 2 too, because .NET knows neither form; rg searches. `CaptureGroups` already finds groups, escapes and classes in a -P pattern, and maps error offsets back.

## Acceptance criteria

- [x] Each command line in Context gives rg 16.0.0's output, error text and exit code in a unit test, and every POSIX class name, also negated (`[[:^digit:]]`), matches what rg matches.
- [x] ADR-0034's consequences and the KnownDifferences.txt line tagged BL-506 say what remains.
- [x] The changed library meets the quality gates (Measure-CodeQuality.ps1).

## Notes

- 2026-12-24: The task named a few constructs, but any pattern .NET reads as something else gives a wrong answer without an error. So `-P` patterns are
  now read whole by a parser of our own and written as a new .NET expression (ADR-0034, rewritten).
- `touches` widened to two new files: `RipgrepPcre2DifferentialTests.cs`, for cases that CI compares with rg, and `RipgrepPcre2Tests.cs`, for the exit
  codes in criterion 1. No other task in `Doing` names their folders.
- Compared with rg 16.0.0 (PCRE2 10.45, Windows) on 27,000 random command lines with the final code (seeds 1101 to 1103): 25,412 the same, 1,381
  refused as not supported, 207 different. By cause: 117 `-U -c` and 13 others with empty matches, which rg counts otherwise in non-ASCII text and on empty lines (BL-755), 29 `--no-unicode`
  (BL-901), 24 `--crlf` with a line that ends in a line feed alone (BL-755 item 17), 24 recursion that rg stops at its JIT stack limit.
- The same comparison found silent wrong matches that the task did not know of, all fixed: `\G` after an empty match, look-behinds of several lengths that
  see their end, `(?>a+){2}`, counted loops with empty turns, and four pairs of letters that .NET leaves out under `InvariantGlobalization`.
- Case folding: no pair missing among 4,239 cased letters, and 82 of 84 class checks on every code point the same with the built snip; the two are `\X`, refused.
- Differential tests of ripgrep: Windows 405 passed, 0 failed, 4 skipped; Linux 404 passed, 1 failed (BL-821), 4 skipped. The pinned rg has PCRE2 10.45 on both.
- Follow-up: BL-897 (`\K` and scripts), BL-900, BL-901, BL-898 (an unhandled .NET exception that the default engine has too), BL-899 (letters the default engine does not fold).

## Log

- 2026-12-22: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 0cae67f5 49b3d972 af55b009.
- 2026-12-24: Doing -> Done. snip search -P reads patterns as PCRE2 10.45 does and refuses what .NET cannot match the same; follow-ups filed.
