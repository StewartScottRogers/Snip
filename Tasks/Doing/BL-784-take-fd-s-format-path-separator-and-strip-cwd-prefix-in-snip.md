---
id: BL-784
title: Take fd's --format, --path-separator and --strip-cwd-prefix in snip find
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fd/Snip.Fd.Options.UnitLibrary/FdOptionCatalogue.cs, Original/Fd/Snip.Fd.Options.UnitLibrary/FdOptions.cs, Original/Fd/Snip.Fd.Options.UnitTests, Original/Fd/Snip.Fd.UnitLibrary/FdSearch.cs, Original/Fd/Snip.Fd.UnitLibrary/FdAiHelp.cs, Original/Fd/Snip.Fd.UnitTests]
requirement: none
created: 2026-12-23
completed:
---
# BL-784 — Take fd's --format, --path-separator and --strip-cwd-prefix in snip find

## Goal

`snip find` takes `--format <fmt>`, `--path-separator <separator>` and `--strip-cwd-prefix[=<when>]` with fd 10.5.2's output and errors.

## Context

`FdResultFormatter` and `FdFormatTemplate` in Snip.Fd.Output already render all three (BL-008), but `FdOptionCatalogue` does not take the options, so
`snip find --format '{}'` exits 2 where fd prints each result. `FdSearch.CreatePrintingVisitor` passes no template and no separator. fd never
colours `--format` output, not even with `--color always`, so nothing should be read for a colour then. fd takes `/` as the separator on Windows when
`MSYSTEM` is set and not empty.

## Acceptance criteria

- [ ] Unit tests in Snip.Fd.UnitTests pin each option's output, and each invalid value's error and exit code, measured on fd 10.5.2.
- [ ] `snip --ai-help` lists the three options.
- [ ] Measure-CodeQuality.ps1 passes for Snip.Fd.Options.UnitLibrary and Snip.Fd.UnitLibrary.

## Notes

- Found while finishing BL-583.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: a0c7345d d176c7b4 b2475260.
