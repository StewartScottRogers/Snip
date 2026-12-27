---
id: BL-985
title: Find why tee -p in snip data waited for a command that system had started on Windows
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.UnitLibrary, Original/Miller/Snip.Miller.UnitTests, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerSystemBesideTeeTests.cs]
requirement: none
created: 2026-12-27
completed:
---
# BL-985 — Find why tee -p in snip data waited for a command that system had started on Windows

## Goal

`snip data` on Windows never waits in `tee -p` for a program that `system` started.

## Context

Integration run 52085883646 at 01e831ec, Windows: `Run_SystemStartsCommandsMeanwhile_TeeStartsItsCommandAndDoesNotWaitForThem` took 24.2 s in its longest run, over its limit. It passed at df1094e7 with the same code. BL-945 fixed a fault nearby (a handle inherited by a program started at the same time). Decide whether snip waited or the runner was only slow, and say how you know.

## Acceptance criteria

- [ ] The Notes name the cause with evidence; a fault in snip has a fix and a test that fails without it, and a slow runner has a test that no longer depends on its speed, without a higher limit hiding a real wait.

## Notes

## Log

- 2026-12-27: Created.
- 2026-12-27: Backlog -> Doing. Criteria at claim: 1d7c3440.
