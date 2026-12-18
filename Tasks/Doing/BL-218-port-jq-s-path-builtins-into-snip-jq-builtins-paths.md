---
id: BL-218
title: Port jq's path builtins into Snip.Jq.Builtins.Paths
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-243, BL-239, BL-240, BL-241, BL-242]
touches: [Original/Jq/Snip.Jq.Builtins.Paths.UnitLibrary, Original/Jq/Snip.Jq.Builtins.Paths.UnitTests]
requirement: none
created: 2026-12-17
completed:
---
# BL-218 — Port jq's path builtins into Snip.Jq.Builtins.Paths

## Goal

Snip.Jq.Builtins.Paths provides jq-1.8.2's path builtins: setpath, delpaths, paths, leaf_paths, del, pick, to_entries, from_entries, with_entries, tostream, fromstream, truncate_stream, getpath/2 forms, and the errors they raise.

## Context

Filed by BL-026. Measure each against jq-1.8.2, including the error text for invalid paths (`Cannot index number with "a"`). One file per builtin. jq is MIT (Documentation/Product/Upstreams/Jq.md, BL-026): its own C source and src/builtin.jq at tag jq-1.8.2 may be read and translated; its bundled dtoa, decNumber and NetBSD strptime code is not translated (Original/Jq/Snip.Jq.UnitLibrary/CLAUDE.md). The pinned jq-1.8.2 binary decides every byte and exit code (ADR-0002): measure before pinning, and pin Windows (CR LF unless -b) and Linux/macOS (LF) answers separately. BCL only. Library layout and references: ADR-0081.

## Acceptance criteria

- [ ] Every builtin above has a unit test pinning jq-1.8.2's measured output and errors.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Jq.Builtins.Paths.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 1ac72f63 879daefa.
