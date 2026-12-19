---
id: BL-262
title: Make csvgrep conditional group references match CPython: bad character in non-identifier names
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Original/Csvkit/Snip.Csvkit.Csvgrep.UnitLibrary/PythonRegexTranslation.cs, Original/Csvkit/Snip.Csvkit.Csvgrep.UnitTests/PythonRegexTests.cs]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-262 — Make csvgrep conditional group references match CPython: bad character in non-identifier names

## Goal

`(?(1a)a)` and `(?(a-b)x)` raise CPython 3.14's "bad character in group name" instead of "unknown group name".

## Context

OpenConditional in PythonRegexTranslation skipped the identifier check CPython's _parser.py applies to a conditional's group reference. Found while chasing a CI branch-coverage failure (run 50117766049).

## Acceptance criteria

- [x] `(?(1a)a)` and `(?(a-b)x)` give "bad character in group name" at position 3 (PythonRegexTests DataRows).
- [x] Snip.Csvkit.Csvgrep.UnitLibrary has 0 failing members in Measure-CodeQuality.ps1.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 5a7d10a2 bdd156ab.
- 2026-12-17: Doing -> Done. Conditional group references now follow CPython's identifier/number split; Csvgrep tests green, 0 failing members.
