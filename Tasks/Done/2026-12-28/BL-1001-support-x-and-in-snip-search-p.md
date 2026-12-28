---
id: BL-1001
title: Support \X and (?[...]) in snip search -P
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Ripgrep/Snip.Ripgrep.UnitTests/RipgrepPcre2Tests.cs, Documentation/Planning/Decisions, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-27
completed: 2026-12-27
---
# BL-1001 — Support \X and (?[...]) in snip search -P

## Goal

`snip search -P` searches for `\X` and `(?[...])` as rg 16.0.0 does.

## Context

Left of BL-995 (ADR-0554). `\C` stays refused: it matches one byte of a character, and snip matches characters.

## Acceptance criteria

- [x] `\X` gives rg 16.0.0's output in a unit test, and ends its matches where rg does for every pair of characters tried.
- [x] `(?[...])` gives rg 16.0.0's matches and error texts in unit tests.
- [x] The `search: -P refuses` line of KnownDifferences.txt says what remains.
- [x] The changed library meets the quality gates (Measure-CodeQuality.ps1).

## Notes

- `\X`: .NET's `StringInfo.GetNextTextElementLength` is not it. Measured: rg 16.0.0 ends a cluster between a regional indicator and a
  following U+0300, U+200D or U+0903, and between U+0600 and U+1F600, where .NET does not. It needs the grapheme break properties of
  the Unicode Character Database, generated as `Update-UnicodePropertyData.ps1` does, and the rules found by measuring rg.
- `(?[...])` is a syntax of its own, with `!`, `&`, `+`, `|`, `-`, `^` and parentheses over classes and escapes, and faults of its own.

- Done (ADR-0562). The grapheme kinds come from .NET's own text elements beside fixed characters, so no data was added; rg's rules are
  in `Pcre2GraphemeClusters`. Compared with rg 16.0.0: the same bytes for every code point in sixteen settings, for 29 patterns over
  30,000 random lines, and for 2,494 patterns with `(?[`.
- Widened `touches`: `RipgrepPcre2Tests.cs` pinned the refusal of `\X`, and the ADR and its index row are new.

## Log

- 2026-12-27: Created.
- 2026-12-27: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to keep the lanes fed from the deferred tasks
- 2026-12-27: Backlog -> Doing. Criteria at claim: 08d4f69f a1fde7d1 b85b820e af55b009.
- 2026-12-27: Doing -> Done. snip search -P takes \X and (?[...]) as rg 16.0.0 does (ADR-0562); \C alone stays refused.
