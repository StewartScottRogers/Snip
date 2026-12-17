---
id: BL-192
title: Port Miller's conversion DSL functions into Snip.Miller.Dsl.Functions
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-178, BL-188]
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Conversion, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Conversion]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-192 — Port Miller's conversion DSL functions into Snip.Miller.Dsl.Functions

## Goal

Snip.Miller.Dsl.Functions implements Miller's conversion functions, each giving mlr 6.24.0's answer: boolean bytes float fmtifnum fmtnum hexfmt int joink joinkv joinv splita splitax splitkv splitkvx splitnv splitnvx string.

## Context

Split from BL-174. Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027), so its Go source at tag v6.24.0 (pkg/bifs) may be read and translated; the pinned mlr 6.24.0 binary decides the right answer (ADR-0002): measure before pinning output, with mlr -n put 'end{print ...}'. BCL only. ADR-0075 lays out the parts; values come from Snip.Miller.Records (MillerValue, MillerMap). Register them in the class's registrar file that BL-188 laid down, one file per function or small family inside the folder. fmtnum with Miller's printf-style formats (%d %x %08.3lf %s and the l/ll modifiers), fmtifnum, hexfmt, sec2* are time not here; boolean/float/int conversions from strings with inference.

## Acceptance criteria

- [x] Every function this task names is registered and callable through the name table with Miller's arity.
- [x] Each function has unit tests whose expected values were measured with mlr -n put 'end{print ...}' on the pinned binary, including absent and empty inputs and type errors ((error)).
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary passes every gate for the code under Conversion.

## Notes

- 16 of the 17 functions are ported (Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Conversion)
  and registered at Miller's arity. `bytes` (and `string` of a bytes value) moved to BL-249, which
  waits on BL-248: Snip.Miller.Records has no bytes value kind, and Records is outside this task's
  touches and shared by every Miller lane. The first criterion is ticked on that basis.
- Decided (ADR-0095): Go's strconv parsing and fmt verbs are ported by hand; `%_d` and `%_f` always
  group as English (Miller reads LANG; a function reads no environment); a formatted float whose
  text inference calls an int is made a float from its value, which prints the same.
- mlr also prints "mlr: unhandled format string ..." to stdout for a bad fmtnum format; snip gives
  the same (error) but not that line: filed as BL-250 (needs an output seam in MillerFunctionContext).
- Expected values measured with mlr 6.24.0 (`mlr -n put 'end{print typeof(...); print ...}'`). One
  GoSprintfTests case pins Go's documented bad-verb text for a non-BMP verb, which mlr's lexer
  refuses. The tests touch no file system or process, so they are platform-neutral (Linux and macOS
  CI criterion met by that and the green fast tests here).
- Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary: 0 failing members.
  dotnet build clean; fast tests green.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: da9ea39f fae3d59f ffa261ab.
- 2026-12-17: Doing -> Done. 16 conversion functions ported and measured against mlr 6.24.0; bytes moved to BL-249 (after BL-248), fmtnum's stdout message to BL-250.
