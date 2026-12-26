---
id: BL-872
title: Find why snip data and mlr sometimes disagree about a pipe that is just full on Linux
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.UnitLibrary/CommandInput.cs, Original/Miller/Snip.Miller.UnitTests/CommandInputTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerPipedCommandDifferentialTests.cs]
requirement: none
created: 2026-12-24
completed:
---
# BL-872 — Find why snip data and mlr sometimes disagree about a pipe that is just full on Linux

## Goal

`snip data` stays quiet, as mlr 6.24.0 does, when a command that reads nothing leaves a pipe that is exactly full, also on a loaded computer.

## Context

Seen once in BL-674, on Linux in a container while the computer was busy: `Run_CommandReadsNothingAndThePipeIsJustFull_EndsAsMlr` (`-n put 'end{printn | "exit 0", leftpad("x", 65536, "x")}'`) gave exit 1 and `mlr: write |1: broken pipe` where mlr exits 0. Alone it passed 3 times of 3. BL-674 changes nothing that starts or feeds a command.

`CommandInput` lets go of the end the command reads from once a write has taken `LongestWait`, 1 second (ADR-0359). It cannot tell a write that waits for room from one the computer was slow to make; that is a guess from the code, not measured. If it is so, decide whether the timer can look at whether the pipe is full before it lets go.

BL-874 was about the same test and was merged into this task on 2026-12-24 (BL-928). Found by BL-688: in one run of the whole Miller differential suite in a busy Linux container, after 2 minutes 1 second, it was mlr that ended with exit code 1 and `mlr: write |1: broken pipe`, and snip with 0. Run alone right after, the test passed 3 times of 3. Likely cause, not proven: the command ends before mlr has written the 65,536 characters. BL-859 handles a like fault of mlr's in the `head` cases.

## Acceptance criteria

- [ ] The cause is shown by a run that fails on purpose, and written under Notes.
- [ ] A unit test of `CommandInput` pins the cause and passes, or Notes say why the behaviour stays and the test allows for it.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for every library changed.
- [ ] The test passes in 20 runs of 20 on Linux with the processor busy, and still fails when snip's answer is not one mlr gives.

## Notes

- BL-939 is about the same class not ending on Windows: read it first. It did not find a cause that explains this one.

- 2026-12-24: BL-688 reported the same test failing the other way round (BL-874): mlr got the broken pipe and snip exited 0. First check from the test's output which side failed in each case. If mlr itself can go either way, the two are one race and belong in one fix.

## Log

- 2026-12-24: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: 90f8007c dfc069c1 c6f0a6bf 41d0b5cd.
