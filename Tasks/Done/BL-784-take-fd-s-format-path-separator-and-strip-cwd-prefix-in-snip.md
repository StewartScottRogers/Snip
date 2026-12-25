---
id: BL-784
title: Take fd's --format, --path-separator and --strip-cwd-prefix in snip find
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fd/Snip.Fd.Options.UnitLibrary, Original/Fd/Snip.Fd.Options.UnitTests, Original/Fd/Snip.Fd.Output.UnitLibrary, Original/Fd/Snip.Fd.Output.UnitTests, Original/Fd/Snip.Fd.Exec.UnitLibrary, Original/Fd/Snip.Fd.Exec.UnitTests, Original/Fd/Snip.Fd.UnitLibrary/FdSearch.cs, Original/Fd/Snip.Fd.UnitLibrary/FdPathSeparator.cs, Original/Fd/Snip.Fd.UnitLibrary/FdAiHelp.cs, Original/Fd/Snip.Fd.UnitTests, Conformance/Fd/Snip.Conformance.Fd.IntegrationTests/FdPrintingOptionsDifferentialTests.cs, Hosts/Api/Snip.Api.UnitTests/SnipClientFindSizeTests.cs, Hosts/Mcp/Snip.Mcp.UnitTests/SnipToolCatalogueFindSizeTests.cs, Documentation/Planning/Decisions/ADR-0017-fd-output-formats-walk-paths-by-explicit-separator.md]
requirement: none
created: 2026-12-23
completed: 2026-12-24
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

- [x] Unit tests in Snip.Fd.UnitTests pin each option's output, and each invalid value's error and exit code, measured on fd 10.5.2.
- [x] `snip --ai-help` lists the three options.
- [x] Measure-CodeQuality.ps1 passes for Snip.Fd.Options.UnitLibrary and Snip.Fd.UnitLibrary.

## Notes

- Found while finishing BL-583.
- `touches` widened: with a separator set fd builds each placeholder again from the path's components, for `--format` and `-x` alike, so the change
  reaches the Output and Exec parts (`FdPathComponents`). ADR-0017 said that `/` stays in a placeholder; corrected.
- `--strip-cwd-prefix` is refused beside a search path, so the parser now knows which conflicting arguments came first (`FdOptionCatalogue.Conflicts`).
- Fixed on the spot: a `--format` template of many `{` took time that grew with the square of its length; `-x` read `{}}` as a placeholder where fd
  prints `{}`; `{//}` lost the last separator at the root of a network share.
- With `MSYSTEM` set, as in Git Bash, `snip find` now prints `/` on Windows, as fd does. Three test projects that expected `\` no longer depend on the shell.
- Filed BL-954: paths below a bare drive (`Z:`).

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: a0c7345d d176c7b4 b2475260.
- 2026-12-24: Doing -> Done. snip find takes --format, --path-separator and --strip-cwd-prefix with fd 10.5.2's output and errors, alone and beside -0, -a, --color, -x and -X.
