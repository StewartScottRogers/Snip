---
id: BL-1040
title: snip diff: answer --help, -v and --version in Snip's own words
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-1036]
touches: [Original/Diff/Snip.Diff.UnitLibrary, Original/Diff/Snip.Diff.UnitTests, Original/Diff/SCOPE.md, Conformance/Diff]
requirement: none
created: 2026-12-31
completed:
---
# BL-1040 — snip diff: answer --help, -v and --version in Snip's own words

## Goal

`snip diff --help`, `-v` and `--version` answer with exit code 0 instead of being refused.

## Context

`Original/Diff/SCOPE.md` (BL-1036) marks them to be taken; Snippy asked about them. A refused command line says
`diff: Try 'diff --help' for more information.`, and `snip diff --help` then ends with exit code 2. GNU diff's help and
version text is not copied: write Snip's own, and record that in an ADR. Never read diffutils source (ADR-0590).

## Acceptance criteria

- [ ] `snip diff --help` writes, on stdout with exit code 0, Snip's own help that names every option SCOPE.md marks as taken.
- [ ] `snip diff -v` and `snip diff --version` write, on stdout with exit code 0, that this is `snip diff` following GNU diff 3.12.
- [ ] Differential tests show the pinned `diff` ends with the same exit code and an empty stderr for each of the three.
- [ ] `snip --ai-help diff` and SCOPE.md no longer say these are not taken.

## Notes

## Log

- 2026-12-31: Created.
- 2026-12-31: Backlog -> Doing. Criteria at claim: d5fbafcf feaee6de 31c53fe4 96ef9c3d.
