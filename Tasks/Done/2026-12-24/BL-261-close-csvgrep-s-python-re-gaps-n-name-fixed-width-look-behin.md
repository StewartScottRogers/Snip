---
id: BL-261
title: Close csvgrep's Python re gaps: \N{name}, fixed-width look-behind and code point positions
priority: Low
assignee: Claude
pipeline: direct
depends-on: [BL-147]
touches: [Original/Csvkit/Snip.Csvkit.Csvgrep.UnitLibrary/PythonRegexTranslation.cs, Original/Csvkit/Snip.Csvkit.Csvgrep.UnitLibrary/PythonRegexTranslation.Escapes.cs, Original/Csvkit/Snip.Csvkit.Csvgrep.UnitTests/PythonRegexTests.cs]
requirement: none
created: 2026-12-17
completed: 2026-12-24
---
# BL-261 — Close csvgrep's Python re gaps: \N{name}, fixed-width look-behind and code point positions

## Goal

`snip csv csvgrep -r` accepts and rejects exactly the patterns CPython 3.14's `re` does, in the places ADR-0120 lists as still differing.

## Context

BL-147 ported csvgrep with `PythonRegex` (ADR-0120), a single-pass translation of CPython 3.14's `Lib/re/_parser.py`. ADR-0120's "Known differences" lists what it leaves: `\N{name}` (needs a Unicode character name table, built by hand from the Unicode data CPython 3.14 ships, BCL only), CPython's "look-behind requires fixed-width pattern" check (.NET accepts variable width), error positions counted in code points rather than UTF-16 units after an astral character, astral characters inside a class, Python's `\S` and `\W` inside a class (currently .NET's), and "the repetition number is too large" (OverflowError) for a repeat count of 2**32-1 or more.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only unusual regular expressions show it. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- `\N{EM DASH}` translates to U+2014 and an unknown name gives CPython's `undefined character name 'X'` error at its position.
- A variable-width look-behind gives `look-behind requires fixed-width pattern` with no position, as CPython does.
- Error positions after an astral character count code points, and an astral character or range inside a class matches that code point.
- Each case has a unit test in `PythonRegexTests` citing the `_parser.py` line, and Snip.Csvkit.Csvgrep.UnitLibrary still meets the coverage and complexity gates.

## Log

- 2026-12-17: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only unusual regular expressions show it.
