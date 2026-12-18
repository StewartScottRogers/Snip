---
id: BL-201
title: Close BL-174: check all 266 Miller DSL functions are implemented and the library passes every gate
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-178, BL-188, BL-189, BL-190, BL-191, BL-192, BL-193, BL-194, BL-195, BL-196, BL-197, BL-198, BL-199, BL-200, BL-249]
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests, Original/Miller/Snip.Miller.Records.UnitLibrary/MillerValue.cs, Original/Miller/Snip.Miller.Records.UnitTests/MillerValueTests.cs, Documentation/Planning/Decisions/ADR-0084-miller-dsl-functions-contract-name-table-and-seams.md, Documentation/Planning/Decisions/ADR-0115-miller-string-functions-follow-measured-mlr-where-snip-values-allow.md]
requirement: none
created: 2026-12-17
completed: 2026-12-18
---
# BL-201 — Close BL-174: check all 266 Miller DSL functions are implemented and the library passes every gate

## Goal

Every one of the 266 functions mlr 6.24.0 lists is implemented in Snip.Miller.Dsl.Functions (none answers through the not-yet-ported path) and the whole library passes every quality gate - the remainder of BL-174.

## Context

Split from BL-174. Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027), so its Go source at tag v6.24.0 (pkg/bifs) may be read and translated; the pinned mlr 6.24.0 binary decides the right answer (ADR-0002): measure before pinning output, with mlr -n put 'end{print ...}'. BCL only. ADR-0075 lays out the parts; values come from Snip.Miller.Records (MillerValue, MillerMap). BL-174 was split by function class into BL-188, BL-189, BL-190, BL-191, BL-192, BL-193, BL-194, BL-195, BL-196, BL-197, BL-198, BL-199, BL-200. This task fills any gap they left, removes the not-yet-ported path if nothing uses it, and runs the whole library's gates once.

## Acceptance criteria

- [x] Every function in mlr help list-functions (6.24.0) is in the name table with Miller's arity and has an implementation, pinned by a unit test over all 266 names, and an unknown name gives mlr: function name not found: <name>.
- [x] Each function class has unit tests whose expected values were measured with mlr -n put 'end{print ...}' on the pinned binary, including absent and empty inputs and type errors ((error)).
- [x] Time-zone-dependent results are pinned per platform or measured on Linux, so the tests pass on Windows, Linux and macOS.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary passes every gate.

## Notes

- 2026-12-18 run: `mlr help list-functions` (6.24.0) gives 266 names and MillerFunctionNameTableTests already pins all 266 with class and arity. `MillerFunctionRegistrars.CreateRegistry()` implements 265: only `bytes` is missing, because Snip.Miller.Records has no bytes value kind. That is BL-248 (the kind, in Snip.Miller.Records, outside this task's touches) then BL-249 (the function), so BL-249 is added to depends-on.
- Measured on mlr 6.24.0 for BL-249: bytes("hi") prints 6869, typeof bytes; bytes("") prints nothing, typeof bytes; bytes(absent) is absent; bytes(3), bytes(1.5), bytes(true), bytes({}) and bytes([1]) are (error); bytes(bytes("a")) is 61; string(bytes("hi")) is hi; is_bytes(bytes("hi")) is true.
- Added MillerFunctionRegistrarsTests: every implemented function resolves at its smallest argument count, and an unknown name through the full registry gives `mlr: function name not found: nosuch` (measured: mlr exits 1 with that line).
- Time zones: tests build their zones in code (FixedTimeZoneLookup, TimeZoneInfo.CreateCustomTimeZone), never the OS's zone data, so they hold on every platform.
- Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary today: 100% line, 100% branch, 1134 members, 0 failing, worst CRAP 10. Criteria 1, 2 and 4 stay unticked until bytes lands: the next run adds the all-266 test (every name implemented), removes the not-yet-ported path (MillerFunctionResolution.NotYetPorted, its outcome and its registry test) and runs the gates once over the finished library.

- 2026-12-18 second run: MillerFunctionRegistrarsTests.CreateRegistry_ImplementsAll266FunctionsOfMiller6_24_0 pins all 266 names implemented. MillerFunctionResolutionOutcome.NotYetPorted, its factory and its registry test are gone; a registry with no implementation of a name answers `mlr: function name not found: <name>` (ADR-0084 updated).
- Criterion 2: MillerFunctionRegistrarsAbsentEmptyErrorTests pins 561 measured cases: every word-named function outside System and HigherOrder (which have their own absent/empty/error tests), asserting_* and the clock/random ones, called with every argument absent, "" or int("x"), typeof measured on mlr 6.24.0. It found two differences, now fixed: typeof of a boolean is `bool` in mlr (Snip.Miller.Records said `boolean`; no task in Doing touched Records, so touches were widened to MillerValue.cs and its test), and base64_decode/hex_decode give bytes (ADR-0115 updated; encoders now take bytes, Latin-1 conversions leave bytes alone, measured).
- `.` with bytes, measured: bytes join bytes (6162), keep themselves beside absent or empty, are (error) beside a string, number, boolean or error ("[" . bytes("") . "]" is (error)). Measuring the whole matrix also showed a map on the left of `.` gives absent whatever is on the right, an array on the left is (error), and an error beside absent or empty is (error); DotFunction now does all of that.
- Follow-up filed: BL-275, bytes arguments to the other functions (mlr gives strlen(bytes("hi")) 2).
- Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary,Snip.Miller.Records.UnitLibrary: 100% line, 100% branch, 1137 and 58 members, 0 failing, worst CRAP 10.

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: fd42b12b f300f932 ad07ef2d 73618814.
- 2026-12-18: Doing -> Backlog. Shift stopped at 07:14 on Stewart's say-so (no herdr tabs); requeued for Claude sub-agents. No work from the lane was integrated.
- 2026-12-18: Backlog -> Doing. Criteria at claim: fd42b12b f300f932 ad07ef2d 73618814.
- 2026-12-18: Doing -> Blocked. Only bytes of 266 is missing: waits on BL-248 (bytes value kind in Snip.Miller.Records) and BL-249 (the bytes function); Claude clears it once BL-249 is Done
- 2026-12-18: Blocked -> Backlog. BL-249 done
- 2026-12-18: Backlog -> Doing. Criteria at claim: fd42b12b f300f932 ad07ef2d 73618814.
- 2026-12-18: Doing -> Done. All 266 mlr 6.24.0 DSL functions implemented and pinned; absent/empty/error answers measured; bytes with . gives (error) as mlr
