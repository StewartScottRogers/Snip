---
id: BL-048
title: Wire fd's --exec and --exec-batch into snip find
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-009, BL-010]
touches: [Original/Fd/Snip.Fd.UnitLibrary/FdCommand.cs, Original/Fd/Snip.Fd.UnitTests/FdCommandTests.cs, Original/Fd/Snip.Fd.UnitLibrary/FdAiHelp.cs]
requirement: none
created: 2026-12-17
completed:
---
# BL-048 — Wire fd's --exec and --exec-batch into snip find

## Goal

`snip find -x` and `-X` run commands for each result as fd 10.5.2 does, instead of exiting 2 with "not yet ported".

## Context

BL-010 wired snip find but rejects `--exec` in `FdCommand.Run` until Snip.Fd.Exec (BL-009) lands. ADR-0024.

## Acceptance criteria

- [ ] `snip find -e cs -x <cmd>` runs the command per result with fd's placeholders, exit code and output, matching fd 10.5.2.
- [ ] Snip.Fd.UnitTests cover the wiring; `snip --ai-help` lists `-x` and `-X`.
- [ ] Measure-CodeQuality.ps1 passes.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: f6ea9426 bc95bb1f c73dfc7b.
