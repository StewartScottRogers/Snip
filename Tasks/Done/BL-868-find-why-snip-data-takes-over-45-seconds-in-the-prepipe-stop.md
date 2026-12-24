---
id: BL-868
title: Find why snip data takes over 45 seconds in the prepipe stop tests on Windows
priority: High
assignee: Claude
pipeline: direct
depends-on: []
touches: [Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerPrepipeDifferentialTests.cs]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-868 — Find why snip data takes over 45 seconds in the prepipe stop tests on Windows

## Goal

`Run_CommandThatDoesNotEndByItself_IsStopped` passes on Windows for a reason that is understood, and fails only when snip does not stop a command.

## Context

In Integration run 51571478506 (73a6a00a, Windows) two of its five rows broke their limit of 45 seconds: `fills standard error` took 55 s, and `never reads its input`, whose command is only `echo a=1`, took 50 s. The exit code and the output were right. The merge of 73a6a00a waits for the answer.

Measured afterwards on another Windows computer at the same commit: in the first run after a build all five rows took 43 to 45 s, whatever their command, and one failed. In the next two runs they took 1 to 11 s. The whole test project took 5, 14, 10, 51 and 74 s on Windows in the last five candidates (92a6ff52, 4fc2add4, d6e282d9, 0cc584d7, 73a6a00a), and 0cc584d7 does not hold BL-789 (2548316b), which rewrote how commands are started. So a slow first start of a fresh build is likely, and a fault of BL-789 is not ruled out. Copying the built folder and starting that copy took only 1 to 4 s, five at once included, so the cause of the 43 s is not found.

## Acceptance criteria

- [x] Notes say where the time goes (before snip's own code runs, in the read, in stopping the command, or in waiting for its output to close), measured in a first run after a build and in later ones, at 0cc584d7 and at 73a6a00a.
- [x] If snip or BL-789's change is the cause, it is fixed. If the start of a fresh program is, the test measures the stopping without that start.
- [x] The limit is not raised, and a command that is really left running still fails the test, shown by a deliberate change.

## Notes

**Where the time goes (measured on one Windows computer, 2026-12-24, Release, timestamps inside snip and the test).** Nearly all of it passes while snip loads its own libraries, before it starts the command.

| Commit | Run | The five rows | From `Main` to the command |
|---|---|---|---|
| 73a6a00a | first after a build | 50 to 55 s, all failed | about 48 s |
| 73a6a00a | second | 1 to 2 s | under 1 s |
| 0cc584d7 | first after a build | 40 to 42 s, all passed | 37 to 39 s, the command's own short run included |
| 0cc584d7 | second | 1 to 2 s | about 1 s, the same |

- Stopping is quick: at 0cc584d7 snip ended at most 0.6 s after it closed the command's output, in the first run too.
- 0cc584d7 does not hold BL-789 and is slow in the same way, so BL-789 is not the cause. One first run each on a busy computer does not show a difference between the commits.
- **New file content triggers it, not the build or the folder.** A published snip, copied unchanged, took 1.4 s with five at once. With 16 random bytes added to each snip library it took 42 s, and 1 to 2 s the second time. One process alone took 45.6 s, so the rows running together is not the cause. Reading all the files first took 86 ms and did not help (50 s).
- In a run of 40 s snip used 0.6 s of processor time: it waits. Defender's process used 2.6 processors meanwhile, and 1.3 afterwards.
- **Concluded, not measured:** the wait is Windows checking unknown program files, by Defender or Smart App Control; and the CI failure has the same cause. The CI log has no times inside snip.

**The fix is in the test.** Each row's command first writes `started.txt`, which reads no input and writes nothing to its streams, and the 45 s count from there. The 90 s limit on the whole run is as it was, and says whether the command had started. A first run after a build then took 45 to 47 s and passed.

**Deliberate faults, in a copy:** without the stop, `goes on without writing` failed at 59.9 s and both `writes for ever` rows at 90 s, with "snip or something it started still ran". A snip that hung before the start failed at 90 s with "before it had started the command". A command without the record failed with "never recorded its start".

**Checked:** the whole Miller differential suite on Windows, 2392 passed, 0 failed, 31 skipped (none of the five rows); the five rows in a Linux container, 5 passed.

**Inherited handles.** They play no part in the slow run. `WindowsCommandStart` gives its program an explicit list. But its short-lived inheritable copies can reach a program that `Process.Start` starts at that moment in the same process (measured): BL-878. BL-879 is about loading only the needed command's libraries.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 167e6343 9b1430c3 cdfe19b2.
- 2026-12-24: Doing -> Done. The time went into Windows loading snip's new libraries, not into stopping. The test now times from the command's own start.
