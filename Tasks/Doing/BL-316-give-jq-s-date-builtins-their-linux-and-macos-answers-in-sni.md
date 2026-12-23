---
id: BL-316
title: Give jq's date builtins their Linux and macOS answers in Snip.Jq.Builtins.Dates
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-219]
touches: [Original/Jq/Snip.Jq.Builtins.Dates.UnitLibrary, Original/Jq/Snip.Jq.Builtins.Dates.UnitTests]
requirement: none
created: 2026-12-18
completed:
---
# BL-316 — Give jq's date builtins their Linux and macOS answers in Snip.Jq.Builtins.Dates

## Goal

On Linux and macOS, `snip json`'s date builtins (gmtime, localtime, mktime, strftime, strflocaltime, strptime and the builtin.jq wrappers) answer as jq-1.8.2 does on that operating system, not as its Windows build does.

## Context

Filed by BL-219. ADR-0152 records that Snip.Jq.Builtins.Dates implements the Windows C runtime's answers (the only ones a lane could measure) on every OS, and lists the known Linux/macOS differences it could not measure: error texts `gmtime() requires numeric inputs` and `localtime() requires numeric inputs`; glibc's and Apple's time ranges; `timegm` normalising fields before `strftime`; glibc's C-locale `%c`/`%x`/`%X`/`%r`, its `%k %l %P %s`, flags and widths, unknown conversions copied; `%z`/`%Z` of `+0000`/`GMT` for `strftime`; glibc's own `strptime`, and jq's `set_tm_yday` where glibc leaves the day of the year; macOS recomputing both days. Measure the pinned jq-1.8.2 Linux and macOS binaries (on CI runners or a machine with them) before pinning any answer. Choose the answer set through a value the host passes (as `JqDateBuiltins.Register` takes its `TimeProvider`), so every answer stays testable on every OS. jq is MIT (BL-026); its bundled NetBSD strptime is not translated.

## Acceptance criteria

- [ ] Each difference ADR-0152 lists has a unit test pinning the measured Linux answer, and one pinning the macOS answer where it differs from Linux.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Jq.Builtins.Dates.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: f8589996 6d58bb45.
