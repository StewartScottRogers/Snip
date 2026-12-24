---
id: BL-346
title: Write the missing ADR for gdu analysis listing selection and order
priority: Low
assignee: Claude
pipeline: docs
depends-on: []
touches: [Documentation/Planning/Decisions]
requirement: none
created: 2026-12-18
completed: 2026-12-24
---
# BL-346 — Write the missing ADR for gdu analysis listing selection and order

## Goal

The decision behind gdu's analysis listing (which entries Snip.Gdu.Analysis selects and in what order, before formatting) has its own ADR file, and the ADR index links to it.

## Context

Commit 8d134568 added an index row for ADR-0044 `gdu-analysis-selects-and-orders-the-listing-as-entries-before-formatting.md` but never committed the file, and 0044 is now bat's port-scope ADR. Found 2026-12-18 while cleaning the index. Read `Original/Gdu/Snip.Gdu.Analysis.UnitLibrary` (its CLAUDE.md and code) and the gdu task Logs to reconstruct the decision; take the next free ADR number on origin at push time.

## Acceptance criteria

- [x] BL-870 holds this task's work and criteria.

## Notes

Merged into BL-870 by BL-928, because one cause is one task (ADR-0395). Nothing was built here.

The criteria before that, none of them ticked:

- A new ADR under `Documentation/Planning/Decisions/` records how gdu's analysis selects and orders the listing, citing the code that implements it and gdu 6.0.0's measured behaviour.
- The ADR index's dangling ADR-0044 gdu row is replaced by a row linking the new file, and every index link resolves to an existing file.

## Log

- 2026-12-18: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: c446e236.
- 2026-12-24: Doing -> Done. Not built: merged into BL-870 (ADR-0395, BL-928).
