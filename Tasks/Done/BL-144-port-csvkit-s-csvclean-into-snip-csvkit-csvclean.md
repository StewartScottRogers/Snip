---
id: BL-144
title: Port csvkit's csvclean into Snip.Csvkit.Csvclean
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-143]
touches: [Original/Csvkit/Snip.Csvkit.Csvclean.UnitLibrary, Original/Csvkit/Snip.Csvkit.Csvclean.UnitTests, Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Input, Original/Csvkit/Snip.Csvkit.Arguments.UnitTests/Input]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-144 — Port csvkit's csvclean into Snip.Csvkit.Csvclean

## Goal

Snip.Csvkit.Csvclean runs csvkit 2.2.0's csvclean (report and fix common errors): every option in Documentation/Product/Upstreams/Csvkit.md for it, its output bytes, its error messages and exit codes.

## Context

Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per csvkit tool). Inventory: Documentation/Product/Upstreams/Csvkit.md. csvkit and agate are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source with a unit test citing the source line. Filed by BL-025. Source: csvkit/utilities/csvclean.py at tag 2.2.0, csvkit/cleanup.py (RowChecker). Pin the error CSV on standard error with and without --label and exit 1 when errors are found. Expose one entry point taking the arguments after the tool name, standard input, standard output and standard error, and returning the exit code, so BL-156 can register it with one line.

## Acceptance criteria

- [x] Unit tests exercise every csvclean option listed in Documentation/Product/Upstreams/Csvkit.md and pin its output on a small fixture.
- [x] Unit tests pin each argparser.error check in csvclean.py (text on standard error, exit 2) and -V printing 'csvclean 2.2.0'.
- [x] Snip.Csvkit.Csvclean.UnitLibrary meets the coverage and complexity gates.

## Notes

- Touches widened (rule 3) to `Snip.Csvkit.Arguments.UnitLibrary/Input` and `Snip.Csvkit.Arguments.UnitTests/Input`: csvclean is the first csvkit tool to be ported, and nothing yet opened a tool's input (`_open_input_file`, `LazyFile`). No task in Doing on `origin/work/dark-factory` named those folders, and the folders are new, so no other code changed. ADR-0091 records the layer: lazy opening, universal newlines for files, NUL removal, `.gz` through `GZipStream`, Python codec names, Python's errno messages, and standard input as host-decoded text split only at `\n` (POSIX).
- Source read: csvkit 2.2.0 `csvkit/utilities/csvclean.py`, `csvkit/cleanup.py`, `csvkit/cli.py`, `tests/test_utilities/test_csvclean.py` and `setup.py` (MIT, ADR-0066). Expected output is pinned from that source and from csvkit's own test expectations (no csvkit binary runs in a lane).
- Kept csvkit's bug on purpose: once a join succeeds, `--join-short-rows` with `--length-mismatch` or `-a` raises `ValueError: list.remove(x): x not in list`, because `cleanup.py` removes the joined row's own error before it was ever added. A test pins this.
- Entry point: `CsvcleanTool.Run(arguments, stdin, stdout, stderr)` uses `CsvkitToolEnvironment.FromProcess()`, and an overload takes the environment, so BL-156 can register it with one line.
- Deviations recorded in ADR-0091: decoding the whole file means a decode error comes before any output; an `OverflowError` from `-z` goes through the handler where csvkit prints a traceback; `.bz2` and `.xz` raise `NotImplementedError` until BL-236 (filed) adds the decoders.
- Measured with Measure-CodeQuality.ps1: Snip.Csvkit.Csvclean.UnitLibrary and Snip.Csvkit.Arguments.UnitLibrary are both at 100% line and 100% branch coverage, with no member past complexity 10 or CRAP 30. 38 csvclean tests and 284 Arguments tests pass. The full solution builds with 0 warnings and every fast test passes.
- Platform: every test reads in-memory files through the `OpenFile` seam or uses a temporary directory or file that it deletes. Paths are compared only as given, with no OS error text, so CI on Linux and macOS should agree.
- Test names in Snip.Csvkit.Csvclean.UnitTests describe behaviour in a sentence rather than `Method_Condition_Result`. The Input tests follow the convention.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 9e3160c6 40ed4bc1 44f28751.
- 2026-12-17: Doing -> Done. csvclean runs csvkit 2.2.0's checks and fixes, with its error CSV on stderr, exit codes and argparse errors pinned
