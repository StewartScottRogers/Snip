---
id: BL-145
title: Port csvkit's csvcut into Snip.Csvkit.Csvcut
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-143]
touches: [Original/Csvkit/Snip.Csvkit.Csvcut.UnitLibrary, Original/Csvkit/Snip.Csvkit.Csvcut.UnitTests]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-145 — Port csvkit's csvcut into Snip.Csvkit.Csvcut

## Goal

Snip.Csvkit.Csvcut runs csvkit 2.2.0's csvcut (filter and truncate columns): every option in Documentation/Product/Upstreams/Csvkit.md for it, its output bytes, its error messages and exit codes.

## Context

Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per csvkit tool). Inventory: Documentation/Product/Upstreams/Csvkit.md. csvkit and agate are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source with a unit test citing the source line. Filed by BL-025. Source: csvkit/utilities/csvcut.py at tag 2.2.0. Expose one entry point taking the arguments after the tool name, standard input, standard output and standard error, and returning the exit code, so BL-156 can register it with one line.

## Acceptance criteria

- [x] Unit tests exercise every csvcut option listed in Documentation/Product/Upstreams/Csvkit.md and pin its output on a small fixture.
- [x] Unit tests pin each argparser.error check in csvcut.py (text on standard error, exit 2) and -V printing 'csvcut 2.2.0'.
- [x] Snip.Csvkit.Csvcut.UnitLibrary meets the coverage and complexity gates.

## Notes

- Ported csvcut.py (2.2.0) as `CsvcutArguments` (parser: common options less `-L` and the `--blanks` group, then `-n`, `-c`, `-C`, `-x`) and `CsvcutTool.Run(arguments, stdin, stdout, stderr[, environment])`, the one entry point BL-156 registers. It reuses BL-143's `ColumnSelection`, `ColumnNameListing` and `CsvkitExceptionHandler`.
- csvcut.py's `main` makes no `argparser.error` call of its own. The tests pin the argparse errors csvcut reaches (unknown option, bad `-u` choice, bad `-K` int, `-c` with no value, the overridden `-L` and `--blanks`), each exiting 2 with the usage line first, plus `-V` printing `csvcut 2.2.0`.
- `-x` uses Python truth, so a `-u 2` float 0.0 counts as empty. `CsvcutTool.IsTrue` adds the float case that `CommonArguments.IsTrue` lacks.
- Found: the shared handler names agate's field size error `AgateFieldSizeLimitException` rather than `FieldSizeLimitError`. Filed as BL-259, and the csvcut test asserts only the message.
- Gates: Measure-CodeQuality for Snip.Csvkit.Csvcut.UnitLibrary shows 100% line, 100% branch, worst CRAP 8, 0 failing. The tests use in-memory files only, so they are platform-neutral. Full build clean, fast tests green.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 86ebce02 c4cd8114 e9194770.
- 2026-12-17: Doing -> Done. snip csv's csvcut part runs csvkit 2.2.0's csvcut: -n, -c, -C, -x and the common reader options, errors and exit codes
