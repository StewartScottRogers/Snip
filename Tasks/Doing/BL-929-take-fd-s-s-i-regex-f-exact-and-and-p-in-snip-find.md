---
id: BL-929
title: Take fd's -s, -i, --regex, -F, --exact, --and and -p in snip find
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fd/Snip.Fd.Options.UnitLibrary/FdOptionCatalogue.cs, Original/Fd/Snip.Fd.Options.UnitLibrary/FdOptions.cs, Original/Fd/Snip.Fd.Options.UnitTests, Original/Fd/Snip.Fd.UnitLibrary/FdAiHelp.cs, Conformance/Fd, Original/Fd/Snip.Fd.Filters.UnitLibrary, Original/Fd/Snip.Fd.Filters.UnitTests, Original/Fd/Snip.Fd.UnitLibrary/FdFilterBuilder.cs, Original/Fd/Snip.Fd.UnitTests]
requirement: none
created: 2026-12-24
completed:
---
# BL-929 — Take fd's -s, -i, --regex, -F, --exact, --and and -p in snip find

## Goal

`snip find` takes `-s`/`--case-sensitive`, `-i`/`--ignore-case`, `--regex`, `-F`/`--fixed-strings` (alias `--literal`), `--exact`, `--and` and `-p`/`--full-path` as fd 10.5.2 does.

## Context

Found in BL-903. `FdOptionCatalogue` names the options, but `snip find` refuses them as not yet ported. `NamePattern` already has the case modes and `PatternSyntax`; `FdFilterBuilder` always passes smart case and a regex or a glob. Measure which of `--regex`, `--glob`, `-F` and `--exact` wins when several are given, and what each does to `--and`.

## Acceptance criteria

- [ ] Differential tests in Snip.Conformance.Fd.IntegrationTests compare each option, its aliases, its combinations and each usage error with fd 10.5.2.
- [ ] Fd.md and `snip --ai-help find` describe the options, and the "Not yet ported" list no longer names them.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 79a2011f 8bf5493a 8374a2f7.
