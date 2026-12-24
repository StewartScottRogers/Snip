---
id: BL-872
title: Find why snip data once reported a broken pipe on Linux where a gone command left a pipe that is just full
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.UnitLibrary/CommandInput.cs, Original/Miller/Snip.Miller.UnitTests/CommandInputTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerPipedCommandDifferentialTests.cs]
requirement: none
created: 2026-12-24
completed:
---
# BL-872 — Find why snip data once reported a broken pipe on Linux where a gone command left a pipe that is just full

## Goal

`snip data` stays quiet, as mlr 6.24.0 does, when a command that reads nothing leaves a pipe that is exactly full, also on a loaded computer.

## Context

Seen once in BL-674, on Linux in a container while the computer was busy: `Run_CommandReadsNothingAndThePipeIsJustFull_EndsAsMlr` (`-n put 'end{printn | "exit 0", leftpad("x", 65536, "x")}'`) gave exit 1 and `mlr: write |1: broken pipe` where mlr exits 0. Alone it passed 3 times of 3. BL-674 changes nothing that starts or feeds a command.

`CommandInput` lets go of the end the command reads from once a write has taken `LongestWait`, 1 second (ADR-0359). It cannot tell a write that waits for room from one the computer was slow to make; that is a guess from the code, not measured. If it is so, decide whether the timer can look at whether the pipe is full before it lets go.

## Acceptance criteria

- [ ] The cause is shown by a run that fails on purpose, and written under Notes.
- [ ] A unit test of `CommandInput` pins the cause and passes, or Notes say why the behaviour stays and the test allows for it.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for every library changed.

## Notes

- 2026-12-24: BL-688 reported the same test failing the other way round (BL-874): mlr got the broken pipe and snip exited 0. First check from the test's output which side failed in each case. If mlr itself can go either way, the two are one race and belong in one fix.

## Log

- 2026-12-24: Created.
