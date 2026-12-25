---
id: BL-719
title: Stop snip data when its call is cancelled
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Shared/Cancellation, Directory.Build.props, Snip.slnx, CLAUDE.md, DarkFactory/LaneRules.md, .claude/skills/new-project/SKILL.md, Hosts/Api/Snip.Api.UnitLibrary/SnipClient.cs, Hosts/Api/Snip.Api.UnitTests/SnipClientTests.cs, Original/Miller/Snip.Miller.UnitLibrary, Original/Miller/Snip.Miller.UnitTests, Original/Miller/Snip.Miller.Records.UnitLibrary, Original/Miller/Snip.Miller.Records.UnitTests, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/Runtime, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitTests/CancelledProgramTests.cs, Original/Miller/Snip.Miller.Verbs.Basic.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Basic.UnitTests, Original/Miller/Snip.Miller.Verbs.BootstrapCi.UnitLibrary, Original/Miller/Snip.Miller.Verbs.BootstrapCi.UnitTests, Original/Miller/Snip.Miller.Verbs.Contracts.UnitTests/VerbTestRun.cs, Original/Miller/Snip.Miller.Verbs.Sampling.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Sampling.UnitTests, Original/Miller/Snip.Miller.Verbs.Stats.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Stats.UnitTests, Original/Miller/Snip.Miller.Verbs.Summaries.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Summaries.UnitTests, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-719 — Stop snip data when its call is cancelled

## Goal

`snip data` stops, and frees what it holds, soon after the caller cancels it: a .NET program that cancels `SnipClient.RunAsync`, where the run is inside the caller's own process and nothing else can stop it.

## Context

Found by BL-617. No Miller project reads `SnipInvocation.Cancellation`, so a long run cannot be stopped short of ending the process: `bootstrap-ci -f x -n 2000000000`, `bootstrap -n 2000000000`, or `-n put 'end{while(true){}}'`. In the console Ctrl+C ends the process. Since ADR-0353 the MCP server runs each call in a process of its own and ends it when the call is cancelled, whatever the command does. So only the .NET API is affected. Decide where to look at the token: between records is cheap but does not reach a verb's work at the end of the stream or a DSL loop. mlr has nothing to match here.

## Acceptance criteria

- [x] A unit test cancels a run of each kind (many records, `bootstrap-ci -n 2000000000`, an endless DSL loop) and the run ends within the test's own time limit.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- `touches` was widened: a wait for someone else (a pipe, a command) needs a layer that `snip json` can use too (BL-820), and a verb with long
  work between records must look at the cancellation itself. ADR-0381 has the design and its limits.
- The DSL part waited for BL-692, which held the evaluator. Every pass of a loop and every function call looks at the cancellation.
- Measured on a busy computer: of 22 kinds of run over a million records or in long DSL functions, one ended by itself and the others within
  0.2 seconds of the cancellation, but for a `strrepeat` to 2,000,000,000 characters (2.8 seconds) and a `splitax` of 90,000,000 characters
  (1.0 second): such a function is one call, which looks at nothing. A run cancelled 0.3 seconds after its process started took 0.4 seconds.
  The first run of newly written files took 9 to 50 seconds to stop. The build from before this change is as slow to start then (53 seconds,
  and 1 second the next time), so that is the computer reading new files.
- Processor time before and after, medians of three rounds of five runs, 200,000 records: `cat` 812 to 922 and 781 to 922 ms, `sort -nr` 2,844 to
  3,031 and 2,422 to 2,859 ms, a simple `put` 891 to 984 and 906 to 969 ms, a loop-heavy `put` 4,469 to 4,891 and 4,547 to 5,062 ms, a loop of
  a million passes in `end` 1,203 to 1,406 and 1,297 to 1,344 ms. So no difference beyond the noise.
- Differential tests against mlr 6.24.0: Linux 2,592 passed, 9 skipped, 2 failed, which are the two `-I` rows of BL-811. Windows 2,569 passed,
  33 skipped, 1 failed: `Run_CommandThatDoesNotEndByItself_IsStopped` ("fills standard error") took 54 seconds of its 45 beside other work. It
  then passed 3 times of 3, and its command takes as long before this change.
- BL-914 has what is left: under MSYS2's `sh` on Windows, what `sh` had started runs on.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 5840f4f1 45a3a303.
- 2026-12-24: Doing -> Done. A cancelled snip data run ends with OperationCanceledException within about a second, stops its commands and leaves the originals of -I whole (ADR-0381).
