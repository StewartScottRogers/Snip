---
id: BL-755
title: Close the small differences from rg left by snip search -U and --null-data
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-479]
touches: [Original/Ripgrep/Snip.Ripgrep.Options.UnitLibrary/Flags/RipgrepInputAndSearchFlags.cs, Original/Ripgrep/Snip.Ripgrep.Options.UnitTests/Flags/RipgrepFlagParsingTests.cs, Documentation/Planning/Decisions/ADR-0078-ripgrep-no-unicode-folds-case-for-ascii-letters-only.md, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitTests, Original/Ripgrep/Snip.Ripgrep.UnitTests, Conformance/Ripgrep/Snip.Conformance.Ripgrep.IntegrationTests, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Original/Ripgrep/Snip.Ripgrep.UnitLibrary/Searching/PrintedMatchFinder.cs, Original/Ripgrep/Snip.Ripgrep.UnitLibrary/Searching/MatchReporter.cs, Original/Ripgrep/Snip.Ripgrep.Printer.UnitLibrary/Standard/SearchedLine.cs, Original/Ripgrep/Snip.Ripgrep.Printer.UnitLibrary/Standard/StandardLineWriter.cs, Documentation/Planning/Decisions/ADR-0340-snip-search-follows-ripgrep-s-buffer-and-position-to-count-the-bytes-searched.md, Documentation/Planning/Decisions/ADR-0519-snip-search-s-printer-looks-for-matches-with-the-buffer-before-a-line-in-view.md, Documentation/Planning/Decisions/README.md, Documentation/Planning/Decisions/ADR-0566-snip-search-marks-the-stray-continuation-bytes-that-rg-s-word-boundaries-read-past.md, Shared/ProgramStart/Snip.ProgramStart.UnitLibrary/WindowsSpawn.cs, Shared/ProgramStart/Snip.ProgramStart.UnitLibrary/WindowsSpawnRequest.cs, Shared/ProgramStart/Snip.ProgramStart.UnitLibrary/CLAUDE.md]
requirement: none
created: 2026-12-23
completed: 2026-12-28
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

- [x] Each command line in Context gives rg 16.0.0's bytes and exit code, in unit tests.
- [x] The case tagged BL-755 in RipgrepKnownDifferenceTests passes and is moved to RipgrepOptionDifferentialTests, and its line in KnownDifferences.txt is removed.
- [x] The changed libraries meet the quality gates (Measure-CodeQuality.ps1).

## Notes

- 2026-12-24 (BL-928): Raised from Low to Normal, because it meets the rule of ADR-0395: `--crlf '\s$'`, the usual search for blanks at the end of a line in a Windows file, prints every line, where rg prints only those with blanks (item 8). Do that one first.
- 2026-12-24: Item 8 was wider than written: `--crlf '^$'` also printed every line of a Windows file, because the text of a line kept its carriage return. Found and fixed with it: `-x -w` and `-w -x` heeded the first, where the last one wins (`touches` widened to the options).
- 2026-12-24: Items 4, 15 and 16 give rg's bytes too. `touches` names ADR-0078 for the new name of `AsciiRewriter`.
- 2026-12-24: Items 3, 6, 7 and 9 to 14 are far from ordinary use, and by ADR-0395 each is noted in `KnownDifferences.txt` and not a task. The part of the line there about `--crlf` is gone; the first criterion stays open for those items.
- 2026-12-27: Stewart asked for the deferred work. Items 3, 6, 7, 9, 10, 11 and 14 now give rg's bytes (ADR-0519); `touches` widened to the match finder, the reporter, two printer files and the ADRs (no task in Doing names them).
- 2026-12-27: Left, each with its reason in `KnownDifferences.txt`: item 12 (.NET 10's `Process` gives no way to hand a program a larger pipe) and item 13 (.NET strings hold no bytes that are not UTF-8). Also left there: `--crlf -U -P` with `\s\z`, and corners of `--null-data` without `-U`, of `--crlf` on LF files and of `-v -m` that comparisons with generated command lines showed. So the first criterion stays open.
- 2026-12-27: Items 12 and 13 give rg's bytes too. 12: the earlier reason was wrong for Windows, where `WindowsSpawn` can make the pipe: rg's programs get a 64 KiB pipe, and `snip search` now gives the same (ADR-0340). A unit test feeds the output in gzip's 32 KiB pieces; `RipgrepProgramStartDifferentialTests` compares with rg through real gzip. 13: stray bytes are marked in a second string (ADR-0566). `touches` widened to the two `WindowsSpawn` files (no task in Doing named them) and ADR-0566.
- 2026-12-27: BL-1003, claimed while this ran, asks for the same move of rg's Windows start to `WindowsSpawn`, which item 12 needed here: what is left of it is to measure and compare the command line rg gives a program of a quoted `PATH` directory.
- 2026-12-27: Every command line of the list was run against rg 16.0.0 and gives its bytes and exit code; `RipgrepListedDifferencesTests` pins them. Still in `KnownDifferences.txt`, none a command line of the list: `-U -P --crlf` `\s\z` (PCRE2 skips between CR and LF only after its start optimizations tried the CR); `--null-data` anchors and the empty half boundary of ADR-0566 (both follow how rg's engine picks candidate lines); `--crlf` on LF files with `-v`, and `-v --stop-on-nonmatch -m --null-data`, where rg also panics (far from ordinary use, ADR-0395).

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Meets the rule of ADR-0395, so Normal; see Notes (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: edc03e87 6fca4f83 db405df1.
- 2026-12-24: Doing -> Deferred. Items 4, 8, 15 and 16 are done and pushed (f38cb82d). Items 3, 6, 7 and 9 to 14 are far from ordinary use and noted in KnownDifferences.txt by ADR-0395, so the first criterion stays open. Revisit only if a user reports one.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to work the deferred tasks, best first
- 2026-12-27: Backlog -> Doing. Criteria at claim: edc03e87 6fca4f83 db405df1.
- 2026-12-27: Doing -> Deferred. Items 3, 6, 7, 9, 10, 11 and 14 give rg's bytes. Items 12, 13 and a few corners cannot be or were not done and are listed in KnownDifferences.txt, so the first criterion stays open.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to cherry pick more deferred tasks into the backlog
- 2026-12-27: Backlog -> Doing. Criteria at claim: edc03e87 6fca4f83 db405df1.
- 2026-12-28: Doing -> Done. Every command line of the list gives rg 16.0.0's bytes and exit code, items 12 and 13 included; the corners left are in KnownDifferences.txt.
