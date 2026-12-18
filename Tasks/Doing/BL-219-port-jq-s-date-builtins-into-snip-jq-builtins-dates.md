---
id: BL-219
title: Port jq's date builtins into Snip.Jq.Builtins.Dates
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-243, BL-239, BL-240, BL-241, BL-242]
touches: [Original/Jq/Snip.Jq.Builtins.Dates.UnitLibrary, Original/Jq/Snip.Jq.Builtins.Dates.UnitTests]
requirement: none
created: 2026-12-17
completed:
---
# BL-219 — Port jq's date builtins into Snip.Jq.Builtins.Dates

## Goal

Snip.Jq.Builtins.Dates provides jq-1.8.2's date builtins: now, mktime, gmtime, localtime, strftime, strflocaltime, strptime, todate, fromdate, date, todateiso8601, fromdateiso8601, dateadd, datesub.

## Context

Filed by BL-026. now reads an injected TimeProvider. strptime and strftime are written from the BCL and measured behaviour, not translated from NetBSD's strptime (Jq.md). Local-time tests pin a fixed time zone. One file per builtin. jq is MIT (Documentation/Product/Upstreams/Jq.md, BL-026): its own C source and src/builtin.jq at tag jq-1.8.2 may be read and translated; its bundled dtoa, decNumber and NetBSD strptime code is not translated (Original/Jq/Snip.Jq.UnitLibrary/CLAUDE.md). The pinned jq-1.8.2 binary decides every byte and exit code (ADR-0002): measure before pinning, and pin Windows (CR LF unless -b) and Linux/macOS (LF) answers separately. BCL only. Library layout and references: ADR-0081.

## Acceptance criteria

- [ ] Every builtin above has a unit test pinning jq-1.8.2's measured output, with a fixed TimeProvider for now.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Jq.Builtins.Dates.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: a2998c0c 6d58bb45.
