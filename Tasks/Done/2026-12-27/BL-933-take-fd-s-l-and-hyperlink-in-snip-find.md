---
id: BL-933
title: Take fd's -l and --hyperlink in snip find
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fd/Snip.Fd.Options.UnitLibrary, Original/Fd/Snip.Fd.Options.UnitTests, Original/Fd/Snip.Fd.UnitLibrary, Original/Fd/Snip.Fd.UnitTests, Original/Fd/Snip.Fd.Output.UnitLibrary, Original/Fd/Snip.Fd.Output.UnitTests, Original/Fd/Snip.Fd.Exec.UnitLibrary/FdListCommand.cs, Original/Fd/Snip.Fd.Exec.UnitTests/FdListCommandTests.cs, Conformance/Fd, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, CommandLine/Composition/Snip.Composition.UnitTests/SideEffectAudit/SideEffectCatalogue.cs, Documentation/Product/Upstreams/Fd.md, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-24
completed: 2026-12-27
---
# BL-933 — Take fd's -l and --hyperlink in snip find

## Goal

`snip find` takes `-l`/`--list-details` and `--hyperlink[=<when>]` (alias `--hyper`) as fd 10.5.2 does.

## Context

Found in BL-903. `FdOptionCatalogue` names the options, but `snip find` refuses them as not yet ported. fd runs `ls` for `-l` as an `--exec-batch`, so it starts a program: it must ask `SideEffectGate`. Measure what it does on Windows without `ls`, and how it writes a `file://` address on each platform.

## Acceptance criteria

- [x] Differential tests in Snip.Conformance.Fd.IntegrationTests compare each option, its aliases, its combinations and each usage error with fd 10.5.2.
- [x] Fd.md and `snip --ai-help find` describe the options, and the "Not yet ported" list no longer names them.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Notes

- Done as ADR-0505 and Fd.md "Long listing and hyperlinks" describe. `touches` widened to the parser, the list command in Snip.Fd.Exec, KnownDifferences.txt and SideEffectCatalogue.cs (`gethostname` only reads); no other task in Doing held them.
- Differential tests passed on Windows x64 and, in a `mcr.microsoft.com/dotnet/sdk:10.0.405` container, on Linux x64. macOS (`gls` and its own `ls`) is not measured; CI runs it.

## Log

- 2026-12-24: Created.
- 2026-12-27: Backlog -> Doing. Criteria at claim: 79a2011f 8bf5493a 8374a2f7.
- 2026-12-27: Doing -> Done. snip find takes -l and --hyperlink as fd 10.5.2 does (ADR-0505).
