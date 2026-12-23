---
id: BL-609
title: Report damaged xls containers and unused records as in2csv does (olefile fallback, table dumps, names, hyperlinks)
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-304]
touches: [Original/Csvkit/Snip.Csvkit.In2csv.UnitLibrary/Xls, Original/Csvkit/Snip.Csvkit.In2csv.UnitTests/Xls, Documentation/Product/Upstreams/Csvkit.md]
requirement: none
created: 2026-12-22
completed:
---
# BL-609 — Report damaged xls containers and unused records as in2csv does (olefile fallback, table dumps, names, hyperlinks)

## Goal

A damaged xls file gives in2csv's own output and error in the cases ADR-0223 lists as still different.

## Context

Left out of BL-304. (1) After a `CompDocError`, agate-excel's `from_xls` opens the file with olefile and reads its workbook stream; olefile's licence must be confirmed and recorded before its source is read (ADR-0003). (2) xlrd prints its `seen` table, or the directory entry, to standard output before some `CompDocError`s. (3) xlrd parses defined names, hyperlinks, objects, notes and other records csvkit never uses, and a damaged one raises an error or prints a warning; snip passes them over. (4) xlrd keeps old cells after a second `DIMENSIONS` record.

## Acceptance criteria

- [ ] olefile's licence is recorded before its source is read, and the fallback is ported or left out with the reason written down.
- [ ] Each of the other three matches the real in2csv in the container of ADR-0195, or ADR-0223 says why not.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
