---
id: BL-903
title: Take fd's --size in snip find
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fd/Snip.Fd.Options.UnitLibrary, Original/Fd/Snip.Fd.Options.UnitTests, Original/Fd/Snip.Fd.Filters.UnitLibrary, Original/Fd/Snip.Fd.Filters.UnitTests, Original/Fd/Snip.Fd.UnitLibrary/FdAiHelp.cs, Original/Fd/Snip.Fd.UnitLibrary/FdFilterBuilder.cs, Original/Fd/Snip.Fd.UnitLibrary/FdFileLength.cs, Original/Fd/Snip.Fd.UnitLibrary/FdResultVisitor.cs, Original/Fd/Snip.Fd.UnitTests/FdSizeFilterTests.cs, Conformance/Fd/Snip.Conformance.Fd.IntegrationTests/FdSizeDifferentialTests.cs, Documentation/Product/Upstreams/Fd.md, Hosts/Api/Snip.Api.UnitTests/SnipClientFindSizeTests.cs, Hosts/Mcp/Snip.Mcp.UnitTests/SnipToolCatalogueFindSizeTests.cs]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-903 — Take fd's --size in snip find

## Goal

`snip find` takes fd 10.5.2's `-S`/`--size`.

## Context

Noticed by Snippy: `snip find --sise 1k x .` suggests `--size`, as fd does, but `--size` answers `not yet ported from fd`. No task on the board covered it. fd reads `[+-]NUM[UNIT]`, takes the option several times, and has units in powers of 1000 (`k`) and of 1024 (`ki`).

## Acceptance criteria

- [x] Differential tests compare `-S` and `--size` with fd 10.5.2: `+`, `-` and exact, each unit in both cases, several at once, folders and links, 0, sizes past 64 bits, and each malformed value with its message and exit code.
- [x] Notes list every other option in `FdOptionCatalogue` that is still not ported, each with its task; one without a task gets one.
- [x] Fd.md and `snip --ai-help find` describe the option.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Notes

- Widened `touches`: the filter is built and the length read in `Snip.Fd.UnitLibrary`, and the tests and Fd.md belong to the task. `FdEntryInspector.cs` is left to the
  task that reads each file by its exact name; `FdFileLength.cs` reads the length, by the exact name too.
- `SizeConstraint` was there from BL-007 but nothing used it. It took a line break after the unit, which fd refuses.
- fd reports an unknown option before an invalid value just before it (Fd.md, "Size"). `FdCommandLineReader` now does so for every option.
- Options in `FdOptionCatalogue` still not ported, by task:
  - BL-784: `--format`, `--path-separator`, `--strip-cwd-prefix`.
  - BL-929: `-s`, `--case-sensitive`, `-i`, `--ignore-case`, `--regex`, `-F`, `--fixed-strings`, `--literal`, `--exact`, `--and`, `-p`, `--full-path`.
  - BL-930: `--min-depth`, `--mindepth`, `--exact-depth`, `--prune`, `-E`, `--exclude`, `--ignore-file`, `--ignore-contain`.
  - BL-931: `--max-results`, `-1`, `-q`, `--quiet`, `--has-results`, `--max-buffer-time`.
  - BL-932: `-C`, `--base-directory`, `--search-path`, `--relative-path`.
  - BL-933: `-l`, `--list-details`, `--hyperlink`, `--hyper`.
  - BL-934: `--gen-completions`.

- Measured on the final code: Fd differential tests 242 passed, 3 skipped on Windows and 234 passed, 11 skipped on Linux; the skipped ones are the other platform's terminal tests. 0 members fail the quality gates.
- Without `-S` the CPU time on 20,000 files is as before (median 1.19 s, was 1.21 s).

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 28beb271 2e74e2e0 5f014965 8374a2f7.
- 2026-12-24: Doing -> Done. snip find takes -S and --size as fd 10.5.2 does, on Windows and Linux; every other unported option has a task.
