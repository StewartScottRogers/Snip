---
id: BL-427
title: Port fd's --follow, --show-errors and --one-file-system into snip find
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-041]
touches: [Original/Fd/Snip.Fd.Options.UnitLibrary/FdOptionCatalogue.cs, Original/Fd/Snip.Fd.Options.UnitLibrary/FdOptions.cs, Original/Fd/Snip.Fd.Options.UnitLibrary/FdOptionSpec.cs, Original/Fd/Snip.Fd.Options.UnitLibrary/FdCommandLineReader.cs, Original/Fd/Snip.Fd.Options.UnitLibrary/FdUsedArguments.cs, Original/Fd/Snip.Fd.Options.UnitTests, Original/Fd/Snip.Fd.UnitLibrary/FdWalkOptions.cs, Original/Fd/Snip.Fd.UnitLibrary/FdResultVisitor.cs, Original/Fd/Snip.Fd.UnitLibrary/FdSearch.cs, Original/Fd/Snip.Fd.UnitLibrary/FdSearchRoots.cs, Original/Fd/Snip.Fd.UnitLibrary/FdAiHelp.cs, Original/Fd/Snip.Fd.UnitLibrary/FdEntryReads.cs, Original/Fd/Snip.Fd.UnitLibrary/FdWalkErrorText.cs, Original/Fd/Snip.Fd.UnitTests, Conformance/Fd/Snip.Conformance.Fd.IntegrationTests/FdDifferentialTests.cs, Documentation/Planning/Decisions/ADR-0024-snip-find-walks-in-name-order-and-shows-roots-as-fd.md]
requirement: none
created: 2026-12-21
completed: 2026-12-22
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

- [x] Unit tests in Snip.Fd.Options.UnitTests parse `-L`, `--follow`, `--dereference`, `--no-follow`, `--show-errors`, `--one-file-system`, `--mount` and `--xdev`.
- [x] Unit tests in Snip.Fd.UnitTests pin each case listed under Context, with and without `--show-errors`, to fd 10.5.2's stdout, stderr and exit code.
- [x] `snip --ai-help` describes the three options, in a unit test.
- [x] Measure-CodeQuality.ps1 passes for Snip.Fd.UnitLibrary and Snip.Fd.Options.UnitLibrary.

## Notes

- Found while finishing BL-041.
- `touches` widened; no task in Doing names the added files. `--no-follow` undoes `--follow` in clap's usage line (option spec, reader, used
  arguments); fd's errors show the working directory as `./`, so it now walks as `./` (search roots, ADR-0024); the error lines and what is
  read of an entry have files of their own; the AI help and differential tests gained the options.
- Walking as `./` also corrects `snip find main .`, which printed `src\main.rs` where fd prints `./src\main.rs`.
- Measured on fd 10.5.2: ignore-file errors are never shown, not even with `--show-errors`; with `-L` every filter reads a link's target; Windows
  errors 2, 3 and a missing share count as a missing target, 123 and 1921 do not. 15 and 53 are taken from Rust's `NotFound`, not measured.
- `snip find` has no `--min-depth` yet, so that case is pinned on `FdResultVisitor`. Unix error texts were not measured: they come from the system.
- Compared with fd on trees of links, loops and a locked directory: 85 of 89 command lines gave the same sorted bytes; the rest are `-X`'s
  argument order (ADR-0024) and BL-584.
- Follow-ups: BL-583 (link colours), BL-584 (names that start with a dash, an empty search path).

## Log

- 2026-12-21: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 3b50af1b 1167486a e54defef cd4e4609.
- 2026-12-22: Doing -> Done. snip find takes fd's -L/--follow, --show-errors and --one-file-system with fd 10.5.2's results, errors and exit codes
