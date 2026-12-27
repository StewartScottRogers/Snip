---
id: BL-930
title: Take fd's --min-depth, --exact-depth, --prune, -E, --ignore-file and --ignore-contain in snip find
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fd/Snip.Fd.Options.UnitLibrary/FdOptionCatalogue.cs, Original/Fd/Snip.Fd.Options.UnitLibrary/FdOptions.cs, Original/Fd/Snip.Fd.Options.UnitTests, Original/Fd/Snip.Fd.UnitLibrary/FdAiHelp.cs, Conformance/Fd, Original/Fd/Snip.Fd.UnitLibrary/FdWalkOptions.cs, Original/Fd/Snip.Fd.UnitLibrary/FdResultVisitor.cs, Original/Fd/Snip.Fd.UnitTests, Original/Fd/Snip.Fd.UnitLibrary/FdSearch.cs, Original/Fd/Snip.Fd.UnitLibrary/FdPathFiles.cs, Original/Fd/Snip.Fd.UnitLibrary/FdEntryExclusions.cs, Original/Fd/Snip.Fd.UnitLibrary/FdNamedFilesReadOnce.cs, Documentation/Product/Upstreams/Fd.md, Documentation/Planning/Decisions, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-24
completed: 2026-12-27
---
# BL-930 — Take fd's --min-depth, --exact-depth, --prune, -E, --ignore-file and --ignore-contain in snip find

## Goal

`snip find` takes `--min-depth` (alias `--mindepth`), `--exact-depth`, `--prune`, `-E`/`--exclude`, `--ignore-file` and `--ignore-contain` as fd 10.5.2 does.

## Context

Found in BL-903. `FdOptionCatalogue` names the options, but `snip find` refuses them as not yet ported. `WalkOptions` has a minimum depth and explicit ignore files. If `Snip.Walk` must change, make that a task of its own. Measure the depth options beside each other, the precedence of `-E` and `--ignore-file` among the ignore files, and an `--ignore-file` that is missing or a pipe.

## Acceptance criteria

- [x] Differential tests in Snip.Conformance.Fd.IntegrationTests compare each option, its aliases, its combinations and each usage error with fd 10.5.2.
- [x] Fd.md and `snip --ai-help find` describe the options, and the "Not yet ported" list no longer names them.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Notes

- `-E`, `--ignore-contain` and `--prune` live in `FdResultVisitor`; `Snip.Walk` is unchanged (ADR-0496). Each `--ignore-file` is read once, so a pipe is opened once.
- A pipe without a writer is waited for at the command line, as in fd; through the MCP server the call ends after 30 seconds (ADR-0459; measured on Linux with `snip_find`).
- `touches` was widened for `FdSearch`, `FdPathFiles`, two new classes, `Fd.md`, the ADR and one line in `KnownDifferences.txt`.
- macOS is not measured; CI runs the differential tests there.

## Log

- 2026-12-24: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: 79a2011f 8bf5493a 8374a2f7.
- 2026-12-27: Doing -> Done. snip find takes the six options as fd 10.5.2 does
