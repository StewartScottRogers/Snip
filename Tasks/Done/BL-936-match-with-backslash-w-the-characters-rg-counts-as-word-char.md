---
id: BL-936
title: Match with backslash w the characters rg counts as word characters in snip search
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-899]
touches: [Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests, Shared/RustRegex, Conformance/Ripgrep/Snip.Conformance.Ripgrep.IntegrationTests, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-24
completed: 2026-12-25
---
# BL-936 — Match with backslash w the characters rg counts as word characters in snip search

## Goal

In `snip search`, `\w`, `\W`, `\b`, `\B` and `-w` take for word characters what rg 16.0.0 takes.

## Context

Found in BL-899. Of the characters up to U+FFFF rg's `\w` matches 392 that snip's does not, such as U+0903, U+0488, `Ⅰ` and `Ⓐ`: spacing and
enclosing marks (Mc, Me), letter numbers (Nl) and the symbols that Unicode calls alphabetic. None is matched by snip alone. The default engine's
expressions keep .NET's `\w`, which is smaller; with `-P` the classes were measured (ADR-0034). Characters past U+FFFF are BL-817.

To see them, run both programs with `-aN` and `\w` on a file with one line for each code point.

## Acceptance criteria

- [x] `\w` and `\W`, alone and in a class, match the same characters up to U+FFFF as rg 16.0.0; the count is in Notes.
- [x] `\b`, `\B` and `-w` beside U+0903 and `Ⅰ` give rg's output in a differential test.
- [x] A search for `\w+` on a large file takes no longer than before, within what a second run differs.
- [x] The changed library meets the quality gates (Measure-CodeQuality.ps1).

## Notes

- `touches` was widened: `Shared/RustRegex` holds the word characters and `\b{start}`, and `snip find` had the same fault; the differential tests and
  `KnownDifferences.txt` are the other two. No other task named them. `Conformance/Fd` was left alone, since BL-929 has it: what fd 10.5.2 finds was measured by
  hand and is in the unit tests of `Snip.RustRegex`.
- rg's `\w` matches 50,811 characters up to U+FFFF, of which snip left out 392. Now `\w` and `\W`, alone and in classes, match the same on every one.
- `\b`, `\B` and `-w` are right past U+FFFF too (ADR-0435). `snip find` keeps .NET's `\b` and `\B` (`KnownDifferences.txt`).
- `\w+` with `--count-matches`, processor time of 30 runs each in turn, old and new: 17 MB of plain text, least 1,828 and 1,859 ms, median 2,422 and 2,461 ms,
  new slower in 17; the same text with emoji, least 2,281 and 2,125 ms, median 2,953 and 2,922 ms, new slower in 12.
- `[^a-z]+\b-` finds no match, before this task too: BL-958.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 7327f620 54c5799b 04b43eeb af55b009.
- 2026-12-25: Doing -> Done. Same matches as rg 16.0.0 on every character.
