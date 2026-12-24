---
id: BL-291
title: Add differential tests for snip list against the pinned eza 0.23.5
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-097, BL-164]
touches: [Conformance/Eza, Snip.slnx, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-18
completed: 2026-12-24
---
# BL-291 — Add differential tests for snip list against the pinned eza 0.23.5

## Goal

Differential tests run snip list and the pinned eza 0.23.5 on the same fixture and compare exit code, stdout and stderr byte for byte.

## Context

eza has no macOS release binary, so its differential tests end Inconclusive there. In BL-097 a manual comparison through the snip executable matched eza on every plain case measured (listing, filters, sorts, -T, -R, -l, headings, quoting, missing FILE, parser errors, --help, --version, colours without icons) except non-ASCII output (tree branches, icons), which the console host writes in the console's code page until BL-164 makes it UTF-8. Cases must name their paths, since eza reads names from a redirected standard input. Follow Conformance/Fd for the project's shape.

## Acceptance criteria

- [x] The work was done elsewhere: BL-098, all in `Done`.

## Notes

Closed by BL-928 as already done elsewhere: BL-098.

The criteria before that, none of them ticked:

- Differential cases cover -1, the default grid with -w, -a/-aa, -s and -r, -D/-f/-I/-d, several FILEs with a missing one, -T with -L, -R, -l with --no-time and with --time-style, and a parser error, each comparing exit code, stdout and stderr byte for byte.
- Every case passes on Windows and Linux, or is one line in KnownDifferences.txt with its reason.

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Deferred. Duplicate of BL-098 (Done 2026-12-18): same goal and touches; Conformance/Eza's 56 cases meet its criteria
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: f0420428.
- 2026-12-24: Doing -> Done. No open work: done by BL-098 (ADR-0395, BL-928).
