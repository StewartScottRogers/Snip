---
id: BL-584
title: Keep ./ before snip find paths that start with a dash and refuse an empty search path as fd does
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-427]
touches: [Original/Fd/Snip.Fd.Output.UnitLibrary/FdPathText.cs, Original/Fd/Snip.Fd.Output.UnitTests, Original/Fd/Snip.Fd.Options.UnitLibrary/FdCommandLineReader.cs, Original/Fd/Snip.Fd.Options.UnitTests, Original/Fd/Snip.Fd.UnitLibrary/FdSearchRoots.cs, Original/Fd/Snip.Fd.UnitTests, Original/Fd/Snip.Fd.UnitLibrary/FdAiHelp.cs, Conformance/Fd/Snip.Conformance.Fd.IntegrationTests/FdDifferentialTests.cs, Documentation/Planning/Decisions/ADR-0024-snip-find-walks-in-name-order-and-shows-roots-as-fd.md]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-584 — Keep ./ before snip find paths that start with a dash and refuse an empty search path as fd does

## Goal

`snip find` keeps `./` before a result that would otherwise start with `-`, walks a search path of `-` as fd does, and refuses an empty search path with clap's error.

## Context

ADR-0024. Measured on fd 10.5.2 for Windows, in a directory holding `-f` and `-d\g`:

- `fd` prints `./-f`, `./-d\` and `./-d\g`, where every other result loses its `./` (fd's `stripped_path`);
- `fd . -`, with a directory named `-`, prints `.\-\q`;
- `fd zzz ""` prints `error: a value is required for '[path]...' but none was supplied`, a blank line and the help footer, and exits 2. `snip find` searches the working directory instead.

## Acceptance criteria

- [x] Unit tests pin the three measured cases to fd 10.5.2's stdout, stderr and exit code.
- [x] Measure-CodeQuality.ps1 passes for Snip.Fd.Output.UnitLibrary, Snip.Fd.Options.UnitLibrary and Snip.Fd.UnitLibrary.

## Notes

- Found while finishing BL-427.
- `touches` widened with `FdAiHelp.cs` (`--ai-help` keeps pace), `FdDifferentialTests.cs` (the oracle check) and ADR-0024, whose
  text on search roots was no longer true. No other task in Doing named them.
- Measured on fd 10.5.2, with `MSYSTEM` unset (fd prints `/` on Windows when it is set). For names starting with a dash:
  - `-x`, `-X`, `-0` and `{}` give the whole path with `./`; `--format {}` keeps it too. `snip find` already did for `-x`, `-X` and
    `-0` without a search path; it did not for plain output, nor for anything under a search path of `-`.
  - fd itself hands over a bare dash in `{/}`, `{.}` and `{/.}`, and in every path under a search path such as `-- -d`. snip
    matches it (ADR-0002); `--ai-help` says to put `--` before those placeholders.
  - `.\-\q` starts with the native separator, where the default root starts with `./`.
  - An unknown option after an empty path (`zzz "" --nope`) is reported before the empty path; a known one is not.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: f5d5b784 98922e22.
- 2026-12-23: Doing -> Done. snip find keeps ./ before a dash, walks - as fd does and refuses an empty search path.
