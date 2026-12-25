---
id: BL-936
title: Match with backslash w the characters rg counts as word characters in snip search
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-899]
touches: [Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests]
requirement: none
created: 2026-12-24
completed:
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

- [ ] `\w` and `\W`, alone and in a class, match the same characters up to U+FFFF as rg 16.0.0; the count is in Notes.
- [ ] `\b`, `\B` and `-w` beside U+0903 and `Ⅰ` give rg's output in a differential test.
- [ ] A search for `\w+` on a large file takes no longer than before, within what a second run differs.
- [ ] The changed library meets the quality gates (Measure-CodeQuality.ps1).

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 7327f620 54c5799b 04b43eeb af55b009.
