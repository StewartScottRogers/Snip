---
id: BL-755
title: Close the small differences from rg left by snip search -U and --null-data
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-479]
touches: [Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitTests, Original/Ripgrep/Snip.Ripgrep.UnitTests, Conformance/Ripgrep/Snip.Conformance.Ripgrep.IntegrationTests, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-755 — Close the small differences from rg left by snip search -U and --null-data

## Goal

`snip search` gives rg 16.0.0's bytes and exit code on the command lines listed under Context.

## Context

Found in BL-479 by comparing about 5,800 command lines with rg 16.0.0 (Windows); every other difference left there belongs to
BL-483, BL-484 or BL-485. ADR-0301 describes the design. The files: `a.txt` holds `one`, `beta`, `two one`, `beta x`, `end`.

1. Closed by BL-485.
2. Closed by BL-485.
3. `-U --null-data` with `^` or `$`, as in `-U --null-data -o ^t` on `one\0two\nthree\0`: rg sees the NUL before `two` and does not
   match there. snip passes each record by itself, so it does.
4. `-U -o '(?-m)d$' a.txt`: rg finds nothing, because `$` is then only the very end. .NET also matches before a last line feed.
5. Closed by BL-506.
6. `-v -m2 -B1 '\S'`, also without `-U`, on two empty lines followed by lines of text: rg prints the third line as context, snip does not
   (`LineSelection`; rg's `match_by_line_fast_invert`).
7. `--count-matches 'x*'` on `café`: rg counts 6, because an empty match may lie between the bytes of a character. snip counts 5.
8. `--crlf '\s$'` on lines that end in CR LF: rg takes the carriage return out of `\s` and finds nothing, snip prints the lines.

Found in BL-484, on a file of lines `hello N` and `line N filler`:

9. `-v --stop-on-nonmatch hello`: rg passes over the first matching line after the lines it reports, and stops only at a later one
   (`match_by_line_fast_invert`). It prints other lines and, also with `-m1`, counts other bytes searched.
10. `--json '\Ahello'` and `(?-m)^hello`: rg prints the lines but, past the first of a buffer, no submatches, and `--stats` counts fewer
   matches, because it looks for them in the whole buffer.
11. `-U -v -m2 'hello \d+\n' --stats`: rg counts the matches in the lines it still prints after the limit (`--json` lists them); snip counts none.
12. `-z` (`--pre` starts its program the same way, not measured) on a file with a NUL byte past the first reads, or with `-v -m1`: rg reads the program's output 32 KiB at a
   time, but the pipe that .NET's `Process` makes gives 4 or 8 KiB, so snip finds the NUL byte later, prints more lines and counts other bytes
   (ADR-0340). It needs a pipe of our own making, in `SystemChildProcessStarter`.

Found in BL-485:

13. `\B` on `a\x80b`, where a letter is followed by a stray continuation byte: rg takes the byte before `b` for the `a` and finds `\B` there; snip does not.
14. `-P --stats -x '(x{1})?'` and `-P -r '<$0>' '\d{0,2}^'` on an empty line: rg prints the line but counts and replaces no match in it; snip does.
15. `--crlf --engine=auto '[\r\n]'`: rg falls back to PCRE2, which matches the line feed; snip finds nothing.
16. `-U -c 'x{0}'` on seven lines: rg counts 7, snip counts 46, one for each empty match; and `-U -o 'x{0}'` prints 46 empty lines in rg and none in snip.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only rare combinations of options and patterns show it. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- Each command line in Context gives rg 16.0.0's bytes and exit code, in unit tests.
- The case tagged BL-755 in RipgrepKnownDifferenceTests passes and is moved to RipgrepOptionDifferentialTests, and its line in KnownDifferences.txt is removed.
- The changed libraries meet the quality gates (Measure-CodeQuality.ps1).

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only rare combinations of options and patterns show it.
