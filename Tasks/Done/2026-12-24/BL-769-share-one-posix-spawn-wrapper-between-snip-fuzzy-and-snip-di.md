---
id: BL-769
title: Share one posix_spawn wrapper between snip fuzzy and snip disk
priority: Low
assignee: Claude
pipeline: direct
depends-on: []
touches: [Shared/UnixProcesses, Original/Fzf/Snip.Fzf.Process.UnitLibrary/Running/UnixProcessSpawner.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Processes/UnixDetachedProcess.cs, Snip.slnx]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-769 — Share one posix_spawn wrapper between snip fuzzy and snip disk

## Goal

One shared, tested library calls posix_spawn for every port that needs it.

## Context

BL-496 (ADR-0302) and BL-541 (ADR-0312) each call posix_spawn, because ports may not reference each other (ADR-0004) and code two ports need belongs in Shared/. fzf's starts a process group with given streams; gdu's opens /dev/null as the streams and takes arguments by their bytes.

## Acceptance criteria

- [x] BL-920 holds this task's work and criteria.

## Notes

Merged into BL-920 by BL-928, because one cause is one task (ADR-0395). Nothing was built here.

The criteria before that, none of them ticked:

- Neither port declares posix_spawn itself, and both use the shared library.
- Snip.Fzf.Process.IntegrationTests pass on Linux, and snip disk's o still passes a name that is not UTF-8 unchanged.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: 1badcd76.
- 2026-12-24: Doing -> Done. Not built: merged into BL-920 (ADR-0395, BL-928).
