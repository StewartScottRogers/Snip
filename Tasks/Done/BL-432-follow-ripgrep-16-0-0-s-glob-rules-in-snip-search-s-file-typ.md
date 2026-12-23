---
id: BL-432
title: Follow ripgrep 16.0.0's glob rules in snip search's file types and pre-globs
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-035]
touches: [Original/Ripgrep/Snip.Ripgrep.Options.UnitLibrary/FileTypes, Original/Ripgrep/Snip.Ripgrep.Options.UnitTests/FileTypes, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitLibrary/Preprocessing/PreprocessorGlobs.cs, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitTests/Preprocessing]
requirement: none
created: 2026-12-21
completed: 2026-12-22
---
# BL-432 — Follow ripgrep 16.0.0's glob rules in snip search's file types and pre-globs

## Goal

The globs of `--type-add` and `--pre-glob` in snip search's parts follow the pinned ripgrep 16.0.0, not 15.1.0.

## Context

ADR-0009 (amendment), BL-035. `FileTypeTable` and `PreprocessorGlobs` parse with the default
`GlobRules.BeforeRipgrep16`, which is what fd and bat need. Measured on rg 16.0.0:

- `--type-add 'zz:<101 {>m<101 }>' -tzz` exits 2 with `error parsing glob '...': alternate groups nested too deeply`;
  100 groups are accepted. `FileTypeGlobErrorText` has no arm for `GlobSyntaxError.AlternatesNestedTooDeeply`: its
  default arm would give the dangling-backslash text.
- `--pre CMD --pre-glob / x n` runs CMD on `n` (15.1.0 did not): a glob that is blank once its `!` is removed adds no
  rule. `GitignoreGlob.IsBlank` says which. `--pre-glob //` still selects nothing.
- A `[...]` class in a `--pre-glob` glob never matches `/`.

## Acceptance criteria

- [x] `FileTypeTable` and `PreprocessorGlobs` parse with `GlobRules.Ripgrep16`.
- [x] A unit test shows a type glob of 101 nested groups gives rg 16.0.0's `alternate groups nested too deeply` text, and one of 100 is accepted.
- [x] A unit test shows `PreprocessorGlobs` with only `/`, and with only `!`, selects every file, and with only `//` selects none.
- [x] Measure-CodeQuality.ps1 passes for Snip.Ripgrep.Options.UnitLibrary and Snip.Ripgrep.Searcher.UnitLibrary.

## Notes

- Re-measured on the pinned rg 16.0.0 with an echo program as `--pre`: `/`, `!` and `!/` run it on every file, `//` on none; `d[/]m` and `d[!a]m` do not match `d/m`.
- The other line rules of `--pre-glob` (`#`, trailing spaces, an unclosed `[`) still differ: BL-571.

## Log

- 2026-12-21: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 0c0ddb1d 6f4f77ae 58ec47db 721d7ba5.
- 2026-12-22: Doing -> Backlog. Returned from Doing at shift start: no lane held it and no work for it exists anywhere (no uncommitted work, no parked branch, no lane branch ahead of the shift branch).
- 2026-12-22: Backlog -> Doing. Criteria at claim: 0c0ddb1d 6f4f77ae 58ec47db 721d7ba5.
- 2026-12-22: Doing -> Done. snip search's --type-add and --pre-glob globs follow rg 16.0.0
