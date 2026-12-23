---
id: BL-427
title: Port fd's --follow, --show-errors and --one-file-system into snip find
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-041]
touches: [Original/Fd/Snip.Fd.Options.UnitLibrary/FdOptionCatalogue.cs, Original/Fd/Snip.Fd.Options.UnitLibrary/FdOptions.cs, Original/Fd/Snip.Fd.Options.UnitTests, Original/Fd/Snip.Fd.UnitLibrary/FdWalkOptions.cs, Original/Fd/Snip.Fd.UnitLibrary/FdResultVisitor.cs, Original/Fd/Snip.Fd.UnitLibrary/FdSearch.cs, Original/Fd/Snip.Fd.UnitTests]
requirement: none
created: 2026-12-21
completed:
---
# BL-427 — Port fd's --follow, --show-errors and --one-file-system into snip find

## Goal

`snip find` accepts fd 10.5.2's `-L`/`--follow`, `--show-errors` and `--one-file-system` and gives fd's results, errors and exit codes with them.

## Context

ADR-0002, ADR-0014. fd's long names are already listed in `FdOptionCatalogue.UpstreamLongNames`; these three have no entry in its ported options.
Snip.Walk already does the walking: set `WalkOptions.FollowLinks`, `StayOnFileSystem` and, for `-L`, `ReportIgnoredLinksNotFollowed`.
`FdResultVisitor.VisitProblem` drops every problem today. BL-041's Notes hold what was measured on fd 10.5.2 for Windows:

- with `-L`, a link whose target is missing is a result, not an error, even when it is ignored or hidden, and `--min-depth` hides it;
- with `-L`, two links to each other are errors: `[fd error]: s\x: The name of the file cannot be resolved by the system. (os error 1921)`;
- a loop is an error: `[fd error]: File system loop found: s\a\up points to an ancestor s`;
- an unlistable directory is a result and an error: `[fd error]: s\locked: Access is denied. (os error 5)`;
- these errors leave the exit code at 0.

## Acceptance criteria

- [ ] Unit tests in Snip.Fd.Options.UnitTests parse `-L`, `--follow`, `--dereference`, `--no-follow`, `--show-errors`, `--one-file-system`, `--mount` and `--xdev`.
- [ ] Unit tests in Snip.Fd.UnitTests pin each case listed under Context, with and without `--show-errors`, to fd 10.5.2's stdout, stderr and exit code.
- [ ] `snip --ai-help` describes the three options, in a unit test.
- [ ] Measure-CodeQuality.ps1 passes for Snip.Fd.UnitLibrary and Snip.Fd.Options.UnitLibrary.

## Notes

- Found while finishing BL-041.

## Log

- 2026-12-21: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 3b50af1b 1167486a e54defef cd4e4609.
