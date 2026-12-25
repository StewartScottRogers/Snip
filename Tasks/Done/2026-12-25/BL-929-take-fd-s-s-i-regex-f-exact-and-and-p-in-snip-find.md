---
id: BL-929
title: Take fd's -s, -i, --regex, -F, --exact, --and and -p in snip find
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fd/Snip.Fd.Options.UnitLibrary, Original/Fd/Snip.Fd.Options.UnitTests, Conformance/Fd, Original/Fd/Snip.Fd.Filters.UnitLibrary, Original/Fd/Snip.Fd.Filters.UnitTests, Original/Fd/Snip.Fd.UnitLibrary, Original/Fd/Snip.Fd.UnitTests, Documentation/Product/Upstreams/Fd.md, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-24
completed: 2026-12-25
---
# BL-929 — Take fd's -s, -i, --regex, -F, --exact, --and and -p in snip find

## Goal

`snip find` takes `-s`/`--case-sensitive`, `-i`/`--ignore-case`, `--regex`, `-F`/`--fixed-strings` (alias `--literal`), `--exact`, `--and` and `-p`/`--full-path` as fd 10.5.2 does.

## Context

Found in BL-903. `FdOptionCatalogue` names the options, but `snip find` refuses them as not yet ported. `NamePattern` already has the case modes and `PatternSyntax`; `FdFilterBuilder` always passes smart case and a regex or a glob. Measure which of `--regex`, `--glob`, `-F` and `--exact` wins when several are given, and what each does to `--and`.

## Acceptance criteria

- [x] Differential tests in Snip.Conformance.Fd.IntegrationTests compare each option, its aliases, its combinations and each usage error with fd 10.5.2.
- [x] Fd.md and `snip --ai-help find` describe the options, and the "Not yet ported" list no longer names them.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Notes

- `touches` widened to the whole Options and Fd libraries, Fd.md and KnownDifferences.txt: conflicts between three options, the refusals and the
  path of `-p` needed the reader, the search and new files there. No other task in `Doing` touches fd.
- fd also refuses a pattern that is a path, and on Linux and macOS one that only hidden names match. `-p` and `-H` are its advice, so both were
  added. The second was read in fd's source, not measured: no Linux was at hand. The differential tests cover it when they run there.
- `-g` now follows fd on Windows, where `\` is a separator, and an invalid glob is reported in fd's words (its KnownDifferences line is gone).
- The one-emoji name that `^.$` misses (BL-817) stays: its fix is in the ripgrep port, which fd may not reference.
- With thousands of `--and` patterns the time grows in step with their number, as fd's does.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 79a2011f 8bf5493a 8374a2f7.
- 2026-12-25: Doing -> Done. fd's pattern options taken; 279 fd differential tests pass, quality 100%
