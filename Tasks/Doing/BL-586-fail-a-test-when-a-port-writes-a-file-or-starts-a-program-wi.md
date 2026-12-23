---
id: BL-586
title: Fail a test when a port writes a file or starts a program without asking SideEffectGate
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [CommandLine/Composition/Snip.Composition.UnitTests]
requirement: none
created: 2026-12-22
completed:
---
# BL-586 — Fail a test when a port writes a file or starts a program without asking SideEffectGate

## Goal

A port that starts a program or writes a file without asking `SideEffectGate` fails a fast test, so the MCP server cannot come to allow it unnoticed.

## Context

ADR-0213 lets an MCP call only read. Each place that writes or starts something asks `SideEffectGate` first, but nothing finds a new place that does not. The places today are found by searching production code for `Process.Start`, `new Process`, `File.Write`/`Create`/`Append`/`Delete`/`Move`, writable `FileStream`s and `StreamWriter(path`. gdu's deletion files and child processes are reached only through the terminal, which is refused, and csvkit's `DiskSqliteFileStore` is replaced by the read-only store, so they need a listed reason.

## Acceptance criteria

- [ ] A unit test reads the production sources (or assemblies) of `Original` and `Shared` and fails, naming the file, when one writes a file or starts a program and neither calls `SideEffectGate` nor is listed with a reason.
- [ ] The test is shown to fail for a deliberately ungated call.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 8acbec4e 4377935c.
