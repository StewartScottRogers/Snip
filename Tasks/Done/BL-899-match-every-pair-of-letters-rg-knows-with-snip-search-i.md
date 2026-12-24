---
id: BL-899
title: Match every pair of letters rg knows with snip search -i
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-506]
touches: [Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests, Conformance/Ripgrep/Snip.Conformance.Ripgrep.IntegrationTests, Documentation/Planning/Decisions/ADR-0034-snip-search-reads-pcre2-patterns-with-dotnets-regex.md]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-899 — Match every pair of letters rg knows with snip search -i

## Goal

`snip search -i` finds a letter in every form in which rg 16.0.0 finds it.

## Context

Found in BL-506. The built `snip search -i s` does not find `ſ` (U+017F), which rg 16.0.0 finds, and prints no error. The other pairs missing in the built command are U+0390 and U+1FD3, U+03B0 and U+1FE3, and U+FB05 and U+FB06. The console is built with `InvariantGlobalization`, in which .NET folds fewer letters, so unit tests, which run without it, pass. With `-P` the pairs are added since BL-506 (`Pcre2Characters.AddedForms`). BL-505 is about `--no-unicode`.

To find what is missing, write a file with one line for each code point and compare `rg -aiP` or `rg -ai` with the built snip on classes of the cased letters whose number has a given bit set, for each of the 17 bits: a missing pair differs in one of them.

## Acceptance criteria

- [x] `-i -c` with each of `s`, `\x{17f}`, `\x{390}`, `\x{1fe3}` and `\x{fb05}` gives rg 16.0.0's output on a text with the letters in Context, in a differential test that runs the built snip.
- [x] The comparison in Context finds no pair that rg folds and the built snip does not; the count is in Notes.
- [x] The changed library meets the quality gates (Measure-CodeQuality.ps1).

## Notes

- Decisions are in ADR-0034. `CaseFolding` holds the letters rg 16.0.0 takes for one another, measured for every code point: 2,938 letters in 1,454
  groups, 2,374 of them up to U+FFFF. The missing pairs did not depend on `InvariantGlobalization` alone: .NET's regular expressions leave them out with either setting.
- Up to U+FFFF the built snip missed 50 pairs before this task, not only those in Context, and matched none that rg does not. In Context's
  comparison, for each of 17 bits set and not set, 332 lines differed before and none after, in either direction.
- On every code point `\p{Lu}`, `\p{Ll}`, `\p{Lt}`, `\p{M}`, `\P{Lu}`, `\P{Ll}`, `[[:upper:]]`, ranges and negated classes under `-i` now differ from rg only
  past U+FFFF (BL-817). Before, `\p{Lt}` matched 2,545 characters too many.
- `-S` now heeds case for `Ⅰ` and `Ⓐ`, and backreferences with `-P` find `σς`. Globs (`--iglob`, `-t`) fold ASCII letters only in both programs, and already agreed.
- 1,500 random patterns with `-i`, `-S`, `-s`, `-w`, `-x`, `-F` and `(?i)`, 951 of which found something, gave rg's output.
- 700 more with `-P`, 353 of which found something, did too.
- Processor time on 54 MB, least of 11 on a busy computer, before, before once more, and after: `-i -c needle` 1.11, 1.06 and 1.08 s; `-i -c session` 1.23, 1.14 and
  1.02 s; `-i -o class` 1.53, 1.50 and 1.61 s.
- Differential tests on the final code: Linux 452 passed, 0 failed, 4 skipped; Windows 451 passed, 1 failed (`Log_OnSeveralThreads_HasTheSameLines`, BL-821), 4 skipped.
- Found and filed: BL-912 (`snip find` has the same gaps), BL-913 (`\w` lacks 392 characters that rg's has).

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 2ce1c908 faee16a3 af55b009.
- 2026-12-24: Doing -> Done. snip search ignoring case finds every form of a letter up to U+FFFF that rg 16.0.0 finds, and no other.
