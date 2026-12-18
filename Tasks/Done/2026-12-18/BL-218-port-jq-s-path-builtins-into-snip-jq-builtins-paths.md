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
completed: 2026-12-18
---
# BL-218 — Port jq's path builtins into Snip.Jq.Builtins.Paths

## Goal

Snip.Jq.Builtins.Paths provides jq-1.8.2's path builtins: setpath, delpaths, paths, leaf_paths, del, pick, to_entries, from_entries, with_entries, tostream, fromstream, truncate_stream, getpath/2 forms, and the errors they raise.

## Context

Filed by BL-026. Measure each against jq-1.8.2, including the error text for invalid paths (`Cannot index number with "a"`). One file per builtin. jq is MIT (Documentation/Product/Upstreams/Jq.md, BL-026): its own C source and src/builtin.jq at tag jq-1.8.2 may be read and translated; its bundled dtoa, decNumber and NetBSD strptime code is not translated (Original/Jq/Snip.Jq.UnitLibrary/CLAUDE.md). The pinned jq-1.8.2 binary decides every byte and exit code (ADR-0002): measure before pinning, and pin Windows (CR LF unless -b) and Linux/macOS (LF) answers separately. BCL only. Library layout and references: ADR-0081.

## Acceptance criteria

- [x] Every builtin above has a unit test pinning jq-1.8.2's measured output and errors.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Jq.Builtins.Paths.UnitLibrary passes every gate.

## Notes

- Measured with the pinned jq-1.8.2 (jq-windows-amd64) on 2026-12-18. Tests pin values at the evaluator level (`-c` output, `jq: error (at <stdin>:0): ...` for uncaught errors), so no CR LF / LF split applies; the CLI newline is the hub's.
- `setpath/2` and `delpaths/1` are C builtins here (`JqSetPathBuiltin`, `JqDelPathsBuiltin`, `JqPathBuiltins.Register`) over the evaluator's `JqPathEditing` (BL-239). `getpath/1` and `path/1` were already engine intrinsics.
- `del`, `paths/0`, `paths/1`, `pick`, `to_entries`, `from_entries`, `with_entries`, `tostream`, `fromstream`, `truncate_stream` are jq definitions in builtin.jq, so (per ADR-0139) they went into `Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Prelude/JqPrelude.cs` verbatim, in builtin.jq order: an additive change outside `touches` (no task in Doing touches that file; BL-215 holds only Evaluator `Modules/`). Also updated the Evaluator `CLAUDE.md` Prelude bullet. They bind only when `setpath`/`delpaths` are registered (`del/1 is not defined` without them).
- jq-1.8.2 has no `leaf_paths` and no `getpath/2` (nor `paths/2`, `del/2`, `truncate_stream/2`): each is pinned as jq's compile error.
- Snip.Jq.UnitLibrary (the hub) does not yet register any catalogue; wiring `JqPathBuiltins.Register` into `snip json` belongs to BL-221.

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 1ac72f63 879daefa.
- 2026-12-18: Added prelude lines to Snip.Jq.Evaluator's JqPrelude.cs (additive, outside touches; no Doing task holds it). 120 tests in Snip.Jq.Builtins.Paths.UnitTests; Paths library 100% line and branch, 0 failing members; Evaluator 782 and Snip.Jq 2 fast tests green.
- 2026-12-18: Doing -> Done. setpath, delpaths, del, paths, pick, to/from/with_entries, tostream, fromstream and truncate_stream match jq-1.8.2
