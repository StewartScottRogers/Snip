---
id: BL-070
title: Port duff byte verification and the cluster report into Snip.Duff.Verification
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-021]
touches: [Original/Duff/Snip.Duff.Verification.UnitLibrary, Original/Duff/Snip.Duff.Verification.UnitTests]
requirement: none
created: 2026-12-17
completed:
---
# BL-070 — Port duff byte verification and the cluster report into Snip.Duff.Verification

## Goal

Snip.Duff.Verification confirms clusters byte by byte under -t and writes duff's cluster report: headers from -f, -e excess mode and -0 null terminators.

## Context

duff 0.5.2 is zlib-licensed and its source may be read and translated (Original/Duff/Snip.Duff.UnitLibrary/CLAUDE.md). No pinned binary exists: the oracle is the 0.5.2 source tag (ADR-0032), inventory in Documentation/Product/Upstreams/Duff.md. Source: https://github.com/elmindreda/duff/tree/0.5.2/src (duffutil.c print_cluster_header and the cluster report in duffdriver.c). It takes clusters through a type it defines (or Grouping's, through a project reference if Grouping has landed; record which under Notes) and writes to a TextWriter.

## Acceptance criteria

- [ ] With thorough mode (-t) files of a candidate cluster are compared byte by byte and split into clusters of truly identical files.
- [ ] Headers expand %n, %i (from 1), %s, %d and %c (lower-case hex digest) and %%; any other escape prints as written; the default formats with and without -t are duff's.
- [ ] Excess mode (-e) prints all but one file of each cluster and no headers; -0 ends each file name with a null character instead of a newline.
- [ ] Each output text is pinned by a unit test citing the 0.5.2 source line it comes from.
- [ ] The library meets the 100% line and branch coverage, complexity and CRAP gates (Measure-CodeQuality.ps1).

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 8313a524 c8c05f7c d31b19dc 78dfd480 f31f6850.
