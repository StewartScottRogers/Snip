---
id: BL-933
title: Take fd's -l and --hyperlink in snip find
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fd/Snip.Fd.Options.UnitLibrary/FdOptionCatalogue.cs, Original/Fd/Snip.Fd.Options.UnitLibrary/FdOptions.cs, Original/Fd/Snip.Fd.Options.UnitTests, Original/Fd/Snip.Fd.UnitLibrary/FdAiHelp.cs, Conformance/Fd, Original/Fd/Snip.Fd.UnitLibrary/FdSearch.cs, Original/Fd/Snip.Fd.Output.UnitLibrary, Original/Fd/Snip.Fd.Output.UnitTests, Original/Fd/Snip.Fd.UnitTests]
requirement: none
created: 2026-12-24
completed:
---
# BL-933 — Take fd's -l and --hyperlink in snip find

## Goal

`snip find` takes `-l`/`--list-details` and `--hyperlink[=<when>]` (alias `--hyper`) as fd 10.5.2 does.

## Context

Found in BL-903. `FdOptionCatalogue` names the options, but `snip find` refuses them as not yet ported. fd runs `ls` for `-l` as an `--exec-batch`, so it starts a program: it must ask `SideEffectGate`. Measure what it does on Windows without `ls`, and how it writes a `file://` address on each platform.

## Acceptance criteria

- [ ] Differential tests in Snip.Conformance.Fd.IntegrationTests compare each option, its aliases, its combinations and each usage error with fd 10.5.2.
- [ ] Fd.md and `snip --ai-help find` describe the options, and the "Not yet ported" list no longer names them.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-27: Backlog -> Doing. Criteria at claim: 79a2011f 8bf5493a 8374a2f7.
