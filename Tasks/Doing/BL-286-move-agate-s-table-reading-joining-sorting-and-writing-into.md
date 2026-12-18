---
id: BL-286
title: Move agate's Table reading, joining, sorting and writing into Snip.Csvkit.Agate, shared by the csvkit tools
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-149, BL-150, BL-151, BL-152, BL-154]
touches: [Original/Csvkit]
requirement: none
created: 2026-12-18
completed:
---
# BL-286 — Move agate's Table reading, joining, sorting and writing into Snip.Csvkit.Agate, shared by the csvkit tools

## Goal

Each csvkit tool reads, joins, sorts and writes agate Tables through one copy of that code in `Snip.Csvkit.Agate`, instead of a private copy inside each tool library.

## Context

On 2026-12-18 sub-agents ported csvjoin (BL-149), csvjson (BL-150), csvlook (BL-151), csvsort (BL-152) and in2csv (BL-154) in parallel. Each task touched only its own tool library, so agate's `Table` code (reading with type inference, `join`, `order_by`, `print_table`, CSV/JSON writing) was built inside the tool that needed it. BL-149's Log already notes this for csvjoin, and BL-260 (csvformat `-U 2`) needs the same reading code. agate 1.14.2 is MIT; csvkit 2.2.0 is MIT (licences recorded).

## Acceptance criteria

- [ ] `Snip.Csvkit.Agate.UnitLibrary` holds agate's Table reading, joining, sorting and writing once; no csvkit tool library keeps its own copy.
- [ ] Every csvkit tool's existing tests pass unchanged (same bytes, same exit codes).
- [ ] `Snip.Csvkit.Agate.UnitLibrary` and every changed tool library are at 100% line and branch coverage, complexity at most 10, CRAP at most 30.

## Notes

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: f411e990 03b00565 88f8b01c.
