---
id: BL-530
title: Correct ADR-0189: snip data now reaches the box format and fixed-width input
priority: Low
assignee: Claude
pipeline: docs
depends-on: []
touches: [Documentation/Planning/Decisions/ADR-0189-miller-box-and-fixed-width-input-reuse-the-pprint-table-code.md]
requirement: none
created: 2026-12-22
completed:
---
# BL-530 — Correct ADR-0189: snip data now reaches the box format and fixed-width input

## Goal

ADR-0189 says that `snip data` reads and writes the box format and reads fixed-width PPRINT, as it does since BL-519.

## Context

The last bullet of ADR-0189's Consequences still says `snip data` does not reach these readers and writers until the format catalogues name them. BL-519 wired them in, but could not edit the ADR because BL-513 held `Documentation/Planning/Decisions` at the time. BL-519 also measured, with mlr 6.24.0, that `join`'s left file takes the main `--fixed` or `--fw` as well as join's own, with columns of its own; its tests are in `MillerRecordReadersTests`.

## Acceptance criteria

- [ ] The last bullet of ADR-0189's Consequences says `snip data` reaches the readers and writers through the format catalogues (BL-519), and that `join`'s left file takes the main fixed-width flags as well as its own.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
