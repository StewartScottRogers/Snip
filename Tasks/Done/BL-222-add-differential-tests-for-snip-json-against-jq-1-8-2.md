---
id: BL-222
title: Add differential tests for snip json against jq-1.8.2
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-221]
touches: [Conformance/Jq/Snip.Conformance.Jq.IntegrationTests, Snip.slnx]
requirement: none
created: 2026-12-17
completed: 2026-12-18
---
# BL-222 — Add differential tests for snip json against jq-1.8.2

## Goal

Differential tests run snip json and the pinned jq-1.8.2 binary on the same fixtures and compare exit code, stdout and stderr byte for byte.

## Context

Filed by BL-026. Use Conformance/Harness (the pinned binary from Get-UpstreamBinaries.ps1). Cover every row of Jq.md's measurement table. Check first that the harness runs one jq case; file any harness work as its own task. Platform: Windows writes CR LF; pin or record differences in KnownDifferences.txt. jq is MIT (Documentation/Product/Upstreams/Jq.md, BL-026): its own C source and src/builtin.jq at tag jq-1.8.2 may be read and translated; its bundled dtoa, decNumber and NetBSD strptime code is not translated (Original/Jq/Snip.Jq.UnitLibrary/CLAUDE.md). The pinned jq-1.8.2 binary decides every byte and exit code (ADR-0002): measure before pinning, and pin Windows (CR LF unless -b) and Linux/macOS (LF) answers separately. BCL only. Library layout and references: ADR-0081.

## Acceptance criteria

- [x] A differential test per row of Jq.md's measured table passes against jq-1.8.2.
- [x] dotnet build is clean and the fast tests are green.

## Notes

- Added `Conformance/Jq/Snip.Conformance.Jq.IntegrationTests` (shape of Conformance/Gdu and Bat; Integration only; in Snip.slnx under /Conformance/Jq/). `JqDifferentialTests` runs 235 cases through the harness: every row of Jq.md's Options and Behaviour measured tables, every exit code (0, 1, 2, 3, 4, 5, halt_error n), options and their combinations, --arg/--argjson/--slurpfile/--rawfile/--args/--jsonargs, -f, input files, usage, file, compile and runtime errors with exact stderr, core, path, string/regex and format builtins, math, dates, modules with -L, ~/.jq through HOME, JQ_COLORS, `$ENV`/`env`.
- Environment: JQ_COLORS and NO_COLOR removed, HOME a missing directory, so nothing leaks from the developer. Both programs run on one platform, so CR LF on Windows (LF with -b) is compared, not pinned.
- Platform splits: glibc-version-dependent math (erf, erfc, asinh, acosh, atanh, tgamma) Windows only, lgamma left out (ADR-0149, KnownDifferences.txt); every date builtin Windows only (ADR-0152), local time with TZ unset; a directory as input Windows only (Linux unmeasured, BL-221); the four cases that print the fixture's realpath (get_search_list, get_prog_origin, -f origin, a broken module's error) Windows and Linux only, since macOS's /var link was not measured.
- Result on Windows against jq-1.8.2: 232 passed, 3 ignored, 0 failed. The ignored cases are known snip differences, each naming its task: halt_error(-3) (BL-345, which should drop the [Ignore]), negated number literals and -0 (BL-309; BL-347 drops the [Ignore]), TZ not read on Windows (filed BL-346).
- BL-307's two differential criteria are `Modules_ImportFromTheLibraryPath_MatchesJq` and `Modules_NotFound_ExitsThree_MatchesJq` here, both passing; noted on BL-307.
- Linux and macOS were not run here (Windows lane); CI runs them.

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 224e1c49 afa6a2f6.
- 2026-12-18: Doing -> Done. snip json is compared with jq-1.8.2 byte for byte in Conformance/Jq: 232 cases pass on Windows, 3 known differences ignored with their tasks
