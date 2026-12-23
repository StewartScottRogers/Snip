---
id: BL-345
title: Keep halt_error's own exit code so snip json -e exits with its absolute value
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-221]
touches: [Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Core/JqHalt.cs, Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Core/JqHaltErrorBuiltin.cs, Original/Jq/Snip.Jq.Evaluator.UnitTests/Core, Original/Jq/Snip.Jq.UnitLibrary/JqRun.cs, Original/Jq/Snip.Jq.UnitTests/JqCommandTests.cs]
requirement: none
created: 2026-12-18
completed:
---
# BL-345 — Keep halt_error's own exit code so snip json -e exits with its absolute value

## Goal

`snip json -e 'halt_error(-3)'` exits 3, as jq-1.8.2 does, while `snip json 'halt_error(-3)'` still exits 0.

## Context

Found by BL-221. jq-1.8.2's `main` keeps `halt_error`'s number as `ret` and ends with `exit(abs(ret))` under `-e`
(`jq_exit_with_status`) but `exit(ret > 0 ? ret : 0)` without it (src/main.c). `JqHalt.ExitCode` already applies the
second rule, so `JqRun` cannot apply the first. Measured on the pinned jq-1.8.2 (Windows), input `1`:
`jq -e 'halt_error(-3)'` exits 3 with stderr `1` CR LF; `jq 'halt_error(-3)'` exits 0 with the same stderr. Give
`JqHalt` the number as jq truncates it (keep `ExitCode` as it is, or replace it and update its callers), and have
`JqRun.Process` return it so `ExitCode` applies `abs` under `-e`.

## Acceptance criteria

- [ ] A test in Snip.Jq.UnitTests pins `-e 'halt_error(-3)'` exit 3 and `'halt_error(-3)'` exit 0, both with stderr `1` and a newline.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Jq.UnitLibrary,Snip.Jq.Evaluator.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 65bc0e08 c851b0cb.
