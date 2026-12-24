---
id: BL-829
title: Read -g, --pre-glob and ripgrep 16 ignore-file lines through one shared glob line reader
priority: Low
assignee: Claude
pipeline: direct
depends-on: [BL-576]
touches: [Shared/Globset/Snip.Globset.UnitLibrary, Shared/Globset/Snip.Globset.UnitTests, Shared/Ignore/Snip.Ignore.UnitLibrary/IgnoreRules.cs, Original/Ripgrep/Snip.Ripgrep.UnitLibrary/Selecting/OverrideGlobs.cs, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitLibrary/Preprocessing/PreprocessorGlobs.cs]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-829 — Read -g, --pre-glob and ripgrep 16 ignore-file lines through one shared glob line reader

## Goal

One reader in a shared library turns a glob line into its glob, its `!` and its errors for `-g`, `--pre-glob` and ignore files.

## Context

Found in BL-576. `OverrideGlobs` (Snip.Ripgrep.UnitLibrary) and `PreprocessorGlobs` (Snip.Ripgrep.Searcher.UnitLibrary) read a value the
same way: trailing spaces, `#`, `!`, blank globs, then a strict parse that refuses an unclosed `[`. `IgnoreRules` (Snip.Ignore) holds
the same trimming of trailing spaces, but keeps an unclosed `[` as itself. The two ripgrep libraries both reference Snip.Globset.

## Acceptance criteria

- [x] No line in `KnownDifferences.txt` is needed: the output is the same before and after.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: shares code; the output stays the same.

The criteria before that, none of them ticked:

- The trimming of trailing spaces and the strict parse are each written once, and OverrideGlobs, PreprocessorGlobs and IgnoreRules use them.
- The unit tests of all three, unchanged, and the ripgrep differential tests pass.
- Measure-CodeQuality.ps1 passes for the changed libraries.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: aaa7aa4b.
- 2026-12-24: Doing -> Done. Not built, by the rule of ADR-0395 (BL-928): shares code; the output stays the same.
