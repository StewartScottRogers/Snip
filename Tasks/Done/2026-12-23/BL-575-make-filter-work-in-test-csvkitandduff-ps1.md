---
id: BL-575
title: Make -Filter work in Test-CsvkitAndDuff.ps1
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Sandbox/upstream-containers/run-differential-tests.sh, Sandbox/upstream-containers/Test-CsvkitAndDuff.ps1]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-575 — Make -Filter work in Test-CsvkitAndDuff.ps1

## Goal

`Sandbox/upstream-containers/Test-CsvkitAndDuff.ps1 -Filter <filter>` runs only the csvkit and duff differential tests the filter names.

## Context

With any filter the container stops before a test runs: `Set-DifferentialEnvironment.sh: unknown option '--filter'`, then "csvkit or duff is not at the version UpstreamVersions.json pins", exit 1. `run-differential-tests.sh` sources `./Set-DifferentialEnvironment.sh` with no arguments, and bash then gives the sourced script the caller's own (`--filter ...`). Without a filter there are no arguments, so it works. Source it from a function called with no arguments, or save and clear the arguments first. The second message is misleading here: the versions were never checked.

A filter that names only csvkit tests matches none in the duff project; that must not fail the run, and a filter that matches nothing in either project should.

## Acceptance criteria

- [x] `Test-CsvkitAndDuff.ps1 -Filter "FullyQualifiedName~Csvformat"` runs the csvformat differential tests against csvkit 2.2.0; its test count and exit code are in Notes.
- [x] With no filter the script still runs both projects; the counts are in Notes.
- [x] A filter that matches no test in either project exits 1.

## Notes

- Found while comparing BL-260's csvformat `-U 2` with the pinned csvkit.
- `touches` widened to `Test-CsvkitAndDuff.ps1` (no task in Doing names it). It gives the filter in the environment variable `SNIP_TEST_FILTER`, because Windows PowerShell breaks an argument that holds quotes, and runs the image by its ID, so another checkout's build cannot swap the runner between build and run.
- `run-differential-tests.sh` takes no arguments, so the sourced script sees none. It escapes `%` and `"` in the filter, which MSBuild inside `dotnet test` reads otherwise, and says separately when the versions were not checked.
- Measured with the script from Windows PowerShell 5.1: `FullyQualifiedName~Csvformat` 7 csvkit passed, duff none matched, exit 0; a filter of duff tests holding quotes, spaces, `&`, `|`, `!`, `\(` and `$` 7 duff passed, exit 0; `FullyQualifiedName~Nonesuch` exit 1; no filter 86 csvkit and 30 duff passed, none failed or skipped, exit 0.
- Measured in the container on a scratch copy with added control tests: a failing or Inconclusive test in either project exits 1, also when the other project passes or matches nothing; `-h`, `--help`, a blank and a malformed filter exit 1; a filter holding `$(...)` and backquotes ran no command; a missing duff and a missing `UpstreamVersions.json` give different messages.
- PowerShell 7.6 was checked only against a stand-in for `docker`: the filter and the exit code pass through. An empty filter was checked the same way in both shells: it is given on as no filter.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: ccd9ff4a d607848a 9d5526e5.
- 2026-12-23: Doing -> Done. Test-CsvkitAndDuff.ps1 -Filter runs only the csvkit and duff tests it names, and exits 1 when none ran
