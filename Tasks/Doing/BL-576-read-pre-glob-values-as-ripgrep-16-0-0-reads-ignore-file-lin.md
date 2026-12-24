---
id: BL-576
title: Read --pre-glob values as ripgrep 16.0.0 reads ignore-file lines
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Original/Ripgrep/Snip.Ripgrep.Searcher.UnitLibrary/Preprocessing/PreprocessorGlobs.cs, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitTests/Preprocessing]
requirement: none
created: 2026-12-22
completed:
---
# BL-576 — Read --pre-glob values as ripgrep 16.0.0 reads ignore-file lines

## Goal

`snip search --pre-glob` reads each value as rg 16.0.0 does: comments, trailing spaces and an unclosed `[` included.

## Context

Found in BL-432. rg reads a `--pre-glob` value as it reads a `-g` one. `PreprocessorGlobs` handles only `!` and blank
globs; `OverrideGlobs` in `Snip.Ripgrep.UnitLibrary` already does all of it for `-g`, but the Searcher library cannot
reference that one. Measured on rg 16.0.0 with files `n` and `d/m` and `--pre` an echo program:

- `--pre-glob '#n'` adds no glob: the preprocessor runs on both files.
- `--pre-glob 'n '` (a trailing space) runs it on `n` only.
- `--pre-glob '['` fails with `rg: error parsing glob '[': unclosed character class; missing ']'`, and `'!['` with the
  same text naming `'!['`, the `!` included.

## Acceptance criteria

- [ ] A unit test shows `PreprocessorGlobs` with only `#n` selects every file, and with only `n ` selects `n` and not `d/m`.
- [ ] A unit test shows `[` and `![` are refused, the error naming the value as given, `!` included.
- [ ] Measure-CodeQuality.ps1 passes for Snip.Ripgrep.Searcher.UnitLibrary.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: a7550423 f4840180 0fb315d6.
