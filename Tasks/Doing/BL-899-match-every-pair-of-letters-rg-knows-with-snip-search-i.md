---
id: BL-899
title: Match every pair of letters rg knows with snip search -i
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-506]
touches: [Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests, Conformance/Ripgrep/Snip.Conformance.Ripgrep.IntegrationTests]
requirement: none
created: 2026-12-24
completed:
---
# BL-899 — Match every pair of letters rg knows with snip search -i

## Goal

`snip search -i` finds a letter in every form in which rg 16.0.0 finds it.

## Context

Found in BL-506. The built `snip search -i s` does not find `ſ` (U+017F), which rg 16.0.0 finds, and prints no error. The other pairs missing in the built command are U+0390 and U+1FD3, U+03B0 and U+1FE3, and U+FB05 and U+FB06. The console is built with `InvariantGlobalization`, in which .NET folds fewer letters, so unit tests, which run without it, pass. With `-P` the pairs are added since BL-506 (`Pcre2Characters.AddedForms`). BL-505 is about `--no-unicode`.

To find what is missing, write a file with one line for each code point and compare `rg -aiP` or `rg -ai` with the built snip on classes of the cased letters whose number has a given bit set, for each of the 17 bits: a missing pair differs in one of them.

## Acceptance criteria

- [ ] `-i -c` with each of `s`, `\x{17f}`, `\x{390}`, `\x{1fe3}` and `\x{fb05}` gives rg 16.0.0's output on a text with the letters in Context, in a differential test that runs the built snip.
- [ ] The comparison in Context finds no pair that rg folds and the built snip does not; the count is in Notes.
- [ ] The changed library meets the quality gates (Measure-CodeQuality.ps1).

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 2ce1c908 faee16a3 af55b009.
