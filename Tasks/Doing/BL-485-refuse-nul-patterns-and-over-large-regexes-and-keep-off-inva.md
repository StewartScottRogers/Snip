---
id: BL-485
title: Refuse NUL patterns and over-large regexes, and keep . off invalid UTF-8, as rg does
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-066]
touches: [Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests, Original/Ripgrep/Snip.Ripgrep.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.UnitTests]
requirement: none
created: 2026-12-22
completed:
---
# BL-485 — Refuse NUL patterns and over-large regexes, and keep . off invalid UTF-8, as rg does

## Goal

The matcher closes three differences from rg 16.0.0 found by comparing `snip search` with it, and `--regex-size-limit` works.

## Context

Measured on rg 16.0.0 in BL-066:
- `rg 'a\x00' src` without -a: `rg: pattern contains "\0" but it is impossible to match`, a blank line, `Consider enabling text mode with the --text flag (or -a for short). Otherwise,` and `binary detection is enabled and matching a NUL byte is impossible.`, exit 2. snip searches and exits 1.
- `rg '\w{500}{5}' src`: `rg: compiled regex exceeds size limit of 104857600`, exit 2. snip exits 1. `--regex-size-limit` is refused as not ported.
- `rg -o . f` skips a byte that is not UTF-8 (Latin-1 E9). snip matches it, because .NET decodes it to U+FFFD.

## Acceptance criteria

- [ ] The first two command lines give rg 16.0.0's stderr and exit code in unit tests.
- [ ] `-o .` on a line with an invalid byte prints only the characters rg prints, in a unit test.
- [ ] `--regex-size-limit` is applied, and gone from RipgrepUnportedOptions and from `snip --ai-help`'s refused list.
- [ ] The changed libraries meet the quality gates (Measure-CodeQuality.ps1).

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 18c23fd6 e407b6b2 6ffdf4d1 db405df1.
