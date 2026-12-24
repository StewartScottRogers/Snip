---
id: BL-586
title: Fail a test when a port writes a file or starts a program without asking SideEffectGate
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [CommandLine/Composition/Snip.Composition.UnitTests, Documentation/Planning/Decisions/ADR-0327-a-test-follows-the-compiled-ports-to-find-a-side-effect-that-does-not-ask-the-gate.md]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-586 — Fail a test when a port writes a file or starts a program without asking SideEffectGate

## Goal

A port that starts a program or writes a file without asking `SideEffectGate` fails a fast test, so the MCP server cannot come to allow it unnoticed.

## Context

ADR-0213 lets an MCP call only read. Each place that writes or starts something asks `SideEffectGate` first, but nothing finds a new place that does not. The places today are found by searching production code for `Process.Start`, `new Process`, `File.Write`/`Create`/`Append`/`Delete`/`Move`, writable `FileStream`s and `StreamWriter(path`. gdu's deletion files and child processes are reached only through the terminal, which is refused, and csvkit's `DiskSqliteFileStore` is replaced by the read-only store, so they need a listed reason.

## Acceptance criteria

- [x] A unit test reads the production sources (or assemblies) of `Original` and `Shared` and fails, naming the file, when one writes a file or starts a program and neither calls `SideEffectGate` nor is listed with a reason.
- [x] The test is shown to fail for a deliberately ungated call.

## Notes

- The test reads the compiled libraries with System.Reflection.Metadata and follows their calls; why, and what it cannot see, is in ADR-0327.
- `AllowedSideEffects.cs` lists 18 calls, each with a reason found by reading the code. No ungated call that an MCP call can reach was found.
- Trial: the question was taken out of MillerDiskFiles.Open, ProcessCommandLauncher.LaunchAsync, ItemDeleter.Truncate, SystemPagerProcesses.TryStart and SystemChildProcesses.FailureToFind. The test failed and named the call behind each. The files were restored.
- After the rebase onto BL-702 (`--prepipe`), each program it starts passes. Trial: without the questions in MillerPrepipe.Start and MillerProcesses.StartReading the test failed and named CreateProcessW and posix_spawn; the files were restored. The test reported only `statx`, new in `snip find`, which reads a file's status: added to the harmless native functions.
- The root CLAUDE.md, LaneRules.md and Snip.Composition.UnitLibrary/CLAUDE.md do not mention the test; the first two still say that nothing else checks this. Not changed here.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 8acbec4e 4377935c.
- 2026-12-23: Doing -> Done. A fast test follows the compiled ports and fails, naming file, line and call, for a side effect that does not ask SideEffectGate
