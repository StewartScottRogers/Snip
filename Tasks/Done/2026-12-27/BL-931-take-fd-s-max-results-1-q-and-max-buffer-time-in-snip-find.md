---
id: BL-931
title: Take fd's --max-results, -1, -q and --max-buffer-time in snip find
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fd/Snip.Fd.Options.UnitLibrary/FdOptionCatalogue.cs, Original/Fd/Snip.Fd.Options.UnitLibrary/FdOptions.cs, Original/Fd/Snip.Fd.Options.UnitTests, Original/Fd/Snip.Fd.UnitLibrary/FdAiHelp.cs, Conformance/Fd, Original/Fd/Snip.Fd.UnitLibrary/FdSearch.cs, Original/Fd/Snip.Fd.UnitLibrary/FdResultVisitor.cs, Original/Fd/Snip.Fd.UnitTests, Documentation/Product/Upstreams/Fd.md, Documentation/Planning/Decisions, Original/Fd/Snip.Fd.Options.UnitLibrary/FdCommandLineReader.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-24
completed: 2026-12-27
---
# BL-931 — Take fd's --max-results, -1, -q and --max-buffer-time in snip find

## Goal

`snip find` takes `--max-results`, `-1`, `-q`/`--quiet` (alias `--has-results`) and the hidden `--max-buffer-time` as fd 10.5.2 does.

## Context

Found in BL-903. `FdOptionCatalogue` names the options, but `snip find` refuses them as not yet ported. `-q` exits 1 when nothing matched, and 0 otherwise (measured with `-S`). Measure `--max-results 0`, which options refuse each other, and what each does beside `-x` and `-X`. The walk should stop when the answer is known.

## Acceptance criteria

- [x] Differential tests in Snip.Conformance.Fd.IntegrationTests compare each option, its aliases, its combinations and each usage error with fd 10.5.2.
- [x] Fd.md and `snip --ai-help find` describe the options, and the "Not yet ported" list no longer names them.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Notes

- Measured on fd 10.5.2: `--max-results 0` is no limit; `-q` refuses `--max-results` but not `-1`; `-1` and `--max-results` override each other;
  all three refuse `-x` and `-X`, and waive the `--batch-size` requirement. ADR-0500; table in `Documentation/Product/Upstreams/Fd.md`.
- `--ai-help`: the `-S` examples are now written `--size=-1m`, for with `-1` ported the help test reads `-S -1m` as options.
- Widened by the board rules: `Documentation/Product/Upstreams/Fd.md`, ADR-0500 and its index row.

## Log

- 2026-12-24: Created.
- 2026-12-27: Backlog -> Doing. Criteria at claim: 79a2011f 8bf5493a 8374a2f7.
- 2026-12-27: Doing -> Done. snip find takes -q, --max-results, -1 and --max-buffer-time as fd 10.5.2 does
