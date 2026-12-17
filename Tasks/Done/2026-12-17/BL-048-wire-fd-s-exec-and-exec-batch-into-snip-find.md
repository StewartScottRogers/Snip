---
id: BL-048
title: Wire fd's --exec and --exec-batch into snip find
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-009, BL-010, BL-046, BL-047, BL-050]
touches: [Original/Fd/Snip.Fd.UnitLibrary/FdCommand.cs, Original/Fd/Snip.Fd.UnitTests/FdCommandTests.cs, Original/Fd/Snip.Fd.UnitLibrary/FdAiHelp.cs, Original/Fd/Snip.Fd.UnitLibrary/FdSearch.cs, Original/Fd/Snip.Fd.UnitLibrary/FdResultVisitor.cs, Original/Fd/Snip.Fd.UnitTests/FdSearchTests.cs, Original/Fd/Snip.Fd.UnitTests/FdExecWiringTests.cs, Original/Fd/Snip.Fd.UnitLibrary/TextWriterByteStream.cs, Original/Fd/Snip.Fd.UnitTests/TextWriterByteStreamTests.cs]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-048 — Wire fd's --exec and --exec-batch into snip find

## Goal

`snip find -x` and `-X` run commands for each result as fd 10.5.2 does, instead of exiting 2 with "not yet ported".

## Context

BL-010 wired snip find but rejects `--exec` in `FdCommand.Run` until Snip.Fd.Exec (BL-009) lands. ADR-0024.

## Acceptance criteria

- [x] `snip find -e cs -x <cmd>` runs the command per result with fd's placeholders, exit code and output, matching fd 10.5.2.
- [x] Snip.Fd.UnitTests cover the wiring; `snip --ai-help` lists `-x` and `-X`.
- [x] Measure-CodeQuality.ps1 passes.

## Notes

- 2026-12-17 (lane 2, first pass, no code edited): the wiring needs three things not yet in the tree.
  (1) A real `IFdCommandLauncher`: only the tests' `RecordingCommandLauncher` exists; BL-046 (Doing) builds `ProcessCommandLauncher`.
  (2) `FdSearch.RunAsync` must collect the matches and hand them to `FdExecRunner` instead of printing them (`FdResultVisitor` too);
  BL-047 (Doing) holds `FdSearch.cs` and `FdSearchTests.cs`, so they were added to `touches` and BL-047 to `depends-on`.
  (3) The options parser takes only `--exec`; `-X`/`--exec-batch`, `--batch-size` and `-j`/`--threads` are filed as BL-050.
- Plan once they land: in `FdSearch`, when exec or batch commands are set, collect the matched paths as fd would print them
  (honouring `-a`), build templates with `FdCommandTemplate.ForEachResult`/`ForBatch` (measure fd's text and exit code for an
  `FdExecTemplateException`), expand with `FdPlaceholderExpander`, and run `FdExecRunner` with the parsed threads and batch size;
  inject the launcher through `FdCommand`'s internal constructor; drop the "not yet ported" branch in `FdCommand.Run`;
  test with a recording launcher in `FdExecWiringTests.cs`; add `-x`/`-X` to `FdAiHelp`.
- 2026-12-17 (lane 1): done as planned, decisions in ADR-0030. `FdSearch` takes a launcher factory
  (default `LaunchProcesses`: `ProcessCommandLauncher` over the new `TextWriterByteStream`, which decodes
  UTF-8 onto the invocation's writers so every host gets command output; added to `touches`, no other task names it).
  Templates are built before the search paths are checked (fd's order, measured: `-X '{}' . nosuch` gives the
  template error, exit 2, usage line always `fd`). Paths keep `./` as fd passes them (roots resolved as with `-0`).
  `-x` uses `--threads` (default logical CPUs), output written whole when more than one; `-X` uses `--batch-size`.
  `-x` with `-X` is already the parser's clap conflict (exit 2), matching fd.
- Measured with snip.exe vs the pinned fd.exe on a fixture: `-x` with every placeholder, `-X`, missing program
  (`-x` and `-X`), failing command, `-X '{}'`, `-t d -x` all give fd's exit code, stdout and stderr byte for byte;
  only `-x -j1`'s result order differs (snip walks in name order, ADR-0024).
- Measure-CodeQuality (Snip.Fd.UnitLibrary): 100% line, 100% branch, 0 failing members. Fast tests green;
  the new tests use only a temporary directory and `Path.DirectorySeparatorChar`, so they are platform-neutral.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: f6ea9426 bc95bb1f c73dfc7b.
- 2026-12-17: Doing -> Backlog. Waits on BL-046 (process launcher), BL-047 (holds FdSearch.cs) and BL-050 (parse -X, --batch-size, --threads)
- 2026-12-17: Backlog -> Doing. Criteria at claim: f6ea9426 bc95bb1f c73dfc7b.
- 2026-12-17: Doing -> Done. snip find -x/-X run commands per result and in batches with fd's placeholders, paths, errors and exit codes
