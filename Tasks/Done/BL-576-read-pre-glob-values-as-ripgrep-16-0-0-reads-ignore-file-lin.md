---
id: BL-576
title: Read --pre-glob values as ripgrep 16.0.0 reads ignore-file lines
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Original/Ripgrep/Snip.Ripgrep.Searcher.UnitLibrary/Preprocessing/PreprocessorGlobs.cs, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitTests/Preprocessing, Conformance/Ripgrep/Snip.Conformance.Ripgrep.IntegrationTests/RipgrepPreprocessorGlobDifferentialTests.cs, CommandLine/Composition/Snip.Composition.UnitTests/AllWithoutSideEffectsTests.cs]
requirement: none
created: 2026-12-22
completed: 2026-12-23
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

- [x] A unit test shows `PreprocessorGlobs` with only `#n` selects every file, and with only `n ` selects `n` and not `d/m`.
- [x] A unit test shows `[` and `![` are refused, the error naming the value as given, `!` included.
- [x] Measure-CodeQuality.ps1 passes for Snip.Ripgrep.Searcher.UnitLibrary.

## Notes

- `touches` widened: a differential test class of its own, and one more case in `AllWithoutSideEffectsTests` (what the MCP server
  runs), because the fix widens what `--pre-glob "#n"` runs `--pre` on. No other task in Doing named either file.
- Measured beyond the Context on rg 16.0.0: only trailing spaces are dropped, not a tab or another blank; `n\ ` keeps its space;
  an error names the value without the dropped spaces; the first bad value is the one named; `--glob-case-insensitive` does not
  reach `--pre-glob`.
- The strict parse is given the value with its `!`, so `GlobSyntaxException.Pattern` names it as rg does and `MatcherBuilder`
  needed no change.
- When rg parses the values (also without `--pre`, and before the pattern) is BL-823. Joining this reader with `OverrideGlobs` is BL-824.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: a7550423 f4840180 0fb315d6.
- 2026-12-23: Doing -> Done. snip search reads --pre-glob values as rg 16.0.0 does: comments, trailing spaces and an unclosed [ included.
