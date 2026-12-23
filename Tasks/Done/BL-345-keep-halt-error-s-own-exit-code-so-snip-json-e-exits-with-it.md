---
id: BL-345
title: Keep halt_error's own exit code so snip json -e exits with its absolute value
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-221]
touches: [Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Core/JqHalt.cs, Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Core/JqHaltErrorBuiltin.cs, Original/Jq/Snip.Jq.Evaluator.UnitTests/Core, Original/Jq/Snip.Jq.UnitLibrary/JqRun.cs, Original/Jq/Snip.Jq.UnitTests/JqCommandTests.cs, Original/Jq/Snip.Jq.UnitLibrary/JqAiHelp.cs, Original/Jq/Snip.Jq.UnitLibrary/CLAUDE.md, Conformance/Jq/Snip.Conformance.Jq.IntegrationTests/JqDifferentialTests.cs, Documentation/Product/Upstreams/Jq.md]
requirement: none
created: 2026-12-18
completed: 2026-12-22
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

- [x] A test in Snip.Jq.UnitTests pins `-e 'halt_error(-3)'` exit 3 and `'halt_error(-3)'` exit 0, both with stderr `1` and a newline.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Jq.UnitLibrary,Snip.Jq.Evaluator.UnitLibrary passes every gate.

## Notes

- Measured on the pinned jq-1.8.2 (Windows), exit code without / with `-e`; stderr is the input either way:
  no argument 5 / 5; `0`, `-0`, `0.9`, `-0.9` 0 / 0; `3` 3 / 3; `1.7` 1 / 1; `256` 256 / 256; `300` 300 / 300;
  `-1` 0 / 1; `-1.7` 0 / 1; `-3` 0 / 3; `-4` 0 / 4; `-300` 0 / 300; `2147483647` the same in both;
  `2147483648`, `-2147483648`, `1e10`, `-1e10`, `nan`, `infinite` 0 / -2147483648 (C's `abs` of the least integer).
- `-4` is also jq's "no output" code: under `-e`, `halt_error(-4)` after an earlier input gave output exits by that output
  (0, or 1 for `null`), while `halt_error(-3)` there exits 3. Snip follows this.
- `JqHalt.ExitCode` became `JqHalt.Code` (truncated, sign kept); `JqRun.ExitCode` applies the rule. No new ADR: it is jq's own.
- `touches` widened to the ai-help, the jq command's CLAUDE.md, the differential test that was ignored for this task and
  `Upstreams/Jq.md`, all of which described the old behaviour; no other task in Doing named them. ADR-0131 is BL-586,
  because BL-501 holds the decisions folder.
- Fast tests: the 10 affected test projects passed (Test-Affected.ps1), as Stewart decided for commits. A whole-solution run
  hung in Snip.Gdu.UnitTests, a known test bug BL-343 fixes, and was stopped; it is not counted as a pass.

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 65bc0e08 c851b0cb.
- 2026-12-22: Doing -> Done. snip json -e exits with the absolute value of halt_error's code, and without -e with 0 for a negative one, as jq-1.8.2 does
