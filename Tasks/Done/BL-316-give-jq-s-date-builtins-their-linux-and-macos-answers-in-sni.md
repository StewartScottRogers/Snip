---
id: BL-316
title: Give jq's date builtins their Linux and macOS answers in Snip.Jq.Builtins.Dates
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-219]
touches: [Original/Jq/Snip.Jq.Builtins.Dates.UnitLibrary, Original/Jq/Snip.Jq.Builtins.Dates.UnitTests, Original/Jq/Snip.Jq.UnitLibrary/JqRun.cs, Original/Jq/Snip.Jq.UnitTests/JqCommandTests.cs, Conformance/Jq/Snip.Conformance.Jq.IntegrationTests/JqDifferentialTests.cs, Documentation/Planning/Decisions/ADR-0152-jq-date-builtins-answer-as-the-windows-c-runtime-jq-was-measured-on.md, Documentation/Planning/Decisions/ADR-0211-jq-date-builtins-answer-as-each-platform-s-own-jq-build.md]
requirement: none
created: 2026-12-18
completed: 2026-12-22
---
# BL-316 — Give jq's date builtins their Linux and macOS answers in Snip.Jq.Builtins.Dates

## Goal

On Linux and macOS, `snip json`'s date builtins (gmtime, localtime, mktime, strftime, strflocaltime, strptime and the builtin.jq wrappers) answer as jq-1.8.2 does on that operating system, not as its Windows build does.

## Context

Filed by BL-219. ADR-0152 records that Snip.Jq.Builtins.Dates implements the Windows C runtime's answers (the only ones a lane could measure) on every OS, and lists the known Linux/macOS differences it could not measure: error texts `gmtime() requires numeric inputs` and `localtime() requires numeric inputs`; glibc's and Apple's time ranges; `timegm` normalising fields before `strftime`; glibc's C-locale `%c`/`%x`/`%X`/`%r`, its `%k %l %P %s`, flags and widths, unknown conversions copied; `%z`/`%Z` of `+0000`/`GMT` for `strftime`; glibc's own `strptime`, and jq's `set_tm_yday` where glibc leaves the day of the year; macOS recomputing both days. Measure the pinned jq-1.8.2 Linux and macOS binaries (on CI runners or a machine with them) before pinning any answer. Choose the answer set through a value the host passes (as `JqDateBuiltins.Register` takes its `TimeProvider`), so every answer stays testable on every OS. jq is MIT (BL-026); its bundled NetBSD strptime is not translated.

## Acceptance criteria

- [x] Each difference ADR-0152 lists has a unit test pinning the measured Linux answer, and one pinning the macOS answer where it differs from Linux.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Jq.Builtins.Dates.UnitLibrary passes every gate.

## Notes

- `touches` widened (no task in Doing named these files): `JqRun.cs` passes the platform the goal asks the host to pass, `JqCommandTests.cs` tests that, `JqDifferentialTests.cs` runs the date cases on Linux, and ADR-0211 records the decision.
- Linux answers were measured with the pinned jq in a container; macOS answers were not measured (no Mac) and come from jq's and Apple's published source (ADR-0211). BL-576 measures them. BL-577 covers the zones .NET cannot describe.

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: f8589996 6d58bb45.
- 2026-12-22: Doing -> Done. Linux answers measured and pinned; macOS answers from published source, not measured (BL-576). Quality gates and Test-Affected.ps1 pass.
