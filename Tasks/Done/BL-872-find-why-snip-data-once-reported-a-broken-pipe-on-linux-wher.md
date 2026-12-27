---
id: BL-872
title: Find why snip data and mlr sometimes disagree about a pipe that is just full on Linux
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.UnitLibrary/CommandInput.cs, Original/Miller/Snip.Miller.UnitTests/CommandInputTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerPipedCommandDifferentialTests.cs, Original/Miller/Snip.Miller.UnitLibrary/LinuxPipeWriteStream.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerProcesses.cs, Original/Miller/Snip.Miller.UnitLibrary/CLAUDE.md, Original/Miller/Snip.Miller.UnitTests/ManualTimerClock.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerComparer.cs, Documentation/Planning/Decisions/ADR-0461-snip-data-lets-go-of-a-commands-pipe-only-when-the-pipe-has-no-room.md]
requirement: none
created: 2026-12-24
completed: 2026-12-26
---
# BL-872 — Find why snip data and mlr sometimes disagree about a pipe that is just full on Linux

## Goal

`snip data` stays quiet, as mlr 6.24.0 does, when a command that reads nothing leaves a pipe that is exactly full, also on a loaded computer.

## Context

Seen once in BL-674, on Linux in a container while the computer was busy: `Run_CommandReadsNothingAndThePipeIsJustFull_EndsAsMlr` (`-n put 'end{printn | "exit 0", leftpad("x", 65536, "x")}'`) gave exit 1 and `mlr: write |1: broken pipe` where mlr exits 0. Alone it passed 3 times of 3. BL-674 changes nothing that starts or feeds a command.

`CommandInput` lets go of the end the command reads from once a write has taken `LongestWait`, 1 second (ADR-0359). It cannot tell a write that waits for room from one the computer was slow to make; that is a guess from the code, not measured. If it is so, decide whether the timer can look at whether the pipe is full before it lets go.

BL-874 was about the same test and was merged into this task on 2026-12-24 (BL-928). Found by BL-688: in one run of the whole Miller differential suite in a busy Linux container, after 2 minutes 1 second, it was mlr that ended with exit code 1 and `mlr: write |1: broken pipe`, and snip with 0. Run alone right after, the test passed 3 times of 3. Likely cause, not proven: the command ends before mlr has written the 65,536 characters. BL-859 handles a like fault of mlr's in the `head` cases.

## Acceptance criteria

- [x] The cause is shown by a run that fails on purpose, and written under Notes.
- [x] A unit test of `CommandInput` pins the cause and passes, or Notes say why the behaviour stays and the test allows for it.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for every library changed.
- [x] The test passes in 20 runs of 20 on Linux with the processor busy, and still fails when snip's answer is not one mlr gives.

## Notes

- BL-939 is about the same class not ending on Windows: read it first. It did not find a cause that explains this one.

- 2026-12-24: BL-688 reported the same test failing the other way round (BL-874): mlr got the broken pipe and snip exited 0. First check from the test's output which side failed in each case. If mlr itself can go either way, the two are one race and belong in one fix.

**Cause, shown on Linux (2026-12-26).** Two, and both fit what was seen.

1. snip alone: the 1 second timer took a late write for a waiting one. snip writes the 65,536 characters in 64 pieces of 1,024; with every write held back 1.5 s (`strace -f -e inject=write:delay_enter=1500000`) it failed with `mlr: write |1: broken pipe`, exit 1, and mlr under the same delay exited 0. Fixed (ADR-0461): the same run now exits 0. This is BL-674's direction.
2. Both programs: Linux gives a user who holds many pipes new ones of 8,192 bytes. Run as a user of its own holding 1,500 pipes, snip failed at once and mlr after 2 minutes 1 second, both with the broken pipe. When the shortage differs between the two runs they disagree, either way round. This fits BL-874's direction and its 2 minutes, though the shortage was not seen in that run. snip answers as mlr there, so it stays; the just-full test now repeats a run of mlr that got the broken pipe.

`poll` on the written end was tried first and was wrong: it reports the pipe full when the 63rd of 64 writes still fits. On Linux the stream now writes without waiting and says when it has to wait. Widened `touches` for the files that took; no task in Doing named them. Windows and macOS decide by time alone, as before.

Results: `Run_CommandReadsNothingAndThePipeIsJustFull_EndsAsMlr` passed 20 of 20 in a Linux container with all 22 processors spinning, and failed when `CommandInput` was broken on purpose (mlr 0, snip 1). `MillerPipedCommandDifferentialTests` passed 51 of 51 on Linux. That class and the prepipe one on Windows: 129 passed, 30 skipped; in the first of two runs `Run_ReaderOfTheCallersOwn_IsTheCommandsStandardInput` (`--prepipex sort`, which `CommandInput` has no part in) failed once on the loaded computer and passed 3 of 3 alone.

## Log

- 2026-12-24: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: 90f8007c dfc069c1 c6f0a6bf 41d0b5cd.
- 2026-12-26: Doing -> Done. A late write is no longer taken for a waiting one on Linux (ADR-0461); 20 of 20 on a busy Linux container.
