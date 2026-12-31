---
id: BL-1040
title: snip diff: answer --help, -v and --version in Snip's own words
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-1036]
touches: [Original/Diff/Snip.Diff.UnitLibrary, Original/Diff/Snip.Diff.UnitTests, Original/Diff/SCOPE.md, Conformance/Diff, Documentation/Planning/Decisions/ADR-0596-snip-diff-answers-help-and-version-in-snip-s-own-words.md, Documentation/Planning/Decisions/README.md, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-31
completed: 2026-12-31
---
# BL-1040 — snip diff: answer --help, -v and --version in Snip's own words

## Goal

`snip diff --help`, `-v` and `--version` answer with exit code 0 instead of being refused.

## Context

`Original/Diff/SCOPE.md` (BL-1036) marks them to be taken; Snippy asked about them. A refused command line says
`diff: Try 'diff --help' for more information.`, and `snip diff --help` then ends with exit code 2. GNU diff's help and
version text is not copied: write Snip's own, and record that in an ADR. Never read diffutils source (ADR-0590).

## Acceptance criteria

- [x] `snip diff --help` writes, on stdout with exit code 0, Snip's own help that names every option SCOPE.md marks as taken.
- [x] `snip diff -v` and `snip diff --version` write, on stdout with exit code 0, that this is `snip diff` following GNU diff 3.12.
- [x] Differential tests show the pinned `diff` ends with the same exit code and an empty stderr for each of the three.
- [x] `snip --ai-help diff` and SCOPE.md no longer say these are not taken.

## Notes

- Widened touches for ADR-0596, its index row and two KnownDifferences.txt lines.
- Measured from the pinned diff: each of the three ends the reading of the command line where it stands; a refusal before it still ends with 2. It reads -X files while parsing, Snip after, which is noted, not filed.

## Log

- 2026-12-31: Created.
- 2026-12-31: Backlog -> Doing. Criteria at claim: d5fbafcf feaee6de 31c53fe4 96ef9c3d.
- 2026-12-31: Doing -> Done. snip diff --help, -v and --version answer in Snip's own words with exit 0 (ADR-0596)
