---
id: BL-1001
title: Support \X and (?[...]) in snip search -P
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-27
completed:
---
# BL-1001 — Support \X and (?[...]) in snip search -P

## Goal

`snip search -P` searches for `\X` and `(?[...])` as rg 16.0.0 does.

## Context

Left of BL-995 (ADR-0554). `\C` stays refused: it matches one byte of a character, and snip matches characters.

## Acceptance criteria

- [ ] `\X` gives rg 16.0.0's output in a unit test, and ends its matches where rg does for every pair of characters tried.
- [ ] `(?[...])` gives rg 16.0.0's matches and error texts in unit tests.
- [ ] The `search: -P refuses` line of KnownDifferences.txt says what remains.
- [ ] The changed library meets the quality gates (Measure-CodeQuality.ps1).

## Notes

- `\X`: .NET's `StringInfo.GetNextTextElementLength` is not it. Measured: rg 16.0.0 ends a cluster between a regional indicator and a
  following U+0300, U+200D or U+0903, and between U+0600 and U+1F600, where .NET does not. It needs the grapheme break properties of
  the Unicode Character Database, generated as `Update-UnicodePropertyData.ps1` does, and the rules found by measuring rg.
- `(?[...])` is a syntax of its own, with `!`, `&`, `+`, `|`, `-`, `^` and parentheses over classes and escapes, and faults of its own.

## Log

- 2026-12-27: Created.
- 2026-12-27: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to keep the lanes fed from the deferred tasks
- 2026-12-27: Backlog -> Doing. Criteria at claim: 08d4f69f a1fde7d1 b85b820e af55b009.
